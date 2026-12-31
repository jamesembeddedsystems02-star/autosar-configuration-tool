using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir = AppContext.BaseDirectory;
            string root = Path.Combine(baseDir, "Projects", "classic-platform-master");
            string dataDir = Path.Combine(baseDir, "Data", "projects", "classic-platform");
            if (!Directory.Exists(root)) throw new DirectoryNotFoundException("Classic Platform project not found: " + root);
            Directory.CreateDirectory(dataDir);

            var boards = Directory.GetDirectories(Path.Combine(root, "boards"))
                .Where(d => File.Exists(Path.Combine(d, "build_config.mk")))
                .OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToList();
            var modFiles = Directory.GetFiles(root, "*.mod.mk", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
            var sourceFiles = Directory.GetFiles(root, "*.c", SearchOption.AllDirectories);
            var headerFiles = Directory.GetFiles(root, "*.h", SearchOption.AllDirectories);
            var cfgFiles = sourceFiles.Concat(headerFiles).Where(IsConfigFile).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
            var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var moduleLocations = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            foreach (string mf in modFiles)
            {
                string text = File.ReadAllText(mf);
                foreach (Match m in Regex.Matches(text, @"USE_([A-Z0-9_]+)"))
                {
                    string token = m.Groups[1].Value;
                    tokens.Add(token);
                    HashSet<string> paths;
                    if (!moduleLocations.TryGetValue(token, out paths)) { paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase); moduleLocations[token] = paths; }
                    paths.Add(Rel(root, Path.GetDirectoryName(mf)));
                }
            }

            string report = Path.Combine(dataDir, "ProjectInventory.txt");
            var sb = new StringBuilder();
            sb.AppendLine("AUTOSAR Configurator - Integrated Classic Platform Inventory");
            sb.AppendLine("Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Project root: " + root);
            sb.AppendLine();
            sb.AppendLine("Source identity: Arctic Core-derived Classic Platform (see Projects\\classic-platform-master\\README.md and LICENSE.md)");
            sb.AppendLine("Board profiles: " + boards.Count);
            sb.AppendLine("Module make fragments: " + modFiles.Count);
            sb.AppendLine("Discovered USE_* module tokens: " + tokens.Count);
            sb.AppendLine("C sources: " + sourceFiles.Length);
            sb.AppendLine("Headers: " + headerFiles.Length);
            sb.AppendLine("Configuration-like C/H files: " + cfgFiles.Count);
            sb.AppendLine("ARXML files in source project: " + Directory.GetFiles(root, "*.arxml", SearchOption.AllDirectories).Length);
            sb.AppendLine();
            sb.AppendLine("Boards");
            sb.AppendLine("------");
            foreach (string b in boards)
            {
                string cfg = Path.Combine(b, "build_config.mk");
                sb.AppendLine(Path.GetFileName(b) + " | ARCH=" + ParseScalar(cfg, "ARCH") + " | ARCH_FAM=" + ParseScalar(cfg, "ARCH_FAM") + " | COMPILER=" + ParseScalar(cfg, "COMPILER"));
            }
            sb.AppendLine();
            sb.AppendLine("Module tokens and source locations");
            sb.AppendLine("----------------------------------");
            foreach (string t in tokens.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            {
                HashSet<string> loc;
                moduleLocations.TryGetValue(t, out loc);
                sb.AppendLine(t + " | " + (loc == null ? "" : string.Join(";", loc.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray())));
            }
            sb.AppendLine();
            sb.AppendLine("Configuration files");
            sb.AppendLine("-------------------");
            foreach (string f in cfgFiles) sb.AppendLine(Rel(root, f));
            File.WriteAllText(report, sb.ToString(), new UTF8Encoding(false));

            Console.WriteLine(sb.ToString());
            MessageBox.Show(
                "Classic Platform analysis completed.\r\n\r\nBoards: " + boards.Count +
                "\r\nModule tokens: " + tokens.Count +
                "\r\nC sources: " + sourceFiles.Length +
                "\r\nConfiguration files: " + cfgFiles.Count +
                "\r\n\r\nReport: Data\\projects\\classic-platform\\ProjectInventory.txt",
                "Classic Platform Analysis", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Classic Platform analysis failed: " + ex);
            MessageBox.Show(ex.Message, "Classic Platform Analysis Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static bool IsConfigFile(string path)
    {
        string n = Path.GetFileName(path);
        return Regex.IsMatch(n, @"(?:_Cfg|_cfg|_LCfg|_Lcfg|_PBcfg|_PBCfg|ConfigTypes|Generated)", RegexOptions.IgnoreCase);
    }

    private static string ParseScalar(string path, string name)
    {
        if (!File.Exists(path)) return "";
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw;
            int hash = line.IndexOf('#'); if (hash >= 0) line = line.Substring(0, hash);
            var m = Regex.Match(line.Trim(), "^" + Regex.Escape(name) + @"\s*(?:\?|\+)?=\s*(.*)$", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.Trim();
        }
        return "";
    }

    private static string Rel(string root, string path)
    {
        string r = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string p = Path.GetFullPath(path);
        return p.StartsWith(r, StringComparison.OrdinalIgnoreCase) ? p.Substring(r.Length) : p;
    }
}
