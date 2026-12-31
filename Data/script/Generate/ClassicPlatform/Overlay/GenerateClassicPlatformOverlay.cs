using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml;

class Script
{
    private class EcucValue
    {
        public string ShortName = "";
        public string DefinitionRef = "";
        public string Value = "";
    }

    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir = AppContext.BaseDirectory;
            string dataDir = Path.Combine(baseDir, "Data", "projects", "classic-platform");
            string projectRoot = Path.Combine(baseDir, "Projects", "classic-platform-master");
            string profilePath = Path.Combine(dataDir, "ActiveProject.ini");
            string mapPath = Path.Combine(dataDir, "module_map.csv");
            string instanceDir = (AppContext.GetData("EcucInstanceDirectory") as string ?? Path.Combine(baseDir, "Data", "instance"));

            if (!File.Exists(profilePath))
                throw new InvalidOperationException("No active Classic Platform profile. Run Project → ClassicPlatform → Configure first.");
            if (!Directory.Exists(projectRoot)) throw new DirectoryNotFoundException("Classic Platform source tree not found: " + projectRoot);

            var profile = LoadIni(profilePath);
            string board = Get(profile, "Board");
            string outputSetting = Get(profile, "OutputDirectory");
            if (string.IsNullOrWhiteSpace(board)) throw new InvalidDataException("ActiveProject.ini does not contain Board=.");
            if (string.IsNullOrWhiteSpace(outputSetting)) outputSetting = "Generated\\ClassicPlatform\\" + board;
            string outputDir = Path.IsPathRooted(outputSetting) ? outputSetting : Path.Combine(baseDir, outputSetting);
            string configOut = Path.Combine(outputDir, "config");
            string reportOut = Path.Combine(outputDir, "report");
            Directory.CreateDirectory(configOut);
            Directory.CreateDirectory(reportOut);

            var map = LoadModuleMap(mapPath);
            var selectedTokens = SplitModules(Get(profile, "Modules")).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
            var selectedSet = new HashSet<string>(selectedTokens, StringComparer.OrdinalIgnoreCase);
            var ecuc = LoadEcucValues(instanceDir);

            string genericDir = Path.Combine(projectRoot, "boards", "generic");
            string boardDir = Path.Combine(projectRoot, "boards", board);
            if (!Directory.Exists(boardDir)) throw new DirectoryNotFoundException("Selected board directory not found: " + boardDir);

            var baselines = ResolveConfigFiles(genericDir, boardDir);
            int copied = 0, patchedFiles = 0, patchedMacros = 0;
            var report = new List<string>();
            report.Add("Status,ClassicModule,AutosarModule,File,Macro,OldValue,NewValue,DefinitionRef");

            foreach (var kv in baselines.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            {
                string name = kv.Key;
                string src = kv.Value;
                string token = InferClassicToken(name, map);
                if (!string.IsNullOrWhiteSpace(token) && selectedSet.Count > 0 && !selectedSet.Contains(token)) continue;

                string dst = Path.Combine(configOut, name);
                string text = File.ReadAllText(src);
                string autosar = "";
                if (!string.IsNullOrWhiteSpace(token)) map.TryGetValue(token, out autosar);
                int localPatched = 0;

                if (!string.IsNullOrWhiteSpace(autosar))
                {
                    Dictionary<string, List<EcucValue>> values;
                    if (ecuc.TryGetValue(autosar, out values))
                    {
                        string[] lines = Regex.Split(text, "(?<=\\n)");
                        for (int i = 0; i < lines.Length; i++)
                        {
                            Match m = Regex.Match(lines[i], @"^(\s*#\s*define\s+)([A-Za-z_][A-Za-z0-9_]*)(\s+)([^\r\n/]*?)(\s*(?://.*|/\*.*)?\r?\n?)$");
                            if (!m.Success) continue;
                            string macro = m.Groups[2].Value;
                            string oldValue = m.Groups[4].Value.Trim();
                            if (oldValue.Length == 0 || oldValue.StartsWith("(") && oldValue.Contains(")")) continue;
                            List<EcucValue> candidates;
                            if (!values.TryGetValue(Normalize(macro), out candidates) || candidates.Count != 1) continue;
                            EcucValue ev = candidates[0];
                            string newValue = ToClassicValue(ev.Value, oldValue);
                            if (string.IsNullOrWhiteSpace(newValue)) continue;
                            if (newValue == oldValue) continue;
                            lines[i] = m.Groups[1].Value + macro + m.Groups[3].Value + newValue + m.Groups[5].Value;
                            localPatched++; patchedMacros++;
                            report.Add(Csv("PATCHED", token, autosar, name, macro, oldValue, newValue, ev.DefinitionRef));
                        }
                        text = string.Concat(lines);
                    }
                }

                File.WriteAllText(dst, text, new UTF8Encoding(false));
                copied++;
                if (localPatched > 0) patchedFiles++;
                if (localPatched == 0) report.Add(Csv("BASELINE_COPY", token, autosar, name, "", "", "", ""));
            }

            GenerateEcucHeaders(Path.Combine(outputDir, "ecuc_generated"), ecuc, selectedTokens, map);
            WriteModuleSelection(Path.Combine(outputDir, "build_config.generated.mk"), board, selectedTokens, profile);
            WriteSourceManifest(Path.Combine(outputDir, "module_sources.generated.mk"), projectRoot, selectedTokens);
            File.WriteAllLines(Path.Combine(reportOut, "ClassicPlatformGeneration.csv"), report.ToArray(), new UTF8Encoding(false));
            WriteReadme(Path.Combine(outputDir, "README_GENERATED.txt"), projectRoot, board, selectedTokens, copied, patchedFiles, patchedMacros);

            string msg =
                "Classic Platform regeneration completed.\r\n\r\n" +
                "Board: " + board + "\r\n" +
                "Selected modules: " + selectedTokens.Count + "\r\n" +
                "Baseline configuration files emitted: " + copied + "\r\n" +
                "Files patched from ECUC values: " + patchedFiles + "\r\n" +
                "#define values regenerated: " + patchedMacros + "\r\n\r\n" +
                "Output: " + outputDir + "\r\n\r\n" +
                "Complex C configuration tables are preserved from the Classic Platform baseline unless a module-specific generator is added. The original integrated source tree is never overwritten.";
            Console.WriteLine(msg);
            MessageBox.Show(msg, "Classic Platform Generator", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Classic Platform generation failed: " + ex);
            MessageBox.Show(ex.Message, "Classic Platform Generator Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static Dictionary<string, Dictionary<string, List<EcucValue>>> LoadEcucValues(string instanceDir)
    {
        var result = new Dictionary<string, Dictionary<string, List<EcucValue>>>(StringComparer.OrdinalIgnoreCase);
        foreach (string file in Directory.GetFiles(instanceDir, "*.arxml").OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var doc = new XmlDocument(); doc.Load(file);
                XmlNodeList mods = doc.SelectNodes("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']");
                foreach (XmlNode n in mods)
                {
                    var me = n as XmlElement; if (me == null) continue;
                    string module = ChildText(me, "SHORT-NAME"); if (string.IsNullOrWhiteSpace(module)) continue;
                    Dictionary<string, List<EcucValue>> dict;
                    if (!result.TryGetValue(module, out dict)) { dict = new Dictionary<string, List<EcucValue>>(StringComparer.OrdinalIgnoreCase); result[module] = dict; }
                    XmlNodeList pvs = me.SelectNodes(".//*[local-name()='ECUC-NUMERICAL-PARAM-VALUE' or local-name()='ECUC-TEXTUAL-PARAM-VALUE']");
                    foreach (XmlNode pv in pvs)
                    {
                        var pe = pv as XmlElement; if (pe == null) continue;
                        string dr = ChildText(pe, "DEFINITION-REF"); string val = ChildText(pe, "VALUE");
                        string sn = LastSegment(dr); if (string.IsNullOrWhiteSpace(sn)) continue;
                        string key = Normalize(sn);
                        List<EcucValue> list;
                        if (!dict.TryGetValue(key, out list)) { list = new List<EcucValue>(); dict[key] = list; }
                        list.Add(new EcucValue { ShortName = sn, DefinitionRef = dr, Value = val });
                    }
                }
            }
            catch { }
        }
        return result;
    }

    private static Dictionary<string, string> ResolveConfigFiles(string genericDir, string boardDir)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        Action<string> add = dir =>
        {
            if (!Directory.Exists(dir)) return;
            foreach (string f in Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(f);
                if (!ext.Equals(".h", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".c", StringComparison.OrdinalIgnoreCase)) continue;
                string n = Path.GetFileName(f);
                if (!Regex.IsMatch(n, @"(?:_Cfg|_cfg|_LCfg|_Lcfg|_PBcfg|_PBCfg|ConfigTypes|Generated)", RegexOptions.IgnoreCase)) continue;
                d[n] = f;
            }
        };
        add(genericDir); add(boardDir); return d;
    }

    private static void GenerateEcucHeaders(string dir, Dictionary<string, Dictionary<string, List<EcucValue>>> ecuc, List<string> tokens, Dictionary<string, string> map)
    {
        Directory.CreateDirectory(dir);
        var modules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string t in tokens) { string a; if (map.TryGetValue(t, out a) && !string.IsNullOrWhiteSpace(a)) modules.Add(a); }
        foreach (string module in modules.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            Dictionary<string, List<EcucValue>> values; if (!ecuc.TryGetValue(module, out values)) continue;
            string guard = "CLASSIC_ECUC_" + Normalize(module) + "_H";
            var sb = new StringBuilder();
            sb.AppendLine("/* Generated ECUC value bridge for Classic Platform integration. */");
            sb.AppendLine("#ifndef " + guard); sb.AppendLine("#define " + guard); sb.AppendLine();
            foreach (var kv in values.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            {
                if (kv.Value.Count != 1) continue;
                EcucValue ev = kv.Value[0];
                sb.AppendLine("/* " + ev.DefinitionRef.Replace("*/", "* /") + " */");
                sb.AppendLine("#define CLASSIC_ECUC_" + Normalize(module) + "_" + Normalize(ev.ShortName) + " " + AsLiteral(ev.Value));
            }
            sb.AppendLine(); sb.AppendLine("#endif /* " + guard + " */");
            File.WriteAllText(Path.Combine(dir, module + "_EcucGenerated.h"), sb.ToString(), new UTF8Encoding(false));
        }
    }

    private static void WriteModuleSelection(string path, string board, List<string> modules, Dictionary<string, string> profile)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Generated by AUTOSAR Configurator Classic Platform integration");
        sb.AppendLine("# Include/copy these settings into an application build_config.mk as appropriate.");
        sb.AppendLine("AUTOSAR_CONFIGURATOR_BOARD := " + board);
        if (modules.Count > 0) sb.AppendLine("MOD_USE += " + string.Join(" ", modules.ToArray()));
        foreach (string m in modules) sb.AppendLine("USE_" + m + " = y");
        sb.AppendLine("pb-pc-path ?= $(CURDIR)/config");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
    }

    private static void WriteSourceManifest(string path, string projectRoot, List<string> modules)
    {
        var selected = new HashSet<string>(modules, StringComparer.OrdinalIgnoreCase);
        var rows = new List<string>();
        rows.Add("# Generated module source/include manifest from Classic Platform *.mod.mk files");
        foreach (string mf in Directory.GetFiles(projectRoot, "*.mod.mk", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            string text = File.ReadAllText(mf);
            var refs = Regex.Matches(text, @"USE_([A-Z0-9_]+)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (refs.Count == 0 || !refs.Any(r => selected.Contains(r))) continue;
            rows.Add("# " + Rel(projectRoot, mf));
            foreach (string line in File.ReadAllLines(mf))
            {
                if (line.Contains("obj-$(USE_") || line.Contains("pb-obj-$(USE_") || line.Contains("vpath-$(USE_") || line.Contains("inc-$(USE_")) rows.Add(line);
            }
            rows.Add("");
        }
        File.WriteAllLines(path, rows.ToArray(), new UTF8Encoding(false));
    }

    private static void WriteReadme(string path, string projectRoot, string board, List<string> modules, int copied, int patchedFiles, int patchedMacros)
    {
        var sb = new StringBuilder();
        sb.AppendLine("AUTOSAR Configurator - Classic Platform generated overlay");
        sb.AppendLine("========================================================");
        sb.AppendLine();
        sb.AppendLine("Board: " + board);
        sb.AppendLine("Integrated source: " + projectRoot);
        sb.AppendLine("Selected module tokens: " + string.Join(" ", modules.ToArray()));
        sb.AppendLine("Configuration files emitted: " + copied);
        sb.AppendLine("Files patched from ECUC: " + patchedFiles);
        sb.AppendLine("Simple macros patched: " + patchedMacros);
        sb.AppendLine();
        sb.AppendLine("Folders/files:");
        sb.AppendLine("  config/                  Baseline Classic Platform config files with recognized simple #defines regenerated from ECUC.");
        sb.AppendLine("  ecuc_generated/          Traceable ECUC bridge headers for selected mapped modules.");
        sb.AppendLine("  build_config.generated.mk Module selection snippet for an application build_config.mk.");
        sb.AppendLine("  module_sources.generated.mk Source/include statements extracted from the selected module *.mod.mk files.");
        sb.AppendLine("  report/ClassicPlatformGeneration.csv Detailed patch/copy report.");
        sb.AppendLine();
        sb.AppendLine("The integrated Classic Platform project is an Arctic Core-derived AUTOSAR 3.x-era implementation. It does not contain ARXML configuration inputs. This adapter therefore performs a controlled bridge: simple preprocessor configuration is round-tripped to ECUC where names match, while complex C structures remain baseline code until module-specific generators are implemented.");
        sb.AppendLine();
        sb.AppendLine("The original Projects/classic-platform-master tree is never overwritten by generation.");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
    }

    private static string ToClassicValue(string ecuc, string oldValue)
    {
        if (ecuc.Equals("true", StringComparison.OrdinalIgnoreCase)) return oldValue.IndexOf("STD_", StringComparison.OrdinalIgnoreCase) >= 0 ? "STD_ON" : "1";
        if (ecuc.Equals("false", StringComparison.OrdinalIgnoreCase)) return oldValue.IndexOf("STD_", StringComparison.OrdinalIgnoreCase) >= 0 ? "STD_OFF" : "0";
        if (Regex.IsMatch(ecuc, @"^[-+]?(?:0[xX][0-9A-Fa-f]+|\d+(?:\.\d+)?(?:[eE][-+]?\d+)?)$"))
        {
            Match suffix = Regex.Match(oldValue, @"(?i)(UL|LU|U|L)$");
            if (suffix.Success) return ecuc + suffix.Groups[1].Value;
            if (!Regex.IsMatch(oldValue, @"^[-+]?0[xX]", RegexOptions.IgnoreCase) && Regex.IsMatch(oldValue, @"[fF]$")) return ecuc + "F";
            return ecuc;
        }
        if (Regex.IsMatch(ecuc, @"^[A-Za-z_][A-Za-z0-9_]*$")) return ecuc;
        if (oldValue.StartsWith("\"") && oldValue.EndsWith("\"")) return "\"" + ecuc.Replace("\"", "\\\"") + "\"";
        return "";
    }

    private static string AsLiteral(string value)
    {
        if (value.Equals("true", StringComparison.OrdinalIgnoreCase)) return "1";
        if (value.Equals("false", StringComparison.OrdinalIgnoreCase)) return "0";
        if (Regex.IsMatch(value, @"^[-+]?(?:0[xX][0-9A-Fa-f]+|\d+(?:\.\d+)?(?:[eE][-+]?\d+)?)$")) return value;
        if (Regex.IsMatch(value, @"^[A-Za-z_][A-Za-z0-9_]*$")) return value;
        return "\"" + (value ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }

    private static Dictionary<string, string> LoadModuleMap(string path)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path)) return d;
        bool first = true; foreach (string raw in File.ReadAllLines(path)) { if (first) { first = false; continue; } string[] p = raw.Split(','); if (p.Length >= 2 && !string.IsNullOrWhiteSpace(p[0])) d[p[0].Trim()] = p[1].Trim(); }
        return d;
    }

    private static string InferClassicToken(string fileName, Dictionary<string, string> map)
    {
        string stem = Path.GetFileNameWithoutExtension(fileName);
        string prefix = Regex.Split(stem, @"_(?:Arc_)?(?:Cfg|cfg|LCfg|Lcfg|PBcfg|PBCfg)|_")[0];
        string np = Normalize(prefix);
        foreach (string t in map.Keys) if (Normalize(t) == np) return t;
        foreach (var kv in map) if (!string.IsNullOrWhiteSpace(kv.Value) && Normalize(kv.Value) == np) return kv.Key;
        return "";
    }

    private static Dictionary<string, string> LoadIni(string path)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string raw in File.ReadAllLines(path)) { string line = raw.Trim(); if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue; int eq = line.IndexOf('='); if (eq > 0) d[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim(); }
        return d;
    }

    private static string ChildText(XmlElement parent, string localName) { foreach (XmlNode n in parent.ChildNodes) { var e = n as XmlElement; if (e != null && e.LocalName == localName) return (e.InnerText ?? "").Trim(); } return ""; }
    private static string LastSegment(string s) { if (string.IsNullOrWhiteSpace(s)) return ""; int i = s.LastIndexOf('/'); return i >= 0 ? s.Substring(i + 1) : s; }
    private static string Get(Dictionary<string, string> d, string key) { string v; return d.TryGetValue(key, out v) ? v : ""; }
    private static IEnumerable<string> SplitModules(string s) { return (s ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()); }
    private static string Normalize(string s) { return Regex.Replace(s ?? "", "[^A-Za-z0-9]", "").ToUpperInvariant(); }
    private static string Rel(string root, string path) { string r = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar; string p = Path.GetFullPath(path); return p.StartsWith(r, StringComparison.OrdinalIgnoreCase) ? p.Substring(r.Length) : p; }
    private static string Csv(params string[] f) { return string.Join(",", f.Select(x => "\"" + (x ?? "").Replace("\"", "\"\"") + "\"").ToArray()); }
}
