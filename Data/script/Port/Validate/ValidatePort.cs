using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;

class Script
{
    private static readonly HashSet<string> Directions = new(StringComparer.Ordinal)
    {
        "PORT_PIN_IN", "PORT_PIN_OUT"
    };

    private static readonly HashSet<string> Levels = new(StringComparer.Ordinal)
    {
        "PORT_PIN_LEVEL_HIGH", "PORT_PIN_LEVEL_LOW"
    };

    private static readonly HashSet<string> Modes = new(StringComparer.Ordinal)
    {
        "PORT_PIN_MODE_ADC", "PORT_PIN_MODE_CAN", "PORT_PIN_MODE_DIO",
        "PORT_PIN_MODE_DIO_GPT", "PORT_PIN_MODE_DIO_WDG", "PORT_PIN_MODE_FLEXRAY",
        "PORT_PIN_MODE_ICU", "PORT_PIN_MODE_LIN", "PORT_PIN_MODE_MEM",
        "PORT_PIN_MODE_PWM", "PORT_PIN_MODE_SPI"
    };

    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            var baseDirectory = AppContext.BaseDirectory;
            var instancePath = Path.Combine((AppContext.GetData("EcucInstanceDirectory") as string ?? Path.Combine(baseDirectory, "Data", "instance")), "Port_Template.arxml");
            var reportPath = Path.Combine(baseDirectory, "Generated", "report", "PortValidation.txt");
            var errors = new List<string>();
            var warnings = new List<string>();

            Validate(instancePath, errors, warnings);
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
            WriteReport(reportPath, instancePath, errors, warnings);

            var message = errors.Count == 0
                ? $"Port validation PASSED.\r\nWarnings: {warnings.Count}\r\n\r\nReport: {reportPath}"
                : $"Port validation FAILED.\r\nErrors: {errors.Count}\r\nWarnings: {warnings.Count}\r\n\r\nReport: {reportPath}";
            MessageBox.Show(message, "Port Validation", MessageBoxButtons.OK,
                errors.Count == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            MessageBox.Show(ex.Message, "Port Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void Validate(string path, List<string> errors, List<string> warnings)
    {
        if (!File.Exists(path))
        {
            errors.Add("Active Port instance is missing: " + path);
            return;
        }

        var document = new XmlDocument();
        document.Load(path);
        var modules = document.SelectNodes("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']")!
            .Cast<XmlElement>()
            .Where(node => Child(node, "DEFINITION-REF") == "/AUTOSAR/EcucDefs/Port")
            .ToList();
        if (modules.Count != 1)
        {
            errors.Add($"Expected exactly one Port module, found {modules.Count}.");
            return;
        }

        var configSets = ChildContainers(modules[0], "PortConfigSet").ToList();
        if (configSets.Count != 1)
        {
            errors.Add($"Port requires exactly one PortConfigSet; found {configSets.Count}.");
            return;
        }

        var portContainers = ChildContainers(configSets[0], "PortContainer").ToList();
        if (portContainers.Count == 0)
        {
            errors.Add("PortConfigSet requires at least one PortContainer.");
        }

        var pinIds = new HashSet<int>();
        foreach (var portContainer in portContainers)
        {
            var name = Child(portContainer, "SHORT-NAME");
            var parameters = ParameterMap(portContainer);
            var pins = ChildContainers(portContainer, "PortPin").ToList();
            var declaredCount = RequiredInt(parameters, "PortNumberOfPortPins", 1, 65535,
                $"PortContainer '{name}'", errors);
            if (declaredCount >= 0 && declaredCount != pins.Count)
            {
                errors.Add($"PortContainer '{name}' declares {declaredCount} pins but contains {pins.Count}.");
            }
            if (pins.Count == 0)
            {
                errors.Add($"PortContainer '{name}' requires at least one PortPin.");
            }

            foreach (var pin in pins)
            {
                ValidatePin(pin, pinIds, errors);
            }
        }

        var general = ChildContainers(modules[0], "PortGeneral").ToList();
        if (general.Count != 1)
        {
            errors.Add($"Port requires exactly one PortGeneral container; found {general.Count}.");
        }
        else
        {
            var parameters = ParameterMap(general[0]);
            foreach (var name in new[]
            {
                "PortDevErrorDetect", "PortSetPinDirectionApi", "PortSetPinModeApi", "PortVersionInfoApi"
            })
            {
                RequiredBoolean(parameters, name, "PortGeneral", errors);
            }
        }

        warnings.Add("Pin IDs and alternate modes are checked structurally; verify them against the TC375 package and the selected Infineon MCAL/iLLD pin map.");
    }

    private static void ValidatePin(XmlElement pin, HashSet<int> pinIds, List<string> errors)
    {
        var name = Child(pin, "SHORT-NAME");
        var context = $"PortPin '{name}'";
        var parameters = ParameterMap(pin);
        var direction = RequiredSingle(parameters, "PortPinDirection", context, errors);
        if (direction.Length > 0 && !Directions.Contains(direction))
        {
            errors.Add($"{context}: invalid PortPinDirection '{direction}'.");
        }

        RequiredBoolean(parameters, "PortPinDirectionChangeable", context, errors);
        var id = RequiredInt(parameters, "PortPinId", 1, 65535, context, errors);
        if (id >= 0 && !pinIds.Add(id))
        {
            errors.Add($"{context}: duplicate PortPinId {id}.");
        }

        var initialMode = RequiredSingle(parameters, "PortPinInitialMode", context, errors);
        if (initialMode.Length > 0 && !Modes.Contains(initialMode))
        {
            errors.Add($"{context}: invalid PortPinInitialMode '{initialMode}'.");
        }

        var level = RequiredSingle(parameters, "PortPinLevelValue", context, errors);
        if (level.Length > 0 && !Levels.Contains(level))
        {
            errors.Add($"{context}: invalid PortPinLevelValue '{level}'.");
        }

        if (!parameters.TryGetValue("PortPinMode", out var pinModes) || pinModes.Count == 0)
        {
            errors.Add($"{context}: at least one PortPinMode is required.");
        }
        else
        {
            foreach (var mode in pinModes)
            {
                if (!Modes.Contains(mode))
                {
                    errors.Add($"{context}: invalid PortPinMode '{mode}'.");
                }
            }
            if (pinModes.Count != pinModes.Distinct(StringComparer.Ordinal).Count())
            {
                errors.Add($"{context}: duplicate PortPinMode values are not allowed.");
            }
            if (initialMode.Length > 0 && !pinModes.Contains(initialMode, StringComparer.Ordinal))
            {
                errors.Add($"{context}: PortPinInitialMode must also be present in PortPinMode.");
            }
        }

        RequiredBoolean(parameters, "PortPinModeChangeable", context, errors);
    }

    private static IEnumerable<XmlElement> ChildContainers(XmlElement parent, string definitionName)
    {
        return parent.SelectNodes("./*[local-name()='CONTAINERS' or local-name()='SUB-CONTAINERS']/*[local-name()='ECUC-CONTAINER-VALUE']")!
            .Cast<XmlElement>()
            .Where(container => LastSegment(Child(container, "DEFINITION-REF")) == definitionName);
    }

    private static Dictionary<string, List<string>> ParameterMap(XmlElement container)
    {
        var result = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var values = container.SelectNodes("./*[local-name()='PARAMETER-VALUES']/*[local-name()='ECUC-NUMERICAL-PARAM-VALUE' or local-name()='ECUC-TEXTUAL-PARAM-VALUE']")!;
        foreach (XmlElement value in values)
        {
            var name = LastSegment(Child(value, "DEFINITION-REF"));
            if (!result.TryGetValue(name, out var list))
            {
                list = new List<string>();
                result[name] = list;
            }
            list.Add(Child(value, "VALUE"));
        }
        return result;
    }

    private static string RequiredSingle(Dictionary<string, List<string>> parameters, string name,
        string context, List<string> errors)
    {
        if (!parameters.TryGetValue(name, out var values) || values.Count != 1 || string.IsNullOrWhiteSpace(values[0]))
        {
            errors.Add($"{context}: {name} requires exactly one value.");
            return string.Empty;
        }
        return values[0];
    }

    private static int RequiredInt(Dictionary<string, List<string>> parameters, string name,
        int minimum, int maximum, string context, List<string> errors)
    {
        var value = RequiredSingle(parameters, name, context, errors);
        if (value.Length == 0)
        {
            return -1;
        }
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            || parsed < minimum || parsed > maximum)
        {
            errors.Add($"{context}: {name} must be an integer in {minimum}..{maximum}; found '{value}'.");
            return -1;
        }
        return parsed;
    }

    private static void RequiredBoolean(Dictionary<string, List<string>> parameters, string name,
        string context, List<string> errors)
    {
        var value = RequiredSingle(parameters, name, context, errors).ToLowerInvariant();
        if (value.Length > 0 && value is not ("true" or "false" or "1" or "0"))
        {
            errors.Add($"{context}: {name} must be true, false, 1, or 0; found '{value}'.");
        }
    }

    private static string Child(XmlElement parent, string name)
    {
        foreach (XmlNode child in parent.ChildNodes)
        {
            if (child.LocalName == name)
            {
                return (child.InnerText ?? string.Empty).Trim();
            }
        }
        return string.Empty;
    }

    private static string LastSegment(string path)
    {
        return path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? string.Empty;
    }

    private static void WriteReport(string reportPath, string instancePath,
        List<string> errors, List<string> warnings)
    {
        var report = new StringBuilder();
        report.AppendLine("AUTOSAR Port configuration validation");
        report.AppendLine("Instance: " + instancePath);
        report.AppendLine("Date: " + DateTimeOffset.Now.ToString("O", CultureInfo.InvariantCulture));
        report.AppendLine("Result: " + (errors.Count == 0 ? "PASS" : "FAIL"));
        report.AppendLine("Errors: " + errors.Count);
        report.AppendLine("Warnings: " + warnings.Count);
        report.AppendLine();
        foreach (var error in errors) report.AppendLine("ERROR: " + error);
        foreach (var warning in warnings) report.AppendLine("WARN: " + warning);
        File.WriteAllText(reportPath, report.ToString(), new UTF8Encoding(false));
    }
}
