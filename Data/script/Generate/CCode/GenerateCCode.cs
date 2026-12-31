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
    private const string OutputMarkerName = ".autosar-ecuc-snapshot-generated";

    private class GeneratorOptions
    {
        public string OutputDirectory = "Generated\\EcucSnapshot";
        public bool GenerateConfiguredOnly = false;
        public bool GenerateRegistry = true;
        public bool GenerateCMake = true;
        public bool CleanKnownGeneratedFiles = true;
    }

    private class ConfigEntry
    {
        public string Name;
        public string DefinitionRef;
        public string ContainerPath;
        public string Kind;
        public string Value;
        public string Macro;
    }

    private class ContainerInfo
    {
        public string Name;
        public string DefinitionRef;
        public string Path;
        public string ParentPath;
        public int Index;
    }

    private class ModuleModel
    {
        public string Name;
        public string DefinitionRef;
        public string SourceFile;
        public List<ConfigEntry> Entries = new List<ConfigEntry>();
        public List<ContainerInfo> Containers = new List<ContainerInfo>();
    }

    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir = AppContext.BaseDirectory;
            string instanceDir = (AppContext.GetData("EcucInstanceDirectory") as string ?? Path.Combine(baseDir, "Data", "instance"));
            string configFile = Path.Combine(baseDir, "Data", "generate", "GeneratorConfig.ini");
            GeneratorOptions options = LoadOptions(configFile);
            string generatedRoot = Path.GetFullPath(Path.Combine(baseDir, "Generated"));
            string outputDir = Path.GetFullPath(Path.IsPathRooted(options.OutputDirectory)
                ? options.OutputDirectory
                : Path.Combine(baseDir, options.OutputDirectory));
            ValidateOutputDirectory(generatedRoot, outputDir);

            if (!Directory.Exists(instanceDir))
                throw new DirectoryNotFoundException("AUTOSAR instance directory not found: " + instanceDir);

            var warnings = new List<string>();
            var errors = new List<string>();
            List<ModuleModel> modules = LoadModules(instanceDir, warnings, errors);
            ValidateModels(modules, errors);
            if (errors.Count > 0)
                throw new InvalidDataException("Code generation stopped because the ECUC input is not safe to generate.\r\n\r\n" + string.Join("\r\n", errors.Take(20).ToArray()));
            if (modules.Count == 0)
                throw new InvalidDataException("No ECUC-MODULE-CONFIGURATION-VALUES were found in " + instanceDir);

            if (options.GenerateConfiguredOnly)
                modules = modules.Where(m => m.Entries.Count > 0 || m.Containers.Count > 0).ToList();
            if (modules.Count == 0)
                throw new InvalidDataException("No configured ECUC modules remain after applying GenerateConfiguredOnly.");

            Directory.CreateDirectory(generatedRoot);
            string stagingDir = Path.Combine(generatedRoot, ".ecuc-staging-" + Guid.NewGuid().ToString("N"));
            try
            {
                string includeDir = Path.Combine(stagingDir, "include");
                string srcDir = Path.Combine(stagingDir, "src");
                string reportDir = Path.Combine(stagingDir, "report");
                Directory.CreateDirectory(includeDir);
                Directory.CreateDirectory(srcDir);
                Directory.CreateDirectory(reportDir);

                WriteCommonTypes(includeDir);
                foreach (ModuleModel module in modules)
                {
                    AssignMacros(module);
                    WriteModuleHeader(includeDir, module);
                    WriteModuleSource(srcDir, module);
                }

                if (options.GenerateRegistry)
                    WriteRegistry(includeDir, srcDir, modules);
                if (options.GenerateCMake)
                    WriteCMake(stagingDir, modules, options.GenerateRegistry);

                WriteReport(reportDir, outputDir, modules, warnings, options);
                WriteManifest(reportDir, modules);
                WriteGeneratedReadme(stagingDir, modules.Count, options);
                File.WriteAllText(Path.Combine(stagingDir, OutputMarkerName), "AUTOSAR Configurator ECUC snapshot output v2\r\n", new UTF8Encoding(false));
                ValidateGeneratedFiles(stagingDir);
                CommitGeneratedDirectory(stagingDir, outputDir);
            }
            finally
            {
                if (Directory.Exists(stagingDir)) Directory.Delete(stagingDir, true);
            }

            int totalEntries = modules.Sum(m => m.Entries.Count);
            int totalContainers = modules.Sum(m => m.Containers.Count);
            string message =
                "AUTOSAR C code generation completed.\r\n\r\n" +
                "Modules: " + modules.Count.ToString(CultureInfo.InvariantCulture) + "\r\n" +
                "Containers: " + totalContainers.ToString(CultureInfo.InvariantCulture) + "\r\n" +
                "Parameters/references: " + totalEntries.ToString(CultureInfo.InvariantCulture) + "\r\n\r\n" +
                "Output: " + outputDir + "\r\n\r\n" +
                "Generated code is a vendor-neutral ECUC configuration snapshot. For production MCAL/BSW, map these generated values to the data structures supplied by your AUTOSAR stack vendor.";

            Console.WriteLine(message);
            if (warnings.Count > 0)
                Console.WriteLine("Generation warnings: " + warnings.Count.ToString(CultureInfo.InvariantCulture) + ". See " + Path.Combine(outputDir, "report", "GenerationReport.txt"));
            MessageBox.Show(message, "AUTOSAR C Code Generator", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Console.WriteLine("C code generation failed: " + ex);
            MessageBox.Show(ex.Message, "C Code Generation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static GeneratorOptions LoadOptions(string path)
    {
        var o = new GeneratorOptions();
        if (!File.Exists(path)) return o;
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
            int eq = line.IndexOf('=');
            if (eq <= 0) continue;
            string key = line.Substring(0, eq).Trim();
            string value = line.Substring(eq + 1).Trim();
            if (key.Equals("OutputDirectory", StringComparison.OrdinalIgnoreCase)) o.OutputDirectory = value;
            else if (key.Equals("GenerateConfiguredOnly", StringComparison.OrdinalIgnoreCase)) o.GenerateConfiguredOnly = ParseBool(value, o.GenerateConfiguredOnly);
            else if (key.Equals("GenerateRegistry", StringComparison.OrdinalIgnoreCase)) o.GenerateRegistry = ParseBool(value, o.GenerateRegistry);
            else if (key.Equals("GenerateCMake", StringComparison.OrdinalIgnoreCase)) o.GenerateCMake = ParseBool(value, o.GenerateCMake);
            else if (key.Equals("CleanKnownGeneratedFiles", StringComparison.OrdinalIgnoreCase)) o.CleanKnownGeneratedFiles = ParseBool(value, o.CleanKnownGeneratedFiles);
        }
        if (string.IsNullOrWhiteSpace(o.OutputDirectory)) o.OutputDirectory = "Generated\\EcucSnapshot";
        return o;
    }

    private static bool ParseBool(string text, bool fallback)
    {
        bool v;
        if (bool.TryParse(text, out v)) return v;
        if (text == "1" || text.Equals("yes", StringComparison.OrdinalIgnoreCase) || text.Equals("on", StringComparison.OrdinalIgnoreCase)) return true;
        if (text == "0" || text.Equals("no", StringComparison.OrdinalIgnoreCase) || text.Equals("off", StringComparison.OrdinalIgnoreCase)) return false;
        return fallback;
    }

    private static void ValidateOutputDirectory(string generatedRoot, string outputDir)
    {
        string root = generatedRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (outputDir.Equals(generatedRoot, StringComparison.OrdinalIgnoreCase) ||
            !outputDir.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("OutputDirectory must be a dedicated subdirectory below Generated.");
        RejectReparsePoints(generatedRoot, outputDir);
        if (Directory.Exists(outputDir))
        {
            if (Directory.EnumerateFileSystemEntries(outputDir).Any() && !File.Exists(Path.Combine(outputDir, OutputMarkerName)))
                throw new InvalidDataException("OutputDirectory contains files not owned by this generator: " + outputDir);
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

    private static void ValidateModels(List<ModuleModel> modules, List<string> errors)
    {
        var moduleNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (ModuleModel module in modules)
        {
            string previous;
            if (moduleNames.TryGetValue(module.Name, out previous))
                errors.Add("C identifier collision: modules from " + previous + " and " + module.SourceFile + " both generate " + module.Name + "_Cfg.*.");
            else
                moduleNames[module.Name] = module.SourceFile;
            if (string.IsNullOrWhiteSpace(module.DefinitionRef))
                errors.Add(module.SourceFile + ": module " + module.Name + " has no DEFINITION-REF.");

            var containerPaths = new HashSet<string>(StringComparer.Ordinal);
            var containerMacros = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (ContainerInfo container in module.Containers)
            {
                if (!containerPaths.Add(container.Path))
                    errors.Add(module.SourceFile + ": duplicate container path " + module.Name + "/" + container.Path + ".");
                if (string.IsNullOrWhiteSpace(container.DefinitionRef))
                    errors.Add(module.SourceFile + ": container " + module.Name + "/" + container.Path + " has no DEFINITION-REF.");
                string containerMacro = MakeMacroIdentifier(module.Name + "_CFG_CONTAINER_" + container.Path.Replace('/', '_') + "_INDEX");
                if (containerMacro.Length > 180)
                    containerMacro = containerMacro.Substring(0, 160) + "_" + Fnv1a(containerMacro).ToString("X8", CultureInfo.InvariantCulture);
                string previousPath;
                if (containerMacros.TryGetValue(containerMacro, out previousPath))
                    errors.Add(module.SourceFile + ": container paths " + previousPath + " and " + container.Path + " produce the same C macro " + containerMacro + ".");
                else
                    containerMacros[containerMacro] = container.Path;
            }
            foreach (ConfigEntry entry in module.Entries)
                if (string.IsNullOrWhiteSpace(entry.DefinitionRef))
                    errors.Add(module.SourceFile + ": value " + entry.Name + " at " + entry.ContainerPath + " has no DEFINITION-REF.");
        }
    }

    private static List<ModuleModel> LoadModules(string instanceDir, List<string> warnings, List<string> errors)
    {
        var modules = new List<ModuleModel>();
        var identities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string file in Directory.GetFiles(instanceDir, "*.arxml").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var doc = new XmlDocument();
                doc.PreserveWhitespace = false;
                doc.Load(file);
                XmlNodeList nodes = doc.SelectNodes("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']");
                if (nodes == null) continue;
                foreach (XmlNode n in nodes)
                {
                    XmlElement moduleElement = n as XmlElement;
                    if (moduleElement == null) continue;
                    string name = ChildText(moduleElement, "SHORT-NAME");
                    string defRef = ChildText(moduleElement, "DEFINITION-REF");
                    if (string.IsNullOrWhiteSpace(name)) name = LastSegment(defRef);
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        errors.Add(Path.GetFileName(file) + ": ECUC module has no SHORT-NAME or DEFINITION-REF and cannot be generated safely.");
                        continue;
                    }
                    string identity = name + "|" + defRef;
                    if (!identities.Add(identity))
                    {
                        errors.Add(Path.GetFileName(file) + ": duplicate ECUC module identity: " + identity + ".");
                        continue;
                    }
                    var model = new ModuleModel();
                    model.Name = MakeCIdentifier(name);
                    model.DefinitionRef = defRef ?? "";
                    model.SourceFile = Path.GetFileName(file);
                    ReadModulePayload(moduleElement, model, warnings);
                    modules.Add(model);
                }
            }
            catch (Exception ex)
            {
                errors.Add(Path.GetFileName(file) + ": " + ex.Message);
            }
        }
        return modules;
    }

    private static void ReadModulePayload(XmlElement moduleElement, ModuleModel module, List<string> warnings)
    {
        ReadValues(moduleElement, module.Name, module, warnings);
        XmlElement containers = DirectChild(moduleElement, "CONTAINERS");
        if (containers == null) return;
        int localIndex = 0;
        foreach (XmlNode n in containers.ChildNodes)
        {
            XmlElement c = n as XmlElement;
            if (c == null || c.LocalName != "ECUC-CONTAINER-VALUE") continue;
            ReadContainer(c, module.Name, "", module, warnings, ref localIndex);
        }
    }

    private static void ReadContainer(XmlElement container, string moduleName, string parentPath, ModuleModel module, List<string> warnings, ref int runningIndex)
    {
        string shortName = ChildText(container, "SHORT-NAME");
        string defRef = ChildText(container, "DEFINITION-REF");
        if (string.IsNullOrWhiteSpace(shortName)) shortName = LastSegment(defRef);
        if (string.IsNullOrWhiteSpace(shortName)) shortName = "Container" + runningIndex.ToString(CultureInfo.InvariantCulture);
        string path = string.IsNullOrEmpty(parentPath) ? shortName : parentPath + "/" + shortName;

        var info = new ContainerInfo();
        info.Name = shortName;
        info.DefinitionRef = defRef ?? "";
        info.Path = path;
        info.ParentPath = parentPath ?? "";
        info.Index = runningIndex++;
        module.Containers.Add(info);

        ReadValues(container, path, module, warnings);

        XmlElement sub = DirectChild(container, "SUB-CONTAINERS");
        if (sub == null) return;
        foreach (XmlNode n in sub.ChildNodes)
        {
            XmlElement c = n as XmlElement;
            if (c == null || c.LocalName != "ECUC-CONTAINER-VALUE") continue;
            ReadContainer(c, moduleName, path, module, warnings, ref runningIndex);
        }
    }

    private static void ReadValues(XmlElement owner, string containerPath, ModuleModel module, List<string> warnings)
    {
        XmlElement parameters = DirectChild(owner, "PARAMETER-VALUES");
        if (parameters != null)
        {
            foreach (XmlNode n in parameters.ChildNodes)
            {
                XmlElement p = n as XmlElement;
                if (p == null) continue;
                string local = p.LocalName;
                if (!local.EndsWith("PARAM-VALUE", StringComparison.Ordinal)) continue;
                string defRef = ChildText(p, "DEFINITION-REF");
                string value = ChildText(p, "VALUE");
                if (value == null) value = "";
                AddEntry(module, containerPath, defRef, local.IndexOf("NUMERICAL", StringComparison.OrdinalIgnoreCase) >= 0 ? "NUMERIC" : "TEXT", value, warnings);
            }
        }

        XmlElement references = DirectChild(owner, "REFERENCE-VALUES");
        if (references != null)
        {
            foreach (XmlNode n in references.ChildNodes)
            {
                XmlElement r = n as XmlElement;
                if (r == null) continue;
                if (!r.LocalName.EndsWith("REFERENCE-VALUE", StringComparison.Ordinal)) continue;
                string defRef = ChildText(r, "DEFINITION-REF");
                string value = ChildText(r, "VALUE-REF");
                if (value == null)
                {
                    XmlNode valueNode = r.SelectSingleNode(".//*[local-name()='VALUE-REF']");
                    if (valueNode == null) valueNode = r.SelectSingleNode(".//*[local-name()='TARGET-REF']");
                    value = valueNode == null ? "" : valueNode.InnerText;
                }
                AddEntry(module, containerPath, defRef, "REFERENCE", value, warnings);
            }
        }
    }

    private static void AddEntry(ModuleModel module, string containerPath, string defRef, string kind, string value, List<string> warnings)
    {
        string name = LastSegment(defRef);
        if (string.IsNullOrWhiteSpace(name))
        {
            name = "Value" + module.Entries.Count.ToString(CultureInfo.InvariantCulture);
            warnings.Add(module.Name + ": value without DEFINITION-REF at " + containerPath + ".");
        }
        var e = new ConfigEntry();
        e.Name = name;
        e.DefinitionRef = defRef ?? "";
        e.ContainerPath = containerPath ?? "";
        e.Kind = kind;
        e.Value = value ?? "";
        module.Entries.Add(e);
    }

    private static void AssignMacros(ModuleModel module)
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (ConfigEntry e in module.Entries)
        {
            string raw = module.Name + "_CFG_" + e.ContainerPath.Replace('/', '_') + "_" + e.Name;
            string macro = MakeMacroIdentifier(raw);
            if (macro.Length > 180) macro = macro.Substring(0, 160) + "_" + Fnv1a(raw).ToString("X8", CultureInfo.InvariantCulture);
            string baseMacro = macro;
            int suffix = 2;
            while (!used.Add(macro))
            {
                macro = baseMacro + "_" + suffix.ToString(CultureInfo.InvariantCulture);
                suffix++;
            }
            e.Macro = macro;
        }
    }

    private static void WriteCommonTypes(string includeDir)
    {
        var sb = new StringBuilder();
        sb.AppendLine("/* Auto-generated by AUTOSAR Configurator C Code Generator. */");
        sb.AppendLine("/* Vendor-neutral ECUC snapshot types; not a replacement for vendor MCAL/BSW types. */");
        sb.AppendLine("#ifndef AUTOSAR_CFG_TYPES_H");
        sb.AppendLine("#define AUTOSAR_CFG_TYPES_H");
        sb.AppendLine();
        sb.AppendLine("#include <stdint.h>");
        sb.AppendLine();
        sb.AppendLine("#ifdef __cplusplus");
        sb.AppendLine("extern \"C\" {");
        sb.AppendLine("#endif");
        sb.AppendLine();
        sb.AppendLine("typedef enum");
        sb.AppendLine("{");
        sb.AppendLine("    AUTOSAR_CFG_VALUE_NUMERIC = 0,");
        sb.AppendLine("    AUTOSAR_CFG_VALUE_TEXT = 1,");
        sb.AppendLine("    AUTOSAR_CFG_VALUE_REFERENCE = 2");
        sb.AppendLine("} Autosar_CfgValueKind;");
        sb.AppendLine();
        sb.AppendLine("typedef struct");
        sb.AppendLine("{");
        sb.AppendLine("    const char *name;");
        sb.AppendLine("    const char *definitionRef;");
        sb.AppendLine("    const char *containerPath;");
        sb.AppendLine("    Autosar_CfgValueKind kind;");
        sb.AppendLine("    const char *value;");
        sb.AppendLine("} Autosar_CfgEntry;");
        sb.AppendLine();
        sb.AppendLine("typedef struct");
        sb.AppendLine("{");
        sb.AppendLine("    const char *name;");
        sb.AppendLine("    const char *definitionRef;");
        sb.AppendLine("    const char *path;");
        sb.AppendLine("    const char *parentPath;");
        sb.AppendLine("    uint32_t index;");
        sb.AppendLine("} Autosar_CfgContainer;");
        sb.AppendLine();
        sb.AppendLine("typedef struct");
        sb.AppendLine("{");
        sb.AppendLine("    const char *moduleName;");
        sb.AppendLine("    const char *definitionRef;");
        sb.AppendLine("    const Autosar_CfgEntry *entries;");
        sb.AppendLine("    uint32_t entryCount;");
        sb.AppendLine("    const Autosar_CfgContainer *containers;");
        sb.AppendLine("    uint32_t containerCount;");
        sb.AppendLine("} Autosar_CfgModuleDescriptor;");
        sb.AppendLine();
        sb.AppendLine("#ifdef __cplusplus");
        sb.AppendLine("}");
        sb.AppendLine("#endif");
        sb.AppendLine();
        sb.AppendLine("#endif /* AUTOSAR_CFG_TYPES_H */");
        File.WriteAllText(Path.Combine(includeDir, "Autosar_CfgTypes.h"), sb.ToString(), new UTF8Encoding(false));
    }

    private static void WriteModuleHeader(string includeDir, ModuleModel m)
    {
        string guard = MakeMacroIdentifier(m.Name + "_CFG_H");
        string prefix = MakeMacroIdentifier(m.Name + "_CFG");
        var sb = new StringBuilder();
        sb.AppendLine("/* Auto-generated. Source: " + EscapeCComment(m.SourceFile) + " */");
        sb.AppendLine("/* Module definition: " + EscapeCComment(m.DefinitionRef) + " */");
        sb.AppendLine("#ifndef " + guard);
        sb.AppendLine("#define " + guard);
        sb.AppendLine();
        sb.AppendLine("#include \"Autosar_CfgTypes.h\"");
        sb.AppendLine();
        sb.AppendLine("#define " + prefix + "_GENERATED 1U");
        sb.AppendLine("#define " + prefix + "_ENTRY_COUNT " + m.Entries.Count.ToString(CultureInfo.InvariantCulture) + "U");
        sb.AppendLine("#define " + prefix + "_CONTAINER_COUNT " + m.Containers.Count.ToString(CultureInfo.InvariantCulture) + "U");
        sb.AppendLine();

        foreach (ContainerInfo c in m.Containers)
        {
            string cm = MakeMacroIdentifier(m.Name + "_CFG_CONTAINER_" + c.Path.Replace('/', '_') + "_INDEX");
            if (cm.Length > 180) cm = cm.Substring(0, 160) + "_" + Fnv1a(cm).ToString("X8", CultureInfo.InvariantCulture);
            sb.AppendLine("#define " + cm + " " + c.Index.ToString(CultureInfo.InvariantCulture) + "U");
        }
        if (m.Containers.Count > 0) sb.AppendLine();

        foreach (ConfigEntry e in m.Entries)
        {
            sb.AppendLine("/* " + EscapeCComment(e.DefinitionRef) + " */");
            sb.AppendLine("#define " + e.Macro + " " + ToMacroValue(e));
        }
        if (m.Entries.Count > 0) sb.AppendLine();

        sb.AppendLine("extern const Autosar_CfgEntry " + m.Name + "_CfgEntries[];");
        sb.AppendLine("extern const uint32_t " + m.Name + "_CfgEntryCount;");
        sb.AppendLine("extern const Autosar_CfgContainer " + m.Name + "_CfgContainers[];");
        sb.AppendLine("extern const uint32_t " + m.Name + "_CfgContainerCount;");
        sb.AppendLine();
        sb.AppendLine("#endif /* " + guard + " */");
        File.WriteAllText(Path.Combine(includeDir, m.Name + "_Cfg.h"), sb.ToString(), new UTF8Encoding(false));
    }

    private static void WriteModuleSource(string srcDir, ModuleModel m)
    {
        var sb = new StringBuilder();
        sb.AppendLine("/* Auto-generated vendor-neutral ECUC configuration snapshot. */");
        sb.AppendLine("#include \"" + m.Name + "_Cfg.h\"");
        sb.AppendLine();
        sb.AppendLine("const Autosar_CfgEntry " + m.Name + "_CfgEntries[] =");
        sb.AppendLine("{");
        if (m.Entries.Count == 0)
        {
            sb.AppendLine("    { (const char *)0, (const char *)0, (const char *)0, AUTOSAR_CFG_VALUE_TEXT, (const char *)0 }");
        }
        else
        {
            for (int i = 0; i < m.Entries.Count; i++)
            {
                ConfigEntry e = m.Entries[i];
                string kind = e.Kind == "NUMERIC" ? "AUTOSAR_CFG_VALUE_NUMERIC" : (e.Kind == "REFERENCE" ? "AUTOSAR_CFG_VALUE_REFERENCE" : "AUTOSAR_CFG_VALUE_TEXT");
                sb.Append("    { \"").Append(EscapeCString(e.Name)).Append("\", \"").Append(EscapeCString(e.DefinitionRef)).Append("\", \"").Append(EscapeCString(e.ContainerPath)).Append("\", ").Append(kind).Append(", \"").Append(EscapeCString(e.Value)).Append("\" }");
                if (i + 1 < m.Entries.Count) sb.Append(",");
                sb.AppendLine();
            }
        }
        sb.AppendLine("};");
        sb.AppendLine("const uint32_t " + m.Name + "_CfgEntryCount = " + m.Entries.Count.ToString(CultureInfo.InvariantCulture) + "U;");
        sb.AppendLine();
        sb.AppendLine("const Autosar_CfgContainer " + m.Name + "_CfgContainers[] =");
        sb.AppendLine("{");
        if (m.Containers.Count == 0)
        {
            sb.AppendLine("    { (const char *)0, (const char *)0, (const char *)0, (const char *)0, 0U }");
        }
        else
        {
            for (int i = 0; i < m.Containers.Count; i++)
            {
                ContainerInfo c = m.Containers[i];
                sb.Append("    { \"").Append(EscapeCString(c.Name)).Append("\", \"").Append(EscapeCString(c.DefinitionRef)).Append("\", \"").Append(EscapeCString(c.Path)).Append("\", \"").Append(EscapeCString(c.ParentPath)).Append("\", ").Append(c.Index.ToString(CultureInfo.InvariantCulture)).Append("U }");
                if (i + 1 < m.Containers.Count) sb.Append(",");
                sb.AppendLine();
            }
        }
        sb.AppendLine("};");
        sb.AppendLine("const uint32_t " + m.Name + "_CfgContainerCount = " + m.Containers.Count.ToString(CultureInfo.InvariantCulture) + "U;");
        File.WriteAllText(Path.Combine(srcDir, m.Name + "_Cfg.c"), sb.ToString(), new UTF8Encoding(false));
    }

    private static void WriteRegistry(string includeDir, string srcDir, List<ModuleModel> modules)
    {
        var h = new StringBuilder();
        h.AppendLine("/* Auto-generated AUTOSAR ECUC module registry. */");
        h.AppendLine("#ifndef AUTOSAR_CFG_REGISTRY_H");
        h.AppendLine("#define AUTOSAR_CFG_REGISTRY_H");
        h.AppendLine("#include \"Autosar_CfgTypes.h\"");
        h.AppendLine("extern const Autosar_CfgModuleDescriptor Autosar_CfgModules[];");
        h.AppendLine("extern const uint32_t Autosar_CfgModuleCount;");
        h.AppendLine("#endif /* AUTOSAR_CFG_REGISTRY_H */");
        File.WriteAllText(Path.Combine(includeDir, "Autosar_CfgRegistry.h"), h.ToString(), new UTF8Encoding(false));

        var c = new StringBuilder();
        c.AppendLine("/* Auto-generated AUTOSAR ECUC module registry. */");
        c.AppendLine("#include \"Autosar_CfgRegistry.h\"");
        foreach (ModuleModel m in modules) c.AppendLine("#include \"" + m.Name + "_Cfg.h\"");
        c.AppendLine();
        c.AppendLine("const Autosar_CfgModuleDescriptor Autosar_CfgModules[] =");
        c.AppendLine("{");
        if (modules.Count == 0)
        {
            c.AppendLine("    { (const char *)0, (const char *)0, (const Autosar_CfgEntry *)0, 0U, (const Autosar_CfgContainer *)0, 0U }");
        }
        else
        {
            for (int i = 0; i < modules.Count; i++)
            {
                ModuleModel m = modules[i];
                c.Append("    { \"").Append(EscapeCString(m.Name)).Append("\", \"").Append(EscapeCString(m.DefinitionRef)).Append("\", ").Append(m.Name).Append("_CfgEntries, ").Append(MakeMacroIdentifier(m.Name + "_CFG") + "_ENTRY_COUNT").Append(", ").Append(m.Name).Append("_CfgContainers, ").Append(MakeMacroIdentifier(m.Name + "_CFG") + "_CONTAINER_COUNT").Append(" }");
                if (i + 1 < modules.Count) c.Append(",");
                c.AppendLine();
            }
        }
        c.AppendLine("};");
        c.AppendLine("const uint32_t Autosar_CfgModuleCount = " + modules.Count.ToString(CultureInfo.InvariantCulture) + "U;");
        File.WriteAllText(Path.Combine(srcDir, "Autosar_CfgRegistry.c"), c.ToString(), new UTF8Encoding(false));
    }

    private static void WriteCMake(string outputDir, List<ModuleModel> modules, bool includeRegistry)
    {
        var sb = new StringBuilder();
        sb.AppendLine("cmake_minimum_required(VERSION 3.16)");
        sb.AppendLine("project(autosar_generated_cfg C)");
        sb.AppendLine("add_library(autosar_generated_cfg STATIC");
        foreach (ModuleModel module in modules)
            sb.AppendLine("    src/" + module.Name + "_Cfg.c");
        if (includeRegistry) sb.AppendLine("    src/Autosar_CfgRegistry.c");
        sb.AppendLine(")");
        sb.AppendLine("target_include_directories(autosar_generated_cfg PUBLIC \"${CMAKE_CURRENT_LIST_DIR}/include\")");
        sb.AppendLine("set_target_properties(autosar_generated_cfg PROPERTIES C_STANDARD 99 C_STANDARD_REQUIRED YES C_EXTENSIONS NO)");
        sb.AppendLine("if(MSVC)");
        sb.AppendLine("    target_compile_options(autosar_generated_cfg PRIVATE /W4)");
        sb.AppendLine("else()");
        sb.AppendLine("    target_compile_options(autosar_generated_cfg PRIVATE -Wall -Wextra -Wpedantic)");
        sb.AppendLine("endif()");
        File.WriteAllText(Path.Combine(outputDir, "CMakeLists.txt"), sb.ToString(), new UTF8Encoding(false));
    }

    private static void WriteReport(string reportDir, string outputDir, List<ModuleModel> modules, List<string> warnings, GeneratorOptions options)
    {
        var sb = new StringBuilder();
        sb.AppendLine("AUTOSAR Configurator - C Code Generation Report");
        sb.AppendLine("Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        sb.AppendLine("Output: " + outputDir);
        sb.AppendLine("GenerateConfiguredOnly: " + options.GenerateConfiguredOnly);
        sb.AppendLine("Modules: " + modules.Count.ToString(CultureInfo.InvariantCulture));
        sb.AppendLine("Containers: " + modules.Sum(m => m.Containers.Count).ToString(CultureInfo.InvariantCulture));
        sb.AppendLine("Parameters/References: " + modules.Sum(m => m.Entries.Count).ToString(CultureInfo.InvariantCulture));
        sb.AppendLine();
        sb.AppendLine("MODULE SUMMARY");
        foreach (ModuleModel m in modules)
            sb.AppendLine(m.Name + ": containers=" + m.Containers.Count.ToString(CultureInfo.InvariantCulture) + ", entries=" + m.Entries.Count.ToString(CultureInfo.InvariantCulture) + ", source=" + m.SourceFile);
        sb.AppendLine();
        sb.AppendLine("WARNINGS");
        if (warnings.Count == 0) sb.AppendLine("None");
        else foreach (string w in warnings) sb.AppendLine("- " + w);
        sb.AppendLine();
        sb.AppendLine("IMPORTANT");
        sb.AppendLine("This generator preserves ECUC values in compilable C tables and macros. It intentionally does not invent proprietary vendor MCAL/BSW structure layouts. Integrate/map the generated values to your target stack's Can_ConfigType, Com_ConfigType, Dcm_ConfigType, Crypto_ConfigType, etc. when the vendor API is known.");
        File.WriteAllText(Path.Combine(reportDir, "GenerationReport.txt"), sb.ToString(), new UTF8Encoding(false));
    }

    private static void WriteManifest(string reportDir, List<ModuleModel> modules)
    {
        var lines = new List<string>();
        lines.Add("Module,DefinitionRef,Containers,Entries,SourceARXML");
        foreach (ModuleModel m in modules)
        {
            lines.Add(Csv(m.Name) + "," + Csv(m.DefinitionRef) + "," + m.Containers.Count.ToString(CultureInfo.InvariantCulture) + "," + m.Entries.Count.ToString(CultureInfo.InvariantCulture) + "," + Csv(m.SourceFile));
        }
        File.WriteAllLines(Path.Combine(reportDir, "GenerationManifest.csv"), lines.ToArray(), new UTF8Encoding(false));
    }

    private static void WriteGeneratedReadme(string outputDir, int moduleCount, GeneratorOptions options)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Generated AUTOSAR ECUC C Configuration");
        sb.AppendLine();
        sb.AppendLine("Generated by the AUTOSAR Configurator code-generation extension.");
        sb.AppendLine();
        sb.AppendLine("- `include/Autosar_CfgTypes.h`: common vendor-neutral descriptor types.");
        sb.AppendLine("- `include/<Module>_Cfg.h`: parameter macros and exported tables.");
        sb.AppendLine("- `src/<Module>_Cfg.c`: ECUC parameter/reference/container tables.");
        if (options.GenerateRegistry) sb.AppendLine("- `Autosar_CfgRegistry.*`: registry for all generated modules.");
        if (options.GenerateCMake) sb.AppendLine("- `CMakeLists.txt`: optional compile target for the generated snapshot library.");
        sb.AppendLine("- `report/GenerationReport.txt`: generation summary and warnings.");
        sb.AppendLine();
        sb.AppendLine("Generated modules: " + moduleCount.ToString(CultureInfo.InvariantCulture));
        sb.AppendLine();
        sb.AppendLine("## Production integration");
        sb.AppendLine();
        sb.AppendLine("The emitted files are compilable, vendor-neutral ECUC configuration data. AUTOSAR MCAL/BSW vendors use different generated structure types and symbol names, so a target adapter/template is required before these files can replace production vendor `_Cfg.c` / `_PBcfg.c` outputs.");
        File.WriteAllText(Path.Combine(outputDir, "README_GENERATED.md"), sb.ToString(), new UTF8Encoding(false));
    }

    private static void CleanKnownFiles(string includeDir, string srcDir, string reportDir)
    {
        foreach (string file in Directory.GetFiles(includeDir, "*_Cfg.h")) SafeDelete(file);
        SafeDelete(Path.Combine(includeDir, "Autosar_CfgTypes.h"));
        SafeDelete(Path.Combine(includeDir, "Autosar_CfgRegistry.h"));
        foreach (string file in Directory.GetFiles(srcDir, "*_Cfg.c")) SafeDelete(file);
        SafeDelete(Path.Combine(srcDir, "Autosar_CfgRegistry.c"));
        SafeDelete(Path.Combine(reportDir, "GenerationReport.txt"));
        SafeDelete(Path.Combine(reportDir, "GenerationManifest.csv"));
    }

    private static void SafeDelete(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }

    private static void ValidateGeneratedFiles(string root)
    {
        foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
        {
            string extension = Path.GetExtension(file);
            if (!new[] { ".c", ".h", ".md", ".txt", ".csv" }.Contains(extension, StringComparer.OrdinalIgnoreCase))
                continue;
            string content = File.ReadAllText(file);
            if (content.Contains("@@"))
                throw new InvalidDataException("Unresolved generator token in " + file);
            if ((extension.Equals(".c", StringComparison.OrdinalIgnoreCase) || extension.Equals(".h", StringComparison.OrdinalIgnoreCase)) && content.Length == 0)
                throw new InvalidDataException("Generated C file is empty: " + file);
        }
    }

    private static void CommitGeneratedDirectory(string stagingDir, string outputDir)
    {
        string backupDir = outputDir + ".backup-" + Guid.NewGuid().ToString("N");
        try
        {
            if (Directory.Exists(outputDir)) Directory.Move(outputDir, backupDir);
            Directory.Move(stagingDir, outputDir);
            if (Directory.Exists(backupDir)) Directory.Delete(backupDir, true);
        }
        catch
        {
            if (!Directory.Exists(outputDir) && Directory.Exists(backupDir))
                Directory.Move(backupDir, outputDir);
            throw;
        }
    }

    private static string ToMacroValue(ConfigEntry e)
    {
        if (e.Kind != "NUMERIC") return "\"" + EscapeCString(e.Value) + "\"";
        string v = (e.Value ?? "").Trim();
        if (v.Equals("true", StringComparison.OrdinalIgnoreCase)) return "1U";
        if (v.Equals("false", StringComparison.OrdinalIgnoreCase)) return "0U";

        if (v.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            ulong hex;
            if (ulong.TryParse(v.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out hex))
                return v + "ULL";
        }

        long s;
        if (long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out s))
            return s < 0 ? v + "LL" : v + "ULL";

        ulong u;
        if (ulong.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out u))
            return v + "ULL";

        double d;
        if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d) && !double.IsNaN(d) && !double.IsInfinity(d))
            return "((double)(" + v + "))";

        return "\"" + EscapeCString(v) + "\"";
    }

    private static XmlElement DirectChild(XmlElement parent, string localName)
    {
        foreach (XmlNode n in parent.ChildNodes)
        {
            XmlElement e = n as XmlElement;
            if (e != null && e.LocalName == localName) return e;
        }
        return null;
    }

    private static string ChildText(XmlElement parent, string localName)
    {
        XmlElement e = DirectChild(parent, localName);
        return e == null ? null : e.InnerText;
    }

    private static string LastSegment(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "";
        string p = path.Trim().TrimEnd('/');
        int i = p.LastIndexOf('/');
        return i >= 0 ? p.Substring(i + 1) : p;
    }

    private static string MakeCIdentifier(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "Unnamed";
        var sb = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_') sb.Append(ch);
            else sb.Append('_');
        }
        if (sb.Length == 0) sb.Append("Unnamed");
        if (sb[0] >= '0' && sb[0] <= '9') sb.Insert(0, '_');
        return sb.ToString();
    }

    private static string MakeMacroIdentifier(string text)
    {
        return MakeCIdentifier(text).ToUpperInvariant();
    }

    private static uint Fnv1a(string text)
    {
        uint hash = 2166136261U;
        byte[] data = Encoding.UTF8.GetBytes(text ?? "");
        for (int i = 0; i < data.Length; i++)
        {
            hash ^= data[i];
            hash *= 16777619U;
        }
        return hash;
    }

    private static string EscapeCString(string text)
    {
        if (text == null) return "";
        return text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
    }

    private static string EscapeCComment(string text)
    {
        return (text ?? "").Replace("*/", "* /").Replace("\r", " ").Replace("\n", " ");
    }

    private static string Csv(string text)
    {
        string s = text ?? "";
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }
}
