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
    private class BoardInfo
    {
        public string Name = "";
        public string Arch = "";
        public string ArchFam = "";
        public string Compiler = "";
        public string SelectCore = "";
        public List<string> Available = new List<string>();
        public List<string> Required = new List<string>();
        public override string ToString() { return Name; }
    }

    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir = AppContext.BaseDirectory;
            string projectRoot = Path.Combine(baseDir, "Projects", "classic-platform-master");
            string dataDir = Path.Combine(baseDir, "Data", "projects", "classic-platform");
            string profilePath = Path.Combine(dataDir, "ActiveProject.ini");
            string globalBsw = Path.Combine(projectRoot, "boards", "build_config_bsw.mk");

            if (!Directory.Exists(projectRoot))
                throw new DirectoryNotFoundException("Integrated Classic Platform source tree not found: " + projectRoot);

            Directory.CreateDirectory(dataDir);
            var moduleMap = LoadModuleMap(Path.Combine(dataDir, "module_map.csv"));
            var globalAvailable = File.Exists(globalBsw) ? ParseModuleVar(globalBsw, "MOD_AVAIL") : new List<string>();
            var boards = DiscoverBoards(Path.Combine(projectRoot, "boards"), globalAvailable);
            if (boards.Count == 0)
                throw new InvalidDataException("No board build_config.mk profiles were found in the Classic Platform project.");

            var profile = LoadIni(profilePath);

            using (var form = new Form())
            {
                form.Text = "Classic Platform Project Configuration";
                form.Width = 860;
                form.Height = 700;
                form.StartPosition = FormStartPosition.CenterScreen;
                form.MinimizeBox = false;
                form.MaximizeBox = false;

                var boardLabel = new Label { Left = 18, Top = 18, Width = 120, Text = "Board profile:" };
                var boardCombo = new ComboBox { Left = 140, Top = 14, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
                foreach (var b in boards) boardCombo.Items.Add(b);

                var info = new Label { Left = 460, Top = 14, Width = 370, Height = 52, AutoSize = false };
                var moduleLabel = new Label { Left = 18, Top = 78, Width = 500, Text = "Modules to enable/regenerate (Classic token → AUTOSAR module):" };
                var modules = new CheckedListBox { Left = 18, Top = 102, Width = 812, Height = 470, CheckOnClick = true, HorizontalScrollbar = true };

                var selectAvail = new Button { Left = 18, Top = 590, Width = 150, Text = "Select available" };
                var clear = new Button { Left = 178, Top = 590, Width = 110, Text = "Clear" };
                var defaults = new Button { Left = 298, Top = 590, Width = 150, Text = "Board defaults" };
                var save = new Button { Left = 600, Top = 590, Width = 110, Text = "Save" };
                var cancel = new Button { Left = 720, Top = 590, Width = 110, Text = "Cancel" };

                form.Controls.Add(boardLabel); form.Controls.Add(boardCombo); form.Controls.Add(info);
                form.Controls.Add(moduleLabel); form.Controls.Add(modules);
                form.Controls.Add(selectAvail); form.Controls.Add(clear); form.Controls.Add(defaults); form.Controls.Add(save); form.Controls.Add(cancel);

                Action refresh = () =>
                {
                    var board = boardCombo.SelectedItem as BoardInfo;
                    if (board == null) return;
                    info.Text = "ARCH=" + board.Arch + "   ARCH_FAM=" + board.ArchFam + "\r\nCOMPILER=" + board.Compiler + "   SELECT_CORE=" + board.SelectCore;
                    modules.Items.Clear();
                    var all = board.Available.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
                    foreach (string token in all)
                    {
                        string autosar;
                        moduleMap.TryGetValue(token, out autosar);
                        string label = token + (string.IsNullOrWhiteSpace(autosar) ? "  → project-specific" : "  → " + autosar);
                        modules.Items.Add(label, false);
                    }
                    var selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    string savedModules;
                    if (profile.TryGetValue("Modules", out savedModules))
                        foreach (string m in savedModules.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)) selected.Add(m.Trim());
                    if (selected.Count == 0)
                        foreach (string m in board.Required) selected.Add(m);
                    for (int i = 0; i < modules.Items.Count; i++)
                    {
                        string token = TokenFromLabel(modules.Items[i].ToString());
                        if (selected.Contains(token)) modules.SetItemChecked(i, true);
                    }
                };

                boardCombo.SelectedIndexChanged += (s, e) => refresh();
                selectAvail.Click += (s, e) => { for (int i = 0; i < modules.Items.Count; i++) modules.SetItemChecked(i, true); };
                clear.Click += (s, e) => { for (int i = 0; i < modules.Items.Count; i++) modules.SetItemChecked(i, false); };
                defaults.Click += (s, e) =>
                {
                    var board = boardCombo.SelectedItem as BoardInfo;
                    if (board == null) return;
                    var req = new HashSet<string>(board.Required, StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < modules.Items.Count; i++) modules.SetItemChecked(i, req.Contains(TokenFromLabel(modules.Items[i].ToString())));
                };
                cancel.Click += (s, e) => { form.DialogResult = DialogResult.Cancel; form.Close(); };
                save.Click += (s, e) =>
                {
                    var board = boardCombo.SelectedItem as BoardInfo;
                    if (board == null) return;
                    var chosen = new List<string>();
                    foreach (object item in modules.CheckedItems) chosen.Add(TokenFromLabel(item.ToString()));
                    chosen = chosen.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();

                    var sb = new StringBuilder();
                    sb.AppendLine("# Classic Platform integration profile - generated by AUTOSAR Configurator");
                    sb.AppendLine("ProjectRoot=Projects\\classic-platform-master");
                    sb.AppendLine("Board=" + board.Name);
                    sb.AppendLine("Architecture=" + board.Arch);
                    sb.AppendLine("ArchitectureFamily=" + board.ArchFam);
                    sb.AppendLine("Compiler=" + board.Compiler);
                    sb.AppendLine("SelectCore=" + board.SelectCore);
                    sb.AppendLine("Modules=" + string.Join(",", chosen.ToArray()));
                    sb.AppendLine("OutputDirectory=Generated\\ClassicPlatform\\" + board.Name);
                    File.WriteAllText(profilePath, sb.ToString(), new UTF8Encoding(false));

                    WriteReport(Path.Combine(dataDir, "ActiveProjectReport.txt"), board, chosen, moduleMap, projectRoot);
                    form.DialogResult = DialogResult.OK;
                    form.Close();
                };

                string wantedBoard;
                int index = 0;
                if (profile.TryGetValue("Board", out wantedBoard))
                {
                    int found = boards.FindIndex(b => b.Name.Equals(wantedBoard, StringComparison.OrdinalIgnoreCase));
                    if (found >= 0) index = found;
                }
                boardCombo.SelectedIndex = index;

                if (form.ShowDialog() == DialogResult.OK)
                {
                    MessageBox.Show(
                        "Classic Platform project profile saved.\r\n\r\nNext recommended step:\r\nScript → Project → ClassicPlatform → Sync → ImportClassicConfig\r\n\r\nAfter reloading the configurator, use:\r\nScript → Generate → ClassicPlatform → Overlay",
                        "Classic Platform", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Classic Platform configuration failed: " + ex);
            MessageBox.Show(ex.Message, "Classic Platform Configuration Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static List<BoardInfo> DiscoverBoards(string boardsDir, List<string> globalAvailable)
    {
        var list = new List<BoardInfo>();
        foreach (string dir in Directory.GetDirectories(boardsDir).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            string cfg = Path.Combine(dir, "build_config.mk");
            if (!File.Exists(cfg)) continue;
            var b = new BoardInfo();
            b.Name = Path.GetFileName(dir);
            b.Arch = ParseScalar(cfg, "ARCH");
            b.ArchFam = ParseScalar(cfg, "ARCH_FAM");
            b.Compiler = ParseScalar(cfg, "COMPILER");
            b.SelectCore = ParseScalar(cfg, "SELECT_CORE");
            b.Available.AddRange(globalAvailable);
            b.Available.AddRange(ParseModuleVar(cfg, "MOD_AVAIL"));
            b.Required.AddRange(ParseModuleVar(cfg, "MOD_USE"));
            foreach (string r in b.Required) if (!b.Available.Contains(r, StringComparer.OrdinalIgnoreCase)) b.Available.Add(r);
            list.Add(b);
        }
        return list;
    }

    private static string ParseScalar(string path, string name)
    {
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = StripComment(raw).Trim();
            var m = Regex.Match(line, "^" + Regex.Escape(name) + @"\s*(?:\?|\+)?=\s*(.*)$", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.Trim();
        }
        return "";
    }

    private static List<string> ParseModuleVar(string path, string variable)
    {
        var result = new List<string>();
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = StripComment(raw).Trim();
            var m = Regex.Match(line, "^" + Regex.Escape(variable) + @"\s*\+?=\s*(.*)$", RegexOptions.IgnoreCase);
            if (!m.Success) continue;
            foreach (string t in Regex.Split(m.Groups[1].Value.Trim(), @"\s+"))
                if (Regex.IsMatch(t, @"^[A-Z][A-Z0-9_]*$") && !result.Contains(t, StringComparer.OrdinalIgnoreCase)) result.Add(t);
        }
        return result;
    }

    private static Dictionary<string, string> LoadModuleMap(string path)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path)) return d;
        bool first = true;
        foreach (string raw in File.ReadAllLines(path))
        {
            if (first) { first = false; continue; }
            string[] p = raw.Split(',');
            if (p.Length >= 2 && !string.IsNullOrWhiteSpace(p[0])) d[p[0].Trim()] = p[1].Trim();
        }
        return d;
    }

    private static Dictionary<string, string> LoadIni(string path)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path)) return d;
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
            int eq = line.IndexOf('=');
            if (eq <= 0) continue;
            d[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
        }
        return d;
    }

    private static string StripComment(string s)
    {
        int i = s.IndexOf('#');
        return i >= 0 ? s.Substring(0, i) : s;
    }

    private static string TokenFromLabel(string label)
    {
        int p = label.IndexOf(' ');
        return p > 0 ? label.Substring(0, p).Trim() : label.Trim();
    }

    private static void WriteReport(string path, BoardInfo board, List<string> modules, Dictionary<string, string> map, string projectRoot)
    {
        var sb = new StringBuilder();
        sb.AppendLine("AUTOSAR Configurator - Classic Platform Active Project");
        sb.AppendLine("Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine("Project: " + projectRoot);
        sb.AppendLine("Board: " + board.Name);
        sb.AppendLine("Architecture: " + board.Arch);
        sb.AppendLine("Architecture family: " + board.ArchFam);
        sb.AppendLine("Compiler: " + board.Compiler);
        sb.AppendLine("Selected core: " + board.SelectCore);
        sb.AppendLine("Selected modules: " + modules.Count);
        sb.AppendLine();
        foreach (string token in modules)
        {
            string a; map.TryGetValue(token, out a);
            sb.AppendLine(token + " -> " + (string.IsNullOrWhiteSpace(a) ? "project-specific" : a));
        }
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
    }
}
