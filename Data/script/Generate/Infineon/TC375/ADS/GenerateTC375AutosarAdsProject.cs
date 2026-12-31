using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml.Linq;
using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;

class Script
{
    private const string Marker = ".autosar-tc375-ads-generated";
    private const string ProjectName = "TC375_AUTOSAR_ADS";

    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir = Path.GetFullPath(AppContext.BaseDirectory);
            string generatedRoot = Path.Combine(baseDir, "Generated");
            string output = Path.Combine(generatedRoot, ProjectName);
            string mcal = Path.Combine(generatedRoot, "TC375");
            string uds = Path.Combine(generatedRoot, "TC375_UDS_MCMCAN");
            string iohwab = Path.Combine(generatedRoot, "IoHwAb_TC375");

            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Select a known-good AURIX Development Studio TC375 project (must contain .project, .cproject, Libraries and a linker/startup configuration).";
                if (dlg.ShowDialog() != DialogResult.OK) return;

                string source = dlg.SelectedPath;
                ValidateAdsBaseProject(source);

                if (!Directory.Exists(generatedRoot))
                    Directory.CreateDirectory(generatedRoot);

                ValidateGeneratedInputs(mcal);

                if (Directory.Exists(output))
                {
                    if (!File.Exists(Path.Combine(output, Marker)))
                        throw new InvalidDataException("Existing output is not owned by the TC375 AUTOSAR ADS generator: " + output);

                    if (MessageBox.Show(
                        "The generated ADS project already exists.\r\n\r\nReplace it?",
                        "TC375 AUTOSAR ADS Generator",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question) != DialogResult.Yes)
                        return;

                    Directory.Delete(output, true);
                }

                string staging = Path.Combine(generatedRoot, ".tc375-ads-staging-" + Guid.NewGuid().ToString("N"));
                try
                {
                    CopyDirectory(source, staging);
                    PatchProject(staging);
                    InstallGeneratedModules(staging, mcal, uds, iohwab);
                    PatchCpu0Main(staging);
                    WriteIntegrationManifest(staging, source, baseDir);
                    WriteReadme(staging);
                    File.WriteAllText(Path.Combine(staging, Marker),
                        "Owned by AUTOSAR Configurator TC375 AUTOSAR ADS generator.\r\n",
                        new UTF8Encoding(false));

                    CommitDirectory(staging, output);
                }
                finally
                {
                    if (Directory.Exists(staging))
                        Directory.Delete(staging, true);
                }

                MessageBox.Show(
                    "Production integration project generated.\r\n\r\n" +
                    output + "\r\n\r\n" +
                    "Import into AURIX Development Studio using:\r\n" +
                    "File -> Import -> General -> Existing Projects into Workspace\r\n\r\n" +
                    "Build configuration: TriCore Debug (GCC) or TriCore Debug (TASKING), depending on the compiler installed in AURIX Development Studio.\r\n\r\n" +
                    "The generator deliberately preserves the base project's startup, linker, device support and iLLD/MCAL configuration.",
                    "TC375 AUTOSAR ADS Generator",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.ToString(), "TC375 AUTOSAR ADS Generator Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void ValidateAdsBaseProject(string root)
    {
        RequireFile(root, ".project");
        RequireFile(root, ".cproject");

        if (!Directory.Exists(Path.Combine(root, "Libraries")))
            throw new InvalidDataException("The ADS base project must contain a Libraries directory.");

        string project = File.ReadAllText(Path.Combine(root, ".project"));
        string cproject = File.ReadAllText(Path.Combine(root, ".cproject"));

        if (!project.Contains("<name>"))
            throw new InvalidDataException("Invalid Eclipse .project: project name was not found.");

        if (!cproject.Contains("TriCore"))
            throw new InvalidDataException("The selected project does not appear to be an AURIX/TriCore CDT project.");

        if (!cproject.Contains("TASKING") && !cproject.Contains("GCC"))
            throw new InvalidDataException("The selected project does not contain a supported TASKING or GCC TriCore toolchain configuration.");

        bool hasTc3xx = cproject.IndexOf("tc37", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        cproject.IndexOf("TC375", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        cproject.IndexOf("TC3", StringComparison.OrdinalIgnoreCase) >= 0;
        if (!hasTc3xx)
            throw new InvalidDataException("The selected ADS project does not expose a TC3xx/TC37x target marker. Select a TC375-compatible base project.");

        string[] linkerCandidates = Directory.GetFiles(root, "*.lsl", SearchOption.AllDirectories);
        if (linkerCandidates.Length == 0)
            throw new InvalidDataException("No .lsl linker script was found. Do not generate a target project without a verified device/linker configuration.");
    }

    private static void ValidateGeneratedInputs(string mcal)
    {
        if (!Directory.Exists(mcal))
            throw new InvalidDataException("Generate the TC375 MCAL adapter first: " + mcal);

        foreach (string f in new[]
        {
            Path.Combine(mcal, "include", "Can.h"),
            Path.Combine(mcal, "include", "Can_Cfg.h"),
            Path.Combine(mcal, "include", "Tc375_Mcal.h"),
            Path.Combine(mcal, "include", "Tc375_PeriodicTx.h"),
            Path.Combine(mcal, "src", "Can.c"),
            Path.Combine(mcal, "src", "Tc375_Mcal.c"),
            Path.Combine(mcal, "src", "Tc375_PeriodicTx.c")
        })
        {
            if (!File.Exists(f))
                throw new InvalidDataException("Required TC375 Lite Kit MCAL file is missing: " + f);
        }
    }

    private static void PatchProject(string root)
    {
        string projectPath = Path.Combine(root, ".project");
        string cprojectPath = Path.Combine(root, ".cproject");

        XDocument project = XDocument.Load(projectPath, LoadOptions.PreserveWhitespace);
        XElement name = project.Descendants().FirstOrDefault(x => x.Name.LocalName == "name");
        if (name == null || String.IsNullOrWhiteSpace(name.Value))
            throw new InvalidDataException("Cannot determine Eclipse project name.");

        string oldName = name.Value.Trim();
        name.Value = ProjectName;

        foreach (XElement e in project.Descendants())
        {
            if (e.Name.LocalName == "project" && e.Attribute("name") != null)
                e.SetAttributeValue("name", ProjectName);
        }

        project.Save(projectPath);

        string cproject = File.ReadAllText(cprojectPath);
        cproject = cproject.Replace("/" + oldName, "/" + ProjectName);
        cproject = System.Text.RegularExpressions.Regex.Replace(
            cproject,
            @"\$\{workspace_loc:/(?!\$\{ProjName\})[^}/]+\}",
            "${workspace_loc:/" + ProjectName + "}",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        string includeRoot = @"&quot;${workspace_loc:/${ProjName}/Generated/Autosar/include}&quot;";
        string includeMcal = @"&quot;${workspace_loc:/${ProjName}/Generated/Autosar/MCAL/include}&quot;";
        string includeUds = @"&quot;${workspace_loc:/${ProjName}/Generated/Autosar/UDS/include}&quot;";
        string includeIo = @"&quot;${workspace_loc:/${ProjName}/Generated/Autosar/IoHwAb/include}&quot;";

        cproject = AddListOptionValueToOption(cproject, "includePath", includeRoot);
        cproject = AddListOptionValueToOption(cproject, "includePath", includeMcal);
        cproject = AddListOptionValueToOption(cproject, "includePath", includeUds);
        cproject = AddListOptionValueToOption(cproject, "includePath", includeIo);

        cproject = AddListOptionValueToOption(cproject, "definedSymbols", "AUTOSAR_TC375_ADS=1");
        cproject = AddListOptionValueToOption(cproject, "definedSymbols", "TC375=1");

        File.WriteAllText(cprojectPath, cproject, new UTF8Encoding(false));
        PatchAdsDebugMetadata(root, oldName, cproject);
    }

    private static void PatchAdsDebugMetadata(string root, string oldProjectName, string cprojectText)
    {
        foreach (string launch in Directory.GetFiles(root, "*.launch", SearchOption.TopDirectoryOnly))
        {
            string text = File.ReadAllText(launch);
            text = System.Text.RegularExpressions.Regex.Replace(
                text,
                "(<stringAttribute\\s+key=\"org\\.eclipse\\.cdt\\.launch\\.PROGRAM_NAME\"\\s+value=\"[^\"]*\\\\)[^\"\\\\]+\\.elf(\"\\s*/>)",
                "$1" + ProjectName + ".elf$2",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            text = System.Text.RegularExpressions.Regex.Replace(
                text,
                "(<stringAttribute\\s+key=\"org\\.eclipse\\.cdt\\.launch\\.PROJECT_ATTR\"\\s+value=\")[^\"]+(\"\\s*/>)",
                "$1" + ProjectName + "$2",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            text = System.Text.RegularExpressions.Regex.Replace(
                text,
                "(<listEntry\\s+value=\"/)[^\"]+(\"\\s*/>)",
                "$1" + ProjectName + "$2",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            File.WriteAllText(launch, text, new UTF8Encoding(false));
        }

        string ads = Path.Combine(root, ".ads");
        if (Directory.Exists(ads))
        {
            foreach (string workspace in Directory.GetFiles(ads, "*.xjrf", SearchOption.AllDirectories))
            {
                string text = File.ReadAllText(workspace);
                text = System.Text.RegularExpressions.Regex.Replace(
                    text,
                    "(<Path>[^<]*\\\\)[^<\\\\]+\\.elf(</Path>)",
                    "$1" + ProjectName + ".elf$2",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                File.WriteAllText(workspace, text, new UTF8Encoding(false));
            }
        }
    }

    private static string AddListOptionValueToOption(string xml, string optionHint, string value)
    {
        int searchFrom = 0;
        string marker = "valueType=\"" + optionHint + "\"";
        bool inserted = false;

        while (true)
        {
            int markerIndex = xml.IndexOf(marker, searchFrom, StringComparison.OrdinalIgnoreCase);
            if (markerIndex < 0) break;

            int optionStart = xml.LastIndexOf("<option", markerIndex, StringComparison.OrdinalIgnoreCase);
            int optionEnd = xml.IndexOf("</option>", markerIndex, StringComparison.OrdinalIgnoreCase);
            if (optionStart < 0 || optionEnd < 0) break;

            string option = xml.Substring(optionStart, optionEnd - optionStart);
            if (option.IndexOf(value, StringComparison.OrdinalIgnoreCase) < 0)
            {
                string item = Environment.NewLine +
                    "                                    <listOptionValue builtIn=\"false\" value=\"" + value + "\"/>" +
                    Environment.NewLine;
                xml = xml.Insert(optionEnd, item);
                optionEnd += item.Length;
                inserted = true;
            }
            searchFrom = optionEnd + 9;
        }

        if (!inserted && xml.IndexOf(value, StringComparison.OrdinalIgnoreCase) < 0)
            throw new InvalidDataException("Could not locate CDT option valueType=\"" + optionHint + "\" in .cproject.");

        return xml;
    }

    private static void InstallGeneratedModules(string projectRoot, string mcal, string uds, string iohwab)
    {
        string targetRoot = Path.Combine(projectRoot, "Generated", "Autosar");
        Directory.CreateDirectory(targetRoot);

        CopyDirectory(Path.Combine(mcal, "include"), Path.Combine(targetRoot, "MCAL", "include"));
        CopyDirectory(Path.Combine(mcal, "src"), Path.Combine(targetRoot, "MCAL", "src"));
        if (Directory.Exists(Path.Combine(mcal, "arxml")))
            CopyDirectory(Path.Combine(mcal, "arxml"), Path.Combine(targetRoot, "MCAL", "arxml"));

        if (Directory.Exists(uds))
        {
            CopyDirectory(Path.Combine(uds, "include"), Path.Combine(targetRoot, "UDS", "include"));
            CopyDirectory(Path.Combine(uds, "src"), Path.Combine(targetRoot, "UDS", "src"));
            if (Directory.Exists(Path.Combine(uds, "config"))) CopyDirectory(Path.Combine(uds, "config"), Path.Combine(targetRoot, "UDS", "config"));
            if (Directory.Exists(Path.Combine(uds, "arxml"))) CopyDirectory(Path.Combine(uds, "arxml"), Path.Combine(targetRoot, "UDS", "arxml"));
        }

        if (Directory.Exists(iohwab))
        {
            CopyDirectory(Path.Combine(iohwab, "include"), Path.Combine(targetRoot, "IoHwAb", "include"));
            CopyDirectory(Path.Combine(iohwab, "src"), Path.Combine(targetRoot, "IoHwAb", "src"));
            if (Directory.Exists(Path.Combine(iohwab, "arxml"))) CopyDirectory(Path.Combine(iohwab, "arxml"), Path.Combine(targetRoot, "IoHwAb", "arxml"));
        }

        File.WriteAllText(
            Path.Combine(targetRoot, "README_AUTOSAR_GENERATED.md"),
            "# TC375 AUTOSAR generated payload\r\n\r\n" +
            "MCAL contains the iLLD-backed TC375 Lite Kit Mcu/Port/Dio/Can subset and the periodic CAN Tx service.\r\n" +
            "The base ADS project remains the source of truth for startup, linker, device headers and the installed iLLD release.\r\n",
            new UTF8Encoding(false));
    }

    private static void PatchCpu0Main(string root)
    {
        string cpu0 = Directory.GetFiles(root, "Cpu0_Main.c", SearchOption.AllDirectories).FirstOrDefault();
        if (String.IsNullOrWhiteSpace(cpu0))
            throw new InvalidDataException("Cpu0_Main.c was not found in the selected TC375 ADS base project.");

        string text = File.ReadAllText(cpu0);
        if (text.IndexOf("Tc375_PeriodicTx_MainFunction", StringComparison.Ordinal) >= 0) return;

        int includePos = text.LastIndexOf("#include", StringComparison.Ordinal);
        if (includePos >= 0)
        {
            int lineEnd = text.IndexOf('\n', includePos);
            if (lineEnd >= 0)
                text = text.Insert(lineEnd + 1, "#include \"Tc375_Mcal.h\"\r\n#include \"Tc375_PeriodicTx.h\"\r\n");
        }

        text = text.Replace("    initMcmcan();", "    /* Original MCMCAN init disabled: generated Can_Init owns CAN0 Node 0. */");
        text = text.Replace("    transmitCanMessage();", "    /* Original one-shot CAN transmit disabled. */");
        text = text.Replace("        Mcmcan_MainFunction();", "        /* Original MCMCAN main function disabled for generated MCAL ownership. */");

        int loop = text.IndexOf("while(1)", StringComparison.Ordinal);
        if (loop < 0) loop = text.IndexOf("while (1)", StringComparison.Ordinal);
        if (loop < 0) throw new InvalidDataException("Could not locate the CPU0 foreground loop for periodic CAN integration.");

        string init = "    Tc375_Mcal_Init();\r\n    Tc375_PeriodicTx_Init();\r\n\r\n    ";
        text = text.Insert(loop, init);

        int openBrace = text.IndexOf('{', loop + init.Length);
        if (openBrace < 0) throw new InvalidDataException("Could not locate the CPU0 foreground loop body.");
        text = text.Insert(openBrace + 1, "\r\n        Tc375_PeriodicTx_MainFunction();");

        File.WriteAllText(cpu0, text, new UTF8Encoding(false));
    }

    private static void WriteIntegrationManifest(string root, string source, string baseDir)
    {
        string manifest =
            "{\r\n" +
            "  \"generator\": \"AUTOSAR Configurator\",\r\n" +
            "  \"target\": \"Infineon AURIX TC375\",\r\n" +
            "  \"ide\": \"AURIX Development Studio\",\r\n" +
            "  \"toolchain\": \"TASKING\",\r\n" +
            "  \"project\": \"" + Escape(ProjectName) + "\",\r\n" +
            "  \"base_project\": \"" + Escape(source) + "\",\r\n" +
            "  \"generator_root\": \"" + Escape(baseDir) + "\",\r\n" +
            "  \"generated_modules\": [\"MCAL\", \"PeriodicCAN\", \"UDS(optional)\", \"IoHwAb(optional)\"],\r\n" +
            "  \"generated_directory_owned\": true,\r\n" +
            "  \"hardware_validation_required\": true,\r\n" +
            "  \"production_build_requires_verified_mcal\": false,\r\n" +
            "  \"illd_backed_mcal_subset\": true\r\n" +
            "}\r\n";

        Directory.CreateDirectory(Path.Combine(root, "Configuration"));
        File.WriteAllText(
            Path.Combine(root, "Configuration", "autosar_tc375_generation_manifest.json"),
            manifest,
            new UTF8Encoding(false));
    }

    private static void WriteReadme(string root)
    {
        File.WriteAllText(
            Path.Combine(root, "README_AUTOSAR_TC375.md"),
            "# AUTOSAR Configurator -> AURIX Development Studio / TC375\r\n\r\n" +
            "This project is generated by cloning a known-good Infineon AURIX Development Studio TC375 project and installing the generated AUTOSAR payload.\r\n\r\n" +
            "## Design rule\r\n" +
            "The generator never invents startup code, linker scripts, SFR definitions, device headers, iLLD versions or MCAL configuration. Those remain owned by the verified ADS base project.\r\n\r\n" +
            "## Generated payload\r\n" +
            "- Generated/Autosar/MCAL (iLLD-backed Mcu/Port/Dio/Can subset)\r\n" +
            "- Generated/Autosar/MCAL periodic Tx service (default ID 0x123, 500 ms)\r\n" +
            "- Generated/Autosar/UDS (when generated)\r\n" +
            "- Generated/Autosar/IoHwAb (when generated)\r\n" +
            "- Configuration/autosar_tc375_generation_manifest.json\r\n\r\n" +
            "## ADS import\r\n" +
            "Import the folder as an existing Eclipse project. The generator patches generated MCAL include paths into every CDT includePath option, covering both TASKING and GCC configurations inherited from the base project.\r\n\r\n" +
            "## Production acceptance\r\n" +
            "Before flashing a vehicle ECU, verify the exact TC375 derivative/package, clock tree, MCMCAN node/pins, transceiver, interrupt routing, linker memory map, watchdog, NvM/flash ownership, DET/DEM routing, MCAL version and safety/security requirements.\r\n\r\n" +
            "## Regeneration\r\n" +
            "Generated C/H/ARXML files under Generated/Autosar are disposable. Change configuration, regenerate, review the manifest/report, build and run target/HIL tests.\r\n",
            new UTF8Encoding(false));
    }

    private static void CommitDirectory(string staging, string output)
    {
        if (Directory.Exists(output))
            Directory.Delete(output, true);

        Directory.Move(staging, output);
    }

    private static void RequireFile(string root, string name)
    {
        if (!File.Exists(Path.Combine(root, name)))
            throw new FileNotFoundException("Required ADS project file is missing: " + name, Path.Combine(root, name));
    }

    private static string Escape(string value)
    {
        return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    private static void CopyDirectory(string source, string destination)
    {
        if (!Directory.Exists(source))
            throw new DirectoryNotFoundException(source);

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
}
