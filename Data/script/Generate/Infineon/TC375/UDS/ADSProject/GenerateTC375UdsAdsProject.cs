using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir = AppContext.BaseDirectory;
            string udsProject = Path.Combine(baseDir, "Generated", "TC375_UDS_MCMCAN");
            if (!Directory.Exists(udsProject))
            {
                MessageBox.Show(
                    "Generate the UDS project first:\r\n\r\n" +
                    "Script -> Generate -> Infineon -> TC375 -> UDS -> GenerateTC375UdsProject",
                    "ADS project generation", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Select your WORKING Infineon MCMCAN_1_KIT_TC375_LK AURIX Development Studio project folder";
                if (dlg.ShowDialog() != DialogResult.OK) return;

                string source = dlg.SelectedPath;
                Require(source, ".project");
                Require(source, ".cproject");
                Require(source, "Cpu0_Main.c");
                if (!Directory.Exists(Path.Combine(source, "Libraries")))
                    throw new Exception("The selected project has no Libraries folder. Import/install the complete Infineon MCMCAN example in ADS first.");

                string output = Path.Combine(baseDir, "Generated", "TC375_UDS_MCMCAN_ADS");
                if (Directory.Exists(output))
                {
                    DialogResult r = MessageBox.Show(
                        "Output already exists:\r\n" + output + "\r\n\r\nReplace it?",
                        "ADS project generation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (r != DialogResult.Yes) return;
                    Directory.Delete(output, true);
                }

                CopyDirectory(source, output);
                PatchProjectMetadata(output);
                InstallUdsPayload(udsProject, output);
                ReplaceCpu0(udsProject, output);
                DisableOriginalLoopbackMcmcan(output);
                WriteReadme(output);

                MessageBox.Show(
                    "AURIX Development Studio project created.\r\n\r\n" + output +
                    "\r\n\r\nImport it with:\r\nFile -> Import -> General -> Existing Projects into Workspace\r\n\r\nThen build: TriCore Debug (TASKING).",
                    "TC375 UDS ADS project", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.ToString(), "ADS project generation", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void Require(string root, string name)
    {
        if (!File.Exists(Path.Combine(root, name)))
            throw new Exception("Selected base project is missing " + name);
    }

    private static void PatchProjectMetadata(string root)
    {
        string projectPath = Path.Combine(root, ".project");
        string cprojectPath = Path.Combine(root, ".cproject");
        string p = File.ReadAllText(projectPath);
        string oldName = ExtractBetween(p, "<name>", "</name>");
        if (String.IsNullOrWhiteSpace(oldName)) throw new Exception("Cannot determine base ADS project name.");
        const string newName = "TC375_UDS_MCMCAN_ADS";
        p = p.Replace("<name>" + oldName + "</name>", "<name>" + newName + "</name>");
        File.WriteAllText(projectPath, p, new UTF8Encoding(false));

        string c = File.ReadAllText(cprojectPath);
        c = c.Replace("/" + oldName, "/" + newName);

        const string rootInclude = "<listOptionValue builtIn=\"false\" value=\"&quot;${workspace_loc:/${ProjName}/}&quot;\"/>";
        const string udsInclude = "<listOptionValue builtIn=\"false\" value=\"&quot;${workspace_loc:/${ProjName}/UDS/include}&quot;\"/>";
        if (!c.Contains("${workspace_loc:/${ProjName}/UDS/include}"))
            c = c.Replace(rootInclude, rootInclude + Environment.NewLine + "\t\t\t\t\t\t\t\t\t" + udsInclude);

        const string cpu = "<listOptionValue builtIn=\"false\" value=\"__CPU__=tc37x\"/>";
        const string target = "<listOptionValue builtIn=\"false\" value=\"UDS_TARGET_AURIX=1\"/>";
        if (!c.Contains("UDS_TARGET_AURIX=1"))
            c = c.Replace(cpu, cpu + Environment.NewLine + "\t\t\t\t\t\t\t\t\t" + target);

        File.WriteAllText(cprojectPath, c, new UTF8Encoding(false));
    }

    private static void InstallUdsPayload(string generated, string output)
    {
        string uds = Path.Combine(output, "UDS");
        Directory.CreateDirectory(uds);
        foreach (string folder in new[] { "include", "src", "config", "arxml", "vectors" })
        {
            string src = Path.Combine(generated, folder);
            if (Directory.Exists(src)) CopyDirectory(src, Path.Combine(uds, folder));
        }

        foreach (string targetOnlyRemoval in new[] { "Mcmcan_UdsCan_Host.c", "Cpu0_Main_Integration.c" })
        {
            string f = Path.Combine(uds, "src", targetOnlyRemoval);
            if (File.Exists(f)) File.Delete(f);
        }
    }

    private static void ReplaceCpu0(string generated, string output)
    {
        string cpu0 = Path.Combine(output, "Cpu0_Main.c");
        File.Copy(cpu0, Path.Combine(output, "Cpu0_Main_Infineon_Original.c.txt"), true);
        string replacement = Path.Combine(generated, "ads", "Cpu0_Main_ADS.c");
        if (!File.Exists(replacement)) throw new Exception("Generated ADS Cpu0 template is missing: " + replacement);
        File.Copy(replacement, cpu0, true);
    }

    private static void DisableOriginalLoopbackMcmcan(string output)
    {
        string src = Path.Combine(output, "MCMCAN.c");
        if (File.Exists(src))
        {
            string dst = Path.Combine(output, "MCMCAN_Original_Loopback.c.disabled");
            if (File.Exists(dst)) File.Delete(dst);
            File.Move(src, dst);
        }
    }

    private static void WriteReadme(string output)
    {
        var s = new StringBuilder();
        s.AppendLine("# TC375 UDS MCMCAN - AURIX Development Studio");
        s.AppendLine();
        s.AppendLine("Generated by AUTOSAR Configurator V1.8.1 from a working Infineon MCMCAN_1_KIT_TC375_LK ADS project.");
        s.AppendLine();
        s.AppendLine("- Keeps the base project's iLLD, startup, linker, .ads and TASKING settings.");
        s.AppendLine("- Adds UDS/include to managed C include paths.");
        s.AppendLine("- Adds UDS_TARGET_AURIX=1.");
        s.AppendLine("- Replaces Cpu0_Main.c with a 1 ms UDS scheduler.");
        s.AppendLine("- Disables the original loopback-only MCMCAN.c.");
        s.AppendLine();
        s.AppendLine("Import: File -> Import -> General -> Existing Projects into Workspace.");
        s.AppendLine("Build configuration: TriCore Debug (TASKING).");
        s.AppendLine();
        s.AppendLine("Verify the physical CAN transceiver and the CAN0 pin-map symbols before flashing.");
        File.WriteAllText(Path.Combine(output, "README_UDS_ADS.md"), s.ToString(), new UTF8Encoding(false));
    }

    private static string ExtractBetween(string s, string a, string b)
    {
        int i = s.IndexOf(a, StringComparison.Ordinal);
        if (i < 0) return "";
        i += a.Length;
        int j = s.IndexOf(b, i, StringComparison.Ordinal);
        return j < 0 ? "" : s.Substring(i, j - i);
    }

    private static void CopyDirectory(string src, string dst)
    {
        Directory.CreateDirectory(dst);
        foreach (string d in Directory.GetDirectories(src, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(d.Replace(src, dst));
        foreach (string f in Directory.GetFiles(src, "*", SearchOption.AllDirectories))
        {
            string o = f.Replace(src, dst);
            Directory.CreateDirectory(Path.GetDirectoryName(o));
            File.Copy(f, o, true);
        }
    }
}
