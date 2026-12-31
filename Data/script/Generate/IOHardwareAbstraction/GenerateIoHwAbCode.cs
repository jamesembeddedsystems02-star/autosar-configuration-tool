using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using System.Xml;

class Script
{
    private const string MarkerName = ".autosar-iohwab-generated";

    private class Options
    {
        public string OutputDirectory = "Generated\\IoHwAb_TC375";
        public string InputFile = "Data\\instance\\IoHwAb_Template.arxml";
    }

    private class GeneralConfig
    {
        public bool DevErrorDetect;
        public bool VersionInfoApi;
        public bool SafetyChecks;
        public uint MainFunctionPeriodMs;
        public string InvalidSignalHandling = "IOHWAB_RETURN_ERROR";
    }

    private class DigitalConfig
    {
        public string Name = "";
        public string MacroName = "";
        public ushort SignalId;
        public ushort ChannelId;
        public string Direction = "";
        public string Polarity = "";
        public string DefaultLevel = "";
        public string SafeLevel = "";
        public bool ReadbackEnabled;
    }

    private class AnalogConfig
    {
        public string Name = "";
        public string MacroName = "";
        public ushort SignalId;
        public ushort GroupId;
        public ushort ChannelId;
        public uint RawMinimum;
        public uint RawMaximum;
        public double PhysicalMinimum;
        public double PhysicalMaximum;
        public byte FilterSamples;
        public string Unit = "";
    }

    private class PwmConfig
    {
        public string Name = "";
        public string MacroName = "";
        public ushort SignalId;
        public ushort ChannelId;
        public ushort DefaultDuty;
        public ushort SafeDuty;
        public ushort MinimumDuty;
        public ushort MaximumDuty;
        public uint PeriodTicks;
        public string Polarity = "";
    }

    private class CaptureConfig
    {
        public string Name = "";
        public string MacroName = "";
        public ushort SignalId;
        public ushort ChannelId;
        public string Measurement = "";
    }

    private class Model
    {
        public GeneralConfig General = new GeneralConfig();
        public List<DigitalConfig> Digital = new List<DigitalConfig>();
        public List<AnalogConfig> Analog = new List<AnalogConfig>();
        public List<PwmConfig> Pwm = new List<PwmConfig>();
        public List<CaptureConfig> Capture = new List<CaptureConfig>();
        public List<string> Warnings = new List<string>();
    }

    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir = Path.GetFullPath(AppContext.BaseDirectory);
            Options options = LoadOptions(Path.Combine(baseDir, "Data", "generate", "IoHwAbGenerator.ini"));
            // The default input follows the ECUC folder selected in the main window.
            string selected = AppContext.GetData("EcucInstanceDirectory") as string;
            string inputFile = selected != null && options.InputFile.Replace('/', '\\').Equals(new Options().InputFile, StringComparison.OrdinalIgnoreCase)
                ? Path.Combine(selected, "IoHwAb_Template.arxml")
                : ResolvePath(baseDir, options.InputFile);
            string generatedRoot = Path.GetFullPath(Path.Combine(baseDir, "Generated"));
            string outputDir = ResolvePath(baseDir, options.OutputDirectory);
            string runtimeDir = Path.Combine(baseDir, "Data", "generate", "iohwab", "runtime");

            ValidateOutputPath(generatedRoot, outputDir);
            if (!File.Exists(inputFile))
                throw new FileNotFoundException("IoHwAb input ARXML was not found.", inputFile);
            if (!Directory.Exists(runtimeDir))
                throw new DirectoryNotFoundException("IoHwAb runtime templates were not found: " + runtimeDir);

            Model model = LoadModel(inputFile);
            Directory.CreateDirectory(generatedRoot);
            string stagingDir = Path.Combine(generatedRoot, ".iohwab-staging-" + Guid.NewGuid().ToString("N"));
            try
            {
                GenerateInto(stagingDir, runtimeDir, inputFile, model);
                CommitGeneratedDirectory(stagingDir, outputDir);
            }
            finally
            {
                if (Directory.Exists(stagingDir))
                    Directory.Delete(stagingDir, true);
            }

            string message =
                "IO Hardware Abstraction code generation completed.\r\n\r\n" +
                "Digital signals: " + model.Digital.Count.ToString(CultureInfo.InvariantCulture) + "\r\n" +
                "Analog signals: " + model.Analog.Count.ToString(CultureInfo.InvariantCulture) + "\r\n" +
                "PWM signals: " + model.Pwm.Count.ToString(CultureInfo.InvariantCulture) + "\r\n" +
                "Capture signals: " + model.Capture.Count.ToString(CultureInfo.InvariantCulture) + "\r\n\r\n" +
                "Output: " + outputDir + "\r\n\r\n" +
                "Complete the generated IoHwAb_Mcal adapter against the exact TC375 iLLD or MCAL project before a target build.";
            Console.WriteLine(message);
            MessageBox.Show(message, "IoHwAb Generator", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Console.WriteLine("IoHwAb generation failed: " + ex);
            MessageBox.Show(ex.Message, "IoHwAb Generation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static Options LoadOptions(string path)
    {
        var options = new Options();
        if (!File.Exists(path))
            return options;
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Trim();
            if ((line.Length == 0) || line.StartsWith("#") || line.StartsWith(";"))
                continue;
            int separator = line.IndexOf('=');
            if (separator <= 0)
                continue;
            string key = line.Substring(0, separator).Trim();
            string value = line.Substring(separator + 1).Trim();
            if (key.Equals("OutputDirectory", StringComparison.OrdinalIgnoreCase))
                options.OutputDirectory = value;
            else if (key.Equals("InputFile", StringComparison.OrdinalIgnoreCase))
                options.InputFile = value;
        }
        return options;
    }

    private static string ResolvePath(string baseDir, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidDataException("A generator path setting is empty.");
        return Path.GetFullPath(Path.IsPathRooted(value) ? value : Path.Combine(baseDir, value));
    }

    private static void ValidateOutputPath(string generatedRoot, string outputDir)
    {
        string rootWithSeparator = generatedRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (outputDir.Equals(generatedRoot, StringComparison.OrdinalIgnoreCase) ||
            !outputDir.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("IoHwAb OutputDirectory must be a dedicated subdirectory below Generated.");
        }
        RejectReparsePoints(generatedRoot, outputDir);
        if (Directory.Exists(outputDir))
        {
            if (Directory.EnumerateFileSystemEntries(outputDir).Any() && !File.Exists(Path.Combine(outputDir, MarkerName)))
                throw new InvalidDataException("The output folder contains files not owned by the IoHwAb generator: " + outputDir);
        }
    }

    private static void RejectReparsePoints(string generatedRoot, string outputDir)
    {
        string current = outputDir;
        while (true)
        {
            if (Directory.Exists(current) && ((new DirectoryInfo(current).Attributes & FileAttributes.ReparsePoint) != 0))
                throw new InvalidDataException("Generated output paths must not contain reparse points or symbolic links: " + current);
            if (current.Equals(generatedRoot, StringComparison.OrdinalIgnoreCase))
                return;
            string parent = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(parent) || parent.Equals(current, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Unable to verify the Generated output path.");
            current = parent;
        }
    }

    private static Model LoadModel(string inputFile)
    {
        var document = new XmlDocument();
        document.PreserveWhitespace = false;
        document.Load(inputFile);
        var matchingModules = new List<XmlElement>();
        XmlNodeList moduleNodes = document.SelectNodes("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']");
        if (moduleNodes != null)
        {
            foreach (XmlNode node in moduleNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null)
                    continue;
                string shortName = ChildText(element, "SHORT-NAME");
                string definition = ChildText(element, "DEFINITION-REF");
                if (shortName.Equals("IoHwAb", StringComparison.OrdinalIgnoreCase) || LastSegment(definition).Equals("IoHwAb", StringComparison.OrdinalIgnoreCase))
                    matchingModules.Add(element);
            }
        }
        if (matchingModules.Count != 1)
            throw new InvalidDataException("Expected exactly one IoHwAb ECUC module in " + inputFile + "; found " + matchingModules.Count.ToString(CultureInfo.InvariantCulture) + ".");

        var model = new Model();
        var errors = new List<string>();
        int generalCount = 0;
        XmlElement containers = DirectChild(matchingModules[0], "CONTAINERS");
        if (containers == null)
            errors.Add("IoHwAb has no CONTAINERS element.");
        else
        {
            foreach (XmlNode child in containers.ChildNodes)
            {
                XmlElement container = child as XmlElement;
                if ((container == null) || (container.LocalName != "ECUC-CONTAINER-VALUE"))
                    continue;
                string type = LastSegment(ChildText(container, "DEFINITION-REF"));
                try
                {
                    if (type.Equals("IoHwAbGeneral", StringComparison.OrdinalIgnoreCase))
                    {
                        ++generalCount;
                        model.General = ParseGeneral(container);
                    }
                    else if (type.Equals("IoHwAbDigitalSignal", StringComparison.OrdinalIgnoreCase))
                        model.Digital.Add(ParseDigital(container));
                    else if (type.Equals("IoHwAbAnalogSignal", StringComparison.OrdinalIgnoreCase))
                        model.Analog.Add(ParseAnalog(container));
                    else if (type.Equals("IoHwAbPwmSignal", StringComparison.OrdinalIgnoreCase))
                        model.Pwm.Add(ParsePwm(container));
                    else if (type.Equals("IoHwAbCaptureSignal", StringComparison.OrdinalIgnoreCase))
                        model.Capture.Add(ParseCapture(container));
                    else
                        model.Warnings.Add("Ignored unknown IoHwAb container definition: " + type + ".");
                }
                catch (Exception ex)
                {
                    errors.Add(ChildText(container, "SHORT-NAME") + " (" + type + "): " + ex.Message);
                }
            }
        }
        if (generalCount != 1)
            errors.Add("Exactly one IoHwAbGeneral container is required; found " + generalCount.ToString(CultureInfo.InvariantCulture) + ".");
        ValidateModel(model, errors);
        if (errors.Count > 0)
            throw new InvalidDataException("IoHwAb configuration validation failed:\r\n- " + string.Join("\r\n- ", errors.ToArray()));

        model.Digital = model.Digital.OrderBy(x => x.SignalId).ToList();
        model.Analog = model.Analog.OrderBy(x => x.SignalId).ToList();
        model.Pwm = model.Pwm.OrderBy(x => x.SignalId).ToList();
        model.Capture = model.Capture.OrderBy(x => x.SignalId).ToList();
        return model;
    }

    private static GeneralConfig ParseGeneral(XmlElement container)
    {
        Dictionary<string, string> values = ReadValues(container);
        var result = new GeneralConfig();
        result.DevErrorDetect = ParseBoolean(Required(values, "IoHwAbDevErrorDetect"), "IoHwAbDevErrorDetect");
        result.VersionInfoApi = ParseBoolean(Required(values, "IoHwAbVersionInfoApi"), "IoHwAbVersionInfoApi");
        result.SafetyChecks = ParseBoolean(Required(values, "IoHwAbSafetyChecks"), "IoHwAbSafetyChecks");
        result.MainFunctionPeriodMs = ParseUInt(Required(values, "IoHwAbMainFunctionPeriodMs"), "IoHwAbMainFunctionPeriodMs", 1U, 1000U);
        result.InvalidSignalHandling = Required(values, "IoHwAbInvalidSignalHandling").ToUpperInvariant();
        if ((result.InvalidSignalHandling != "IOHWAB_RETURN_ERROR") && (result.InvalidSignalHandling != "IOHWAB_USE_DEFAULT"))
            throw new InvalidDataException("IoHwAbInvalidSignalHandling must be IOHWAB_RETURN_ERROR or IOHWAB_USE_DEFAULT.");
        return result;
    }

    private static DigitalConfig ParseDigital(XmlElement container)
    {
        Dictionary<string, string> values = ReadValues(container);
        var result = new DigitalConfig();
        SetIdentity(container, delegate(string name, string macro) { result.Name = name; result.MacroName = macro; });
        result.SignalId = ParseUShort(Required(values, "IoHwAbSignalId"), "IoHwAbSignalId");
        result.ChannelId = ParseUShort(Required(values, "IoHwAbMcalChannelId"), "IoHwAbMcalChannelId");
        result.Direction = ParseEnum(Required(values, "IoHwAbDigitalDirection"), "IoHwAbDigitalDirection", new[] { "IOHWAB_DIGITAL_INPUT", "IOHWAB_DIGITAL_OUTPUT" });
        result.Polarity = ParseEnum(Required(values, "IoHwAbActivePolarity"), "IoHwAbActivePolarity", new[] { "IOHWAB_ACTIVE_HIGH", "IOHWAB_ACTIVE_LOW" });
        result.DefaultLevel = ParseEnum(Required(values, "IoHwAbDefaultLevel"), "IoHwAbDefaultLevel", new[] { "IOHWAB_LOW", "IOHWAB_HIGH" });
        result.SafeLevel = ParseEnum(Required(values, "IoHwAbSafeLevel"), "IoHwAbSafeLevel", new[] { "IOHWAB_LOW", "IOHWAB_HIGH" });
        result.ReadbackEnabled = ParseBoolean(Required(values, "IoHwAbReadbackEnabled"), "IoHwAbReadbackEnabled");
        return result;
    }

    private static AnalogConfig ParseAnalog(XmlElement container)
    {
        Dictionary<string, string> values = ReadValues(container);
        var result = new AnalogConfig();
        SetIdentity(container, delegate(string name, string macro) { result.Name = name; result.MacroName = macro; });
        result.SignalId = ParseUShort(Required(values, "IoHwAbSignalId"), "IoHwAbSignalId");
        result.GroupId = ParseUShort(Required(values, "IoHwAbAdcGroupId"), "IoHwAbAdcGroupId");
        result.ChannelId = ParseUShort(Required(values, "IoHwAbAdcChannelId"), "IoHwAbAdcChannelId");
        result.RawMinimum = ParseUInt(Required(values, "IoHwAbRawMinimum"), "IoHwAbRawMinimum", 0U, uint.MaxValue);
        result.RawMaximum = ParseUInt(Required(values, "IoHwAbRawMaximum"), "IoHwAbRawMaximum", 1U, uint.MaxValue);
        result.PhysicalMinimum = ParseDouble(Required(values, "IoHwAbPhysicalMinimum"), "IoHwAbPhysicalMinimum");
        result.PhysicalMaximum = ParseDouble(Required(values, "IoHwAbPhysicalMaximum"), "IoHwAbPhysicalMaximum");
        result.FilterSamples = (byte)ParseUInt(Required(values, "IoHwAbFilterSamples"), "IoHwAbFilterSamples", 1U, 64U);
        result.Unit = Optional(values, "IoHwAbPhysicalUnit", "raw");
        if (result.RawMinimum >= result.RawMaximum)
            throw new InvalidDataException("IoHwAbRawMinimum must be less than IoHwAbRawMaximum.");
        if (result.PhysicalMinimum >= result.PhysicalMaximum)
            throw new InvalidDataException("IoHwAbPhysicalMinimum must be less than IoHwAbPhysicalMaximum.");
        return result;
    }

    private static PwmConfig ParsePwm(XmlElement container)
    {
        Dictionary<string, string> values = ReadValues(container);
        var result = new PwmConfig();
        SetIdentity(container, delegate(string name, string macro) { result.Name = name; result.MacroName = macro; });
        result.SignalId = ParseUShort(Required(values, "IoHwAbSignalId"), "IoHwAbSignalId");
        result.ChannelId = ParseUShort(Required(values, "IoHwAbMcalChannelId"), "IoHwAbMcalChannelId");
        result.DefaultDuty = (ushort)ParseUInt(Required(values, "IoHwAbDefaultDutyPermille"), "IoHwAbDefaultDutyPermille", 0U, 1000U);
        result.SafeDuty = (ushort)ParseUInt(Required(values, "IoHwAbSafeDutyPermille"), "IoHwAbSafeDutyPermille", 0U, 1000U);
        result.MinimumDuty = (ushort)ParseUInt(Required(values, "IoHwAbMinimumDutyPermille"), "IoHwAbMinimumDutyPermille", 0U, 1000U);
        result.MaximumDuty = (ushort)ParseUInt(Required(values, "IoHwAbMaximumDutyPermille"), "IoHwAbMaximumDutyPermille", 0U, 1000U);
        result.PeriodTicks = ParseUInt(Required(values, "IoHwAbPeriodTicks"), "IoHwAbPeriodTicks", 1U, uint.MaxValue);
        result.Polarity = ParseEnum(Required(values, "IoHwAbActivePolarity"), "IoHwAbActivePolarity", new[] { "IOHWAB_ACTIVE_HIGH", "IOHWAB_ACTIVE_LOW" });
        if (result.MinimumDuty > result.MaximumDuty)
            throw new InvalidDataException("IoHwAbMinimumDutyPermille must not exceed IoHwAbMaximumDutyPermille.");
        if ((result.DefaultDuty < result.MinimumDuty) || (result.DefaultDuty > result.MaximumDuty))
            throw new InvalidDataException("IoHwAbDefaultDutyPermille must be within the configured duty limits.");
        if ((result.SafeDuty < result.MinimumDuty) || (result.SafeDuty > result.MaximumDuty))
            throw new InvalidDataException("IoHwAbSafeDutyPermille must be within the configured duty limits.");
        return result;
    }

    private static CaptureConfig ParseCapture(XmlElement container)
    {
        Dictionary<string, string> values = ReadValues(container);
        var result = new CaptureConfig();
        SetIdentity(container, delegate(string name, string macro) { result.Name = name; result.MacroName = macro; });
        result.SignalId = ParseUShort(Required(values, "IoHwAbSignalId"), "IoHwAbSignalId");
        result.ChannelId = ParseUShort(Required(values, "IoHwAbMcalChannelId"), "IoHwAbMcalChannelId");
        result.Measurement = ParseEnum(Required(values, "IoHwAbCaptureMeasurement"), "IoHwAbCaptureMeasurement", new[] { "IOHWAB_CAPTURE_PERIOD", "IOHWAB_CAPTURE_HIGH_TIME", "IOHWAB_CAPTURE_LOW_TIME", "IOHWAB_CAPTURE_EDGE_COUNT" });
        return result;
    }

    private delegate void IdentitySetter(string name, string macro);

    private static void SetIdentity(XmlElement container, IdentitySetter setter)
    {
        string name = ChildText(container, "SHORT-NAME");
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidDataException("Signal container SHORT-NAME is required.");
        setter(name, MakeMacroIdentifier(name));
    }

    private static void ValidateModel(Model model, List<string> errors)
    {
        var ids = new Dictionary<ushort, string>();
        var macros = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        Action<ushort, string, string> register = delegate(ushort id, string name, string macro)
        {
            string previous;
            if (ids.TryGetValue(id, out previous))
                errors.Add("Duplicate IoHwAbSignalId " + id.ToString(CultureInfo.InvariantCulture) + " in " + previous + " and " + name + ".");
            else
                ids[id] = name;
            if (macros.TryGetValue(macro, out previous))
                errors.Add("Signal names " + previous + " and " + name + " produce the same C macro " + macro + ".");
            else
                macros[macro] = name;
        };
        foreach (DigitalConfig x in model.Digital) register(x.SignalId, x.Name, x.MacroName);
        foreach (AnalogConfig x in model.Analog) register(x.SignalId, x.Name, x.MacroName);
        foreach (PwmConfig x in model.Pwm) register(x.SignalId, x.Name, x.MacroName);
        foreach (CaptureConfig x in model.Capture) register(x.SignalId, x.Name, x.MacroName);
        if (ids.Count == 0)
            model.Warnings.Add("No logical signals are configured; a valid empty runtime will be generated.");
    }

    private static Dictionary<string, string> ReadValues(XmlElement container)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        XmlElement parameterValues = DirectChild(container, "PARAMETER-VALUES");
        if (parameterValues == null)
            return values;
        foreach (XmlNode child in parameterValues.ChildNodes)
        {
            XmlElement valueElement = child as XmlElement;
            if ((valueElement == null) || !valueElement.LocalName.EndsWith("PARAM-VALUE", StringComparison.Ordinal))
                continue;
            string name = LastSegment(ChildText(valueElement, "DEFINITION-REF"));
            string value = ChildText(valueElement, "VALUE");
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidDataException("Parameter without DEFINITION-REF.");
            if (values.ContainsKey(name))
                throw new InvalidDataException("Duplicate parameter " + name + ".");
            values[name] = value;
        }
        return values;
    }

    private static string Required(Dictionary<string, string> values, string name)
    {
        string value;
        if (!values.TryGetValue(name, out value) || string.IsNullOrWhiteSpace(value))
            throw new InvalidDataException("Required parameter " + name + " is missing or empty.");
        return value.Trim();
    }

    private static string Optional(Dictionary<string, string> values, string name, string fallback)
    {
        string value;
        return values.TryGetValue(name, out value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : fallback;
    }

    private static bool ParseBoolean(string text, string name)
    {
        if (text.Equals("true", StringComparison.OrdinalIgnoreCase) || (text == "1"))
            return true;
        if (text.Equals("false", StringComparison.OrdinalIgnoreCase) || (text == "0"))
            return false;
        throw new InvalidDataException(name + " must be true, false, 1 or 0.");
    }

    private static ushort ParseUShort(string text, string name)
    {
        uint value = ParseUInt(text, name, 0U, ushort.MaxValue);
        return (ushort)value;
    }

    private static uint ParseUInt(string text, string name, uint minimum, uint maximum)
    {
        uint value;
        string normalized = text.Trim();
        bool valid = normalized.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? uint.TryParse(normalized.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value)
            : uint.TryParse(normalized, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        if (!valid || (value < minimum) || (value > maximum))
            throw new InvalidDataException(name + " must be in range " + minimum.ToString(CultureInfo.InvariantCulture) + ".." + maximum.ToString(CultureInfo.InvariantCulture) + ".");
        return value;
    }

    private static double ParseDouble(string text, string name)
    {
        double value;
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) || double.IsNaN(value) || double.IsInfinity(value))
            throw new InvalidDataException(name + " must be a finite floating-point value using '.' as the decimal separator.");
        return value;
    }

    private static string ParseEnum(string text, string name, string[] allowed)
    {
        string value = text.Trim().ToUpperInvariant();
        if (!allowed.Contains(value, StringComparer.Ordinal))
            throw new InvalidDataException(name + " must be one of: " + string.Join(", ", allowed) + ".");
        return value;
    }

    private static void GenerateInto(string stagingDir, string runtimeDir, string inputFile, Model model)
    {
        Directory.CreateDirectory(stagingDir);
        CopyDirectory(runtimeDir, stagingDir);
        string cmakeTemplate = Path.Combine(stagingDir, "CMakeLists.txt.template");
        if (File.Exists(cmakeTemplate))
            File.Move(cmakeTemplate, Path.Combine(stagingDir, "CMakeLists.txt"));
        string taskingTemplate = Path.Combine(stagingDir, "Tasking_AurixStudio.mk.template");
        string buildDir = Path.Combine(stagingDir, "build");
        Directory.CreateDirectory(buildDir);
        if (File.Exists(taskingTemplate))
            File.Move(taskingTemplate, Path.Combine(buildDir, "Tasking_AurixStudio.mk"));
        Directory.CreateDirectory(Path.Combine(stagingDir, "include"));
        Directory.CreateDirectory(Path.Combine(stagingDir, "src"));
        Directory.CreateDirectory(Path.Combine(stagingDir, "arxml"));
        Directory.CreateDirectory(Path.Combine(stagingDir, "report"));
        WriteConfigHeader(Path.Combine(stagingDir, "include", "IoHwAb_Cfg.h"), model);
        WriteConfigSource(Path.Combine(stagingDir, "src", "IoHwAb_Cfg.c"), model);
        File.Copy(inputFile, Path.Combine(stagingDir, "arxml", "IoHwAb_Active.arxml"), true);
        WriteReadme(Path.Combine(stagingDir, "README.md"), model);
        WriteReport(Path.Combine(stagingDir, "report", "IoHwAbGenerationReport.txt"), inputFile, model);
        File.WriteAllText(Path.Combine(stagingDir, MarkerName), "AUTOSAR Configurator IoHwAb generated output v1\r\n", new UTF8Encoding(false));
        ValidateGeneratedText(stagingDir);
        WriteManifest(Path.Combine(stagingDir, "report", "IoHwAbGenerationManifest.csv"), stagingDir);
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (string directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        {
            string relative = directory.Substring(source.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            Directory.CreateDirectory(Path.Combine(destination, relative));
        }
        foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            string relative = file.Substring(source.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string target = Path.Combine(destination, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(file, target, true);
        }
    }

    private static void WriteConfigHeader(string path, Model model)
    {
        var text = new StringBuilder();
        text.AppendLine("/* Auto-generated from IoHwAb ECUC. Do not edit. */");
        text.AppendLine("#ifndef IOHWAB_CFG_H");
        text.AppendLine("#define IOHWAB_CFG_H");
        text.AppendLine();
        text.AppendLine("#include \"IoHwAb_Types.h\"");
        text.AppendLine();
        text.AppendLine("#define IOHWAB_DEV_ERROR_DETECT " + OnOff(model.General.DevErrorDetect));
        text.AppendLine("#define IOHWAB_VERSION_INFO_API " + OnOff(model.General.VersionInfoApi));
        text.AppendLine("#define IOHWAB_SAFETY_CHECKS " + OnOff(model.General.SafetyChecks));
        text.AppendLine("#define IOHWAB_MAIN_FUNCTION_PERIOD_MS " + model.General.MainFunctionPeriodMs.ToString(CultureInfo.InvariantCulture) + "U");
        text.AppendLine("#define IOHWAB_INVALID_SIGNAL_HANDLING " + model.General.InvalidSignalHandling);
        text.AppendLine("#define IOHWAB_USE_DEFAULT_ON_FAILURE " + OnOff(model.General.InvalidSignalHandling == "IOHWAB_USE_DEFAULT"));
        text.AppendLine();
        text.AppendLine("#define IOHWAB_DIGITAL_SIGNAL_COUNT " + model.Digital.Count.ToString(CultureInfo.InvariantCulture) + "U");
        text.AppendLine("#define IOHWAB_ANALOG_SIGNAL_COUNT " + model.Analog.Count.ToString(CultureInfo.InvariantCulture) + "U");
        text.AppendLine("#define IOHWAB_PWM_SIGNAL_COUNT " + model.Pwm.Count.ToString(CultureInfo.InvariantCulture) + "U");
        text.AppendLine("#define IOHWAB_CAPTURE_SIGNAL_COUNT " + model.Capture.Count.ToString(CultureInfo.InvariantCulture) + "U");
        text.AppendLine();
        foreach (DigitalConfig item in model.Digital) WriteSignalMacro(text, item.MacroName, item.SignalId);
        foreach (AnalogConfig item in model.Analog) WriteSignalMacro(text, item.MacroName, item.SignalId);
        foreach (PwmConfig item in model.Pwm) WriteSignalMacro(text, item.MacroName, item.SignalId);
        foreach (CaptureConfig item in model.Capture) WriteSignalMacro(text, item.MacroName, item.SignalId);
        if ((model.Digital.Count + model.Analog.Count + model.Pwm.Count + model.Capture.Count) > 0)
            text.AppendLine();
        text.AppendLine("extern const IoHwAb_DigitalSignalConfigType IoHwAb_DigitalSignalConfig[(IOHWAB_DIGITAL_SIGNAL_COUNT > 0U) ? IOHWAB_DIGITAL_SIGNAL_COUNT : 1U];");
        text.AppendLine("extern const IoHwAb_AnalogSignalConfigType IoHwAb_AnalogSignalConfig[(IOHWAB_ANALOG_SIGNAL_COUNT > 0U) ? IOHWAB_ANALOG_SIGNAL_COUNT : 1U];");
        text.AppendLine("extern const IoHwAb_PwmSignalConfigType IoHwAb_PwmSignalConfig[(IOHWAB_PWM_SIGNAL_COUNT > 0U) ? IOHWAB_PWM_SIGNAL_COUNT : 1U];");
        text.AppendLine("extern const IoHwAb_CaptureSignalConfigType IoHwAb_CaptureSignalConfig[(IOHWAB_CAPTURE_SIGNAL_COUNT > 0U) ? IOHWAB_CAPTURE_SIGNAL_COUNT : 1U];");
        text.AppendLine("extern const uint16 IoHwAb_DigitalSignalCount;");
        text.AppendLine("extern const uint16 IoHwAb_AnalogSignalCount;");
        text.AppendLine("extern const uint16 IoHwAb_PwmSignalCount;");
        text.AppendLine("extern const uint16 IoHwAb_CaptureSignalCount;");
        text.AppendLine();
        text.AppendLine("#endif /* IOHWAB_CFG_H */");
        File.WriteAllText(path, text.ToString(), new UTF8Encoding(false));
    }

    private static void WriteSignalMacro(StringBuilder text, string macroName, ushort signalId)
    {
        text.AppendLine("#define IOHWAB_SIGNAL_" + macroName + " ((IoHwAb_SignalIdType)" + signalId.ToString(CultureInfo.InvariantCulture) + "U)");
    }

    private static void WriteConfigSource(string path, Model model)
    {
        var text = new StringBuilder();
        text.AppendLine("/* Auto-generated from IoHwAb ECUC. Do not edit. */");
        text.AppendLine("#include \"IoHwAb_Cfg.h\"");
        text.AppendLine();
        text.AppendLine("const IoHwAb_DigitalSignalConfigType IoHwAb_DigitalSignalConfig[(IOHWAB_DIGITAL_SIGNAL_COUNT > 0U) ? IOHWAB_DIGITAL_SIGNAL_COUNT : 1U] =");
        text.AppendLine("{");
        if (model.Digital.Count == 0)
            text.AppendLine("    { 0U, 0U, IOHWAB_DIGITAL_INPUT, IOHWAB_ACTIVE_HIGH, STD_LOW, STD_LOW, FALSE, \"\" }");
        else
            WriteDigitalRows(text, model.Digital);
        text.AppendLine("};");
        text.AppendLine("const uint16 IoHwAb_DigitalSignalCount = (uint16)IOHWAB_DIGITAL_SIGNAL_COUNT;");
        text.AppendLine();
        text.AppendLine("const IoHwAb_AnalogSignalConfigType IoHwAb_AnalogSignalConfig[(IOHWAB_ANALOG_SIGNAL_COUNT > 0U) ? IOHWAB_ANALOG_SIGNAL_COUNT : 1U] =");
        text.AppendLine("{");
        if (model.Analog.Count == 0)
            text.AppendLine("    { 0U, 0U, 0U, 0U, 1U, 0.0F, 1.0F, 1U, \"\", \"\" }");
        else
            WriteAnalogRows(text, model.Analog);
        text.AppendLine("};");
        text.AppendLine("const uint16 IoHwAb_AnalogSignalCount = (uint16)IOHWAB_ANALOG_SIGNAL_COUNT;");
        text.AppendLine();
        text.AppendLine("const IoHwAb_PwmSignalConfigType IoHwAb_PwmSignalConfig[(IOHWAB_PWM_SIGNAL_COUNT > 0U) ? IOHWAB_PWM_SIGNAL_COUNT : 1U] =");
        text.AppendLine("{");
        if (model.Pwm.Count == 0)
            text.AppendLine("    { 0U, 0U, 0U, 0U, 0U, 1000U, 1U, IOHWAB_ACTIVE_HIGH, \"\" }");
        else
            WritePwmRows(text, model.Pwm);
        text.AppendLine("};");
        text.AppendLine("const uint16 IoHwAb_PwmSignalCount = (uint16)IOHWAB_PWM_SIGNAL_COUNT;");
        text.AppendLine();
        text.AppendLine("const IoHwAb_CaptureSignalConfigType IoHwAb_CaptureSignalConfig[(IOHWAB_CAPTURE_SIGNAL_COUNT > 0U) ? IOHWAB_CAPTURE_SIGNAL_COUNT : 1U] =");
        text.AppendLine("{");
        if (model.Capture.Count == 0)
            text.AppendLine("    { 0U, 0U, IOHWAB_CAPTURE_PERIOD, \"\" }");
        else
            WriteCaptureRows(text, model.Capture);
        text.AppendLine("};");
        text.AppendLine("const uint16 IoHwAb_CaptureSignalCount = (uint16)IOHWAB_CAPTURE_SIGNAL_COUNT;");
        File.WriteAllText(path, text.ToString(), new UTF8Encoding(false));
    }

    private static void WriteDigitalRows(StringBuilder text, List<DigitalConfig> items)
    {
        for (int index = 0; index < items.Count; ++index)
        {
            DigitalConfig x = items[index];
            text.Append("    { ").Append(x.SignalId).Append("U, ").Append(x.ChannelId).Append("U, ").Append(x.Direction).Append(", ").Append(x.Polarity).Append(", ")
                .Append(LevelConstant(x.DefaultLevel)).Append(", ").Append(LevelConstant(x.SafeLevel)).Append(", ").Append(x.ReadbackEnabled ? "TRUE" : "FALSE")
                .Append(", \"").Append(EscapeCString(x.Name)).Append("\" }");
            text.AppendLine(index + 1 < items.Count ? "," : "");
        }
    }

    private static void WriteAnalogRows(StringBuilder text, List<AnalogConfig> items)
    {
        for (int index = 0; index < items.Count; ++index)
        {
            AnalogConfig x = items[index];
            text.Append("    { ").Append(x.SignalId).Append("U, ").Append(x.GroupId).Append("U, ").Append(x.ChannelId).Append("U, ")
                .Append(x.RawMinimum.ToString(CultureInfo.InvariantCulture)).Append("U, ").Append(x.RawMaximum.ToString(CultureInfo.InvariantCulture)).Append("U, ")
                .Append(FloatLiteral(x.PhysicalMinimum)).Append(", ").Append(FloatLiteral(x.PhysicalMaximum)).Append(", ").Append(x.FilterSamples).Append("U, \"")
                .Append(EscapeCString(x.Unit)).Append("\", \"").Append(EscapeCString(x.Name)).Append("\" }");
            text.AppendLine(index + 1 < items.Count ? "," : "");
        }
    }

    private static void WritePwmRows(StringBuilder text, List<PwmConfig> items)
    {
        for (int index = 0; index < items.Count; ++index)
        {
            PwmConfig x = items[index];
            text.Append("    { ").Append(x.SignalId).Append("U, ").Append(x.ChannelId).Append("U, ").Append(x.DefaultDuty).Append("U, ").Append(x.SafeDuty).Append("U, ")
                .Append(x.MinimumDuty).Append("U, ").Append(x.MaximumDuty).Append("U, ").Append(x.PeriodTicks.ToString(CultureInfo.InvariantCulture)).Append("U, ")
                .Append(x.Polarity).Append(", \"").Append(EscapeCString(x.Name)).Append("\" }");
            text.AppendLine(index + 1 < items.Count ? "," : "");
        }
    }

    private static void WriteCaptureRows(StringBuilder text, List<CaptureConfig> items)
    {
        for (int index = 0; index < items.Count; ++index)
        {
            CaptureConfig x = items[index];
            text.Append("    { ").Append(x.SignalId).Append("U, ").Append(x.ChannelId).Append("U, ").Append(x.Measurement).Append(", \"").Append(EscapeCString(x.Name)).Append("\" }");
            text.AppendLine(index + 1 < items.Count ? "," : "");
        }
    }

    private static void WriteReadme(string path, Model model)
    {
        var text = new StringBuilder();
        text.AppendLine("# Generated IO Hardware Abstraction");
        text.AppendLine();
        text.AppendLine("This project contains a target-independent IoHwAb runtime and generated configuration for " +
            model.Digital.Count.ToString(CultureInfo.InvariantCulture) + " digital, " +
            model.Analog.Count.ToString(CultureInfo.InvariantCulture) + " analog, " +
            model.Pwm.Count.ToString(CultureInfo.InvariantCulture) + " PWM and " +
            model.Capture.Count.ToString(CultureInfo.InvariantCulture) + " capture signals.");
        text.AppendLine();
        text.AppendLine("## Integration");
        text.AppendLine();
        text.AppendLine("1. Keep `include/IoHwAb_Cfg.h`, `include/IoHwAb*.h`, `src/IoHwAb.c` and `src/IoHwAb_Cfg.c` generated and read-only.");
        text.AppendLine("2. Copy `adapter/IoHwAb_Mcal_Tc375_iLLD.c.example` into the ECU project and implement every adapter function using verified TC375 iLLD or MC-ISAR symbols.");
        text.AppendLine("3. Include `build/Tasking_AurixStudio.mk` from the known-good ADS project or add the same sources/include path in the IDE.");
        text.AppendLine("4. Keep `test/IoHwAb_Mcal_Host.c` out of the ECU image; it is only for the host regression.");
        text.AppendLine("5. Verify channel ownership, initialization order, exclusive areas, PWM fail-safe behavior, DET/DEM routing and all physical scaling before flashing hardware.");
        text.AppendLine();
        text.AppendLine("## Host regression");
        text.AppendLine();
        text.AppendLine("Build `CMakeLists.txt` with a C99 compiler and run `iohwab_host_test`. The host adapter exercises polarity, readback, ADC filtering/scaling, PWM limits, capture and safe-state transitions without TC375 hardware.");
        text.AppendLine();
        text.AppendLine("IoHwAb is a project-specific ECU Abstraction component; this package does not claim a universal standardized AUTOSAR IoHwAb ECUC schema or include proprietary Infineon drivers.");
        File.WriteAllText(path, text.ToString(), new UTF8Encoding(false));
    }

    private static void WriteReport(string path, string inputFile, Model model)
    {
        var text = new StringBuilder();
        text.AppendLine("AUTOSAR Configurator - IoHwAb Generation Report");
        text.AppendLine("Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        text.AppendLine("Input: " + inputFile);
        text.AppendLine("Digital signals: " + model.Digital.Count.ToString(CultureInfo.InvariantCulture));
        text.AppendLine("Analog signals: " + model.Analog.Count.ToString(CultureInfo.InvariantCulture));
        text.AppendLine("PWM signals: " + model.Pwm.Count.ToString(CultureInfo.InvariantCulture));
        text.AppendLine("Capture signals: " + model.Capture.Count.ToString(CultureInfo.InvariantCulture));
        text.AppendLine("Main function period: " + model.General.MainFunctionPeriodMs.ToString(CultureInfo.InvariantCulture) + " ms");
        text.AppendLine();
        text.AppendLine("Warnings:");
        if (model.Warnings.Count == 0)
            text.AppendLine("None");
        else
            foreach (string warning in model.Warnings) text.AppendLine("- " + warning);
        text.AppendLine();
        text.AppendLine("Target boundary: complete and review IoHwAb_Mcal against the exact TC375 board, derivative, iLLD/MCAL version, initialization sequence and safety concept.");
        File.WriteAllText(path, text.ToString(), new UTF8Encoding(false));
    }

    private static void WriteManifest(string path, string root)
    {
        var lines = new List<string>();
        lines.Add("RelativePath,SHA256,SizeBytes");
        foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            if (file.Equals(path, StringComparison.OrdinalIgnoreCase))
                continue;
            string relative = file.Substring(root.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Replace('\\', '/');
            lines.Add(Csv(relative) + "," + Csv(HashFile(file)) + "," + new FileInfo(file).Length.ToString(CultureInfo.InvariantCulture));
        }
        File.WriteAllLines(path, lines.ToArray(), new UTF8Encoding(false));
    }

    private static string HashFile(string path)
    {
        using (SHA256 hash = SHA256.Create())
        using (FileStream stream = File.OpenRead(path))
            return string.Concat(hash.ComputeHash(stream).Select(x => x.ToString("x2", CultureInfo.InvariantCulture)).ToArray());
    }

    private static void ValidateGeneratedText(string root)
    {
        foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
        {
            string extension = Path.GetExtension(file);
            if (!new[] { ".c", ".h", ".md", ".mk", ".txt", ".csv", ".arxml" }.Contains(extension, StringComparer.OrdinalIgnoreCase))
                continue;
            string content = File.ReadAllText(file);
            if (content.Contains("@@") || content.Contains("${IOHWAB_TOKEN}"))
                throw new InvalidDataException("Unresolved template token in " + file);
        }
    }

    private static void CommitGeneratedDirectory(string stagingDir, string outputDir)
    {
        string backupDir = outputDir + ".backup-" + Guid.NewGuid().ToString("N");
        bool hadPrevious = Directory.Exists(outputDir);
        try
        {
            if (hadPrevious)
                Directory.Move(outputDir, backupDir);
            Directory.Move(stagingDir, outputDir);
            if (Directory.Exists(backupDir))
                Directory.Delete(backupDir, true);
        }
        catch
        {
            if (!Directory.Exists(outputDir) && Directory.Exists(backupDir))
                Directory.Move(backupDir, outputDir);
            throw;
        }
    }

    private static XmlElement DirectChild(XmlElement parent, string localName)
    {
        foreach (XmlNode node in parent.ChildNodes)
        {
            XmlElement element = node as XmlElement;
            if ((element != null) && (element.LocalName == localName))
                return element;
        }
        return null;
    }

    private static string ChildText(XmlElement parent, string localName)
    {
        XmlElement child = DirectChild(parent, localName);
        return child == null ? "" : (child.InnerText ?? "").Trim();
    }

    private static string LastSegment(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return "";
        string normalized = path.Trim().TrimEnd('/');
        int separator = normalized.LastIndexOf('/');
        return separator >= 0 ? normalized.Substring(separator + 1) : normalized;
    }

    private static string MakeMacroIdentifier(string value)
    {
        var text = new StringBuilder();
        foreach (char character in value)
        {
            if (((character >= 'A') && (character <= 'Z')) || ((character >= 'a') && (character <= 'z')) || ((character >= '0') && (character <= '9')) || (character == '_'))
                text.Append(char.ToUpperInvariant(character));
            else
                text.Append('_');
        }
        if ((text.Length == 0) || ((text[0] >= '0') && (text[0] <= '9')))
            text.Insert(0, '_');
        return text.ToString();
    }

    private static string LevelConstant(string value)
    {
        return value == "IOHWAB_HIGH" ? "STD_HIGH" : "STD_LOW";
    }

    private static string OnOff(bool value)
    {
        return value ? "STD_ON" : "STD_OFF";
    }

    private static string FloatLiteral(double value)
    {
        string text = value.ToString("R", CultureInfo.InvariantCulture);
        if ((text.IndexOf('.') < 0) && (text.IndexOf('E') < 0) && (text.IndexOf('e') < 0))
            text += ".0";
        return text + "F";
    }

    private static string EscapeCString(string value)
    {
        return (value ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
    }

    private static string Csv(string value)
    {
        return "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
    }
}
