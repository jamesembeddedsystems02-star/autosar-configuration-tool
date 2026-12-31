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
    private const string AsrNs = "http://autosar.org/schema/r4.0";

    private class ContainerDef
    {
        public string Name = "";
        public string Path = "";
        public string Dest = "ECUC-PARAM-CONF-CONTAINER-DEF";
    }

    private class ParamDef
    {
        public string Module = "";
        public string ShortName = "";
        public string Path = "";
        public string Dest = "";
        public List<ContainerDef> Containers = new List<ContainerDef>();
    }

    private class MacroValue
    {
        public string Name = "";
        public string Value = "";
        public string Source = "";
    }

    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir = AppContext.BaseDirectory;
            string dataDir = Path.Combine(baseDir, "Data", "projects", "classic-platform");
            string projectRoot = Path.Combine(baseDir, "Projects", "classic-platform-master");
            string profilePath = Path.Combine(dataDir, "ActiveProject.ini");
            string bswmdPath = Path.Combine(baseDir, "Data", "bswmd", "AUTOSAR_MOD_ECUConfigurationParameters.arxml");
            string instanceDir = (AppContext.GetData("EcucInstanceDirectory") as string ?? Path.Combine(baseDir, "Data", "instance"));
            string mapPath = Path.Combine(dataDir, "module_map.csv");

            if (!File.Exists(profilePath))
                throw new InvalidOperationException("No active Classic Platform profile. Run Project → ClassicPlatform → Configure first.");
            if (!Directory.Exists(projectRoot)) throw new DirectoryNotFoundException("Classic Platform project not found: " + projectRoot);
            if (!File.Exists(bswmdPath)) throw new FileNotFoundException("AUTOSAR BSWMD not found.", bswmdPath);

            var profile = LoadIni(profilePath);
            string board = Get(profile, "Board");
            if (string.IsNullOrWhiteSpace(board)) throw new InvalidDataException("ActiveProject.ini does not contain Board=.");
            string boardDir = Path.Combine(projectRoot, "boards", board);
            if (!Directory.Exists(boardDir)) throw new DirectoryNotFoundException("Selected board directory does not exist: " + boardDir);

            DialogResult answer = MessageBox.Show(
                "This operation imports simple Classic Platform #define configuration values into matching AUTOSAR ECUC instance parameters.\r\n\r\n" +
                "A backup of affected Data\\instance ARXML files will be created first. Complex C structures are not converted automatically.\r\n\r\nContinue?",
                "Import Classic Platform Configuration", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            var moduleMap = LoadModuleMap(mapPath);
            var paramIndex = BuildParameterIndex(bswmdPath);
            var instanceFiles = FindInstanceFiles(instanceDir);
            var selectedTokens = new HashSet<string>(SplitModules(Get(profile, "Modules")), StringComparer.OrdinalIgnoreCase);

            var configFiles = ResolveConfigFiles(Path.Combine(projectRoot, "boards", "generic"), boardDir);
            var rows = new List<string>();
            rows.Add("Status,ClassicModule,AutosarModule,Macro,EcucParameter,Value,SourceFile");
            int matched = 0, skipped = 0, changedFiles = 0;
            var changed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            string backupDir = Path.Combine(dataDir, "backups", stamp);
            Directory.CreateDirectory(backupDir);

            foreach (string file in configFiles)
            {
                string classicToken = InferClassicToken(Path.GetFileName(file), moduleMap);
                if (string.IsNullOrWhiteSpace(classicToken)) continue;
                if (selectedTokens.Count > 0 && !selectedTokens.Contains(classicToken)) continue;

                string autosarModule;
                if (!moduleMap.TryGetValue(classicToken, out autosarModule) || string.IsNullOrWhiteSpace(autosarModule)) continue;
                Dictionary<string, List<ParamDef>> moduleParams;
                if (!paramIndex.TryGetValue(autosarModule, out moduleParams)) continue;
                string instancePath;
                if (!instanceFiles.TryGetValue(autosarModule, out instancePath)) continue;

                List<MacroValue> macros = ParseMacros(file);
                if (macros.Count == 0) continue;

                XmlDocument doc = null;
                XmlElement moduleElement = null;
                bool fileChanged = false;
                foreach (MacroValue macro in macros)
                {
                    string key = Normalize(macro.Name);
                    List<ParamDef> candidates;
                    if (!moduleParams.TryGetValue(key, out candidates) || candidates.Count != 1)
                    {
                        skipped++;
                        continue;
                    }
                    ParamDef pd = candidates[0];
                    string converted;
                    if (!TryConvertValue(pd.Dest, macro.Value, out converted))
                    {
                        skipped++;
                        rows.Add(Csv("SKIP_VALUE", classicToken, autosarModule, macro.Name, pd.ShortName, macro.Value, Rel(projectRoot, file)));
                        continue;
                    }

                    if (doc == null)
                    {
                        doc = new XmlDocument(); doc.PreserveWhitespace = false; doc.Load(instancePath);
                        moduleElement = doc.SelectSingleNode("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']") as XmlElement;
                        if (moduleElement == null) throw new InvalidDataException("No ECUC module element in " + instancePath);
                    }

                    XmlElement target = moduleElement;
                    foreach (ContainerDef cd in pd.Containers)
                        target = EnsureContainer(doc, target, cd.Name, cd.Path, cd.Dest);
                    RemoveParameterByDefinitionRef(target, pd.Path);
                    AddParameter(doc, target, pd, converted);
                    matched++;
                    fileChanged = true;
                    rows.Add(Csv("IMPORTED", classicToken, autosarModule, macro.Name, pd.ShortName, converted, Rel(projectRoot, file)));
                }

                if (fileChanged && doc != null)
                {
                    if (!changed.Contains(instancePath))
                    {
                        File.Copy(instancePath, Path.Combine(backupDir, Path.GetFileName(instancePath)), true);
                        changed.Add(instancePath);
                    }
                    doc.Save(instancePath);
                    changedFiles++;
                }
            }

            string report = Path.Combine(dataDir, "ClassicConfigImport_" + stamp + ".csv");
            File.WriteAllLines(report, rows.ToArray(), new UTF8Encoding(false));
            string summary =
                "Classic Platform configuration import completed.\r\n\r\n" +
                "Board: " + board + "\r\n" +
                "Matched ECUC parameters: " + matched + "\r\n" +
                "Changed ARXML modules: " + changed.Count + "\r\n" +
                "Unmatched/complex macros skipped: " + skipped + "\r\n\r\n" +
                "Backup: Data\\projects\\classic-platform\\backups\\" + stamp + "\r\n" +
                "Report: " + Path.GetFileName(report) + "\r\n\r\n" +
                "Reload the configurator before editing or generating code.";
            Console.WriteLine(summary);
            MessageBox.Show(summary, "Classic Platform Import", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Classic Platform config import failed: " + ex);
            MessageBox.Show(ex.Message, "Classic Platform Import Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static Dictionary<string, Dictionary<string, List<ParamDef>>> BuildParameterIndex(string bswmdPath)
    {
        var result = new Dictionary<string, Dictionary<string, List<ParamDef>>>(StringComparer.OrdinalIgnoreCase);
        var doc = new XmlDocument(); doc.PreserveWhitespace = false; doc.Load(bswmdPath);
        XmlNodeList modules = doc.SelectNodes("//*[local-name()='ECUC-MODULE-DEF']");
        foreach (XmlNode mn in modules)
        {
            var me = mn as XmlElement; if (me == null) continue;
            string moduleName = ChildText(me, "SHORT-NAME"); if (string.IsNullOrWhiteSpace(moduleName)) continue;
            var dict = new Dictionary<string, List<ParamDef>>(StringComparer.OrdinalIgnoreCase);
            foreach (XmlNode n in me.SelectNodes(".//*[contains(local-name(), '-PARAM-DEF')]"))
            {
                var pe = n as XmlElement; if (pe == null) continue;
                string shortName = ChildText(pe, "SHORT-NAME"); if (string.IsNullOrWhiteSpace(shortName)) continue;
                var containers = new List<ContainerDef>();
                XmlNode parent = pe.ParentNode;
                while (parent != null && parent != me)
                {
                    var ce = parent as XmlElement;
                    if (ce != null && (ce.LocalName == "ECUC-PARAM-CONF-CONTAINER-DEF" || ce.LocalName == "ECUC-CHOICE-CONTAINER-DEF"))
                    {
                        string cn = ChildText(ce, "SHORT-NAME");
                        if (!string.IsNullOrWhiteSpace(cn)) containers.Insert(0, new ContainerDef { Name = cn, Dest = ce.LocalName });
                    }
                    parent = parent.ParentNode;
                }
                string current = "/AUTOSAR/EcucDefs/" + moduleName;
                foreach (ContainerDef c in containers) { current += "/" + c.Name; c.Path = current; }
                var pd = new ParamDef { Module = moduleName, ShortName = shortName, Path = current + "/" + shortName, Dest = pe.LocalName, Containers = containers };
                string key = Normalize(shortName);
                List<ParamDef> list;
                if (!dict.TryGetValue(key, out list)) { list = new List<ParamDef>(); dict[key] = list; }
                list.Add(pd);
            }
            result[moduleName] = dict;
        }
        return result;
    }

    private static Dictionary<string, string> FindInstanceFiles(string instanceDir)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string f in Directory.GetFiles(instanceDir, "*.arxml"))
        {
            try
            {
                var doc = new XmlDocument(); doc.Load(f);
                var m = doc.SelectSingleNode("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']") as XmlElement;
                if (m == null) continue;
                string name = ChildText(m, "SHORT-NAME");
                if (!string.IsNullOrWhiteSpace(name) && !d.ContainsKey(name)) d[name] = f;
            }
            catch { }
        }
        return d;
    }

    private static List<string> ResolveConfigFiles(string genericDir, string boardDir)
    {
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        Action<string> addDir = dir =>
        {
            if (!Directory.Exists(dir)) return;
            foreach (string f in Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(f);
                if (!ext.Equals(".h", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".c", StringComparison.OrdinalIgnoreCase)) continue;
                string n = Path.GetFileName(f);
                if (!Regex.IsMatch(n, @"(?:_Cfg|_cfg|_LCfg|_Lcfg|_PBcfg|_PBCfg|ConfigTypes|Generated)", RegexOptions.IgnoreCase)) continue;
                files[n] = f;
            }
        };
        addDir(genericDir); addDir(boardDir);
        return files.Values.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static List<MacroValue> ParseMacros(string path)
    {
        var result = new List<MacroValue>();
        foreach (string raw in File.ReadAllLines(path))
        {
            Match m = Regex.Match(raw, @"^\s*#\s*define\s+([A-Za-z_][A-Za-z0-9_]*)\s+(.+?)\s*$");
            if (!m.Success) continue;
            string name = m.Groups[1].Value;
            string value = m.Groups[2].Value.Trim();
            int c1 = value.IndexOf("//", StringComparison.Ordinal); if (c1 >= 0) value = value.Substring(0, c1).Trim();
            int c2 = value.IndexOf("/*", StringComparison.Ordinal); if (c2 >= 0) value = value.Substring(0, c2).Trim();
            if (value.Length == 0 || value.StartsWith("(") && value.Contains(")")) continue;
            result.Add(new MacroValue { Name = name, Value = value, Source = path });
        }
        return result;
    }

    private static bool TryConvertValue(string dest, string raw, out string value)
    {
        value = raw.Trim();
        if (dest == "ECUC-BOOLEAN-PARAM-DEF")
        {
            if (value.Equals("STD_ON", StringComparison.OrdinalIgnoreCase) || value.Equals("TRUE", StringComparison.OrdinalIgnoreCase) || value == "1" || value == "1U") { value = "true"; return true; }
            if (value.Equals("STD_OFF", StringComparison.OrdinalIgnoreCase) || value.Equals("FALSE", StringComparison.OrdinalIgnoreCase) || value == "0" || value == "0U") { value = "false"; return true; }
            bool b; if (bool.TryParse(value, out b)) { value = b ? "true" : "false"; return true; }
            return false;
        }
        if (dest == "ECUC-INTEGER-PARAM-DEF")
        {
            string v = Regex.Replace(value.Trim(), @"(?i)(?:UL|LU|U|L)+$", "");
            if (Regex.IsMatch(v, @"^[-+]?0[xX][0-9A-Fa-f]+$")) { value = v; return true; }
            long iv; if (long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out iv)) { value = v; return true; }
            return false;
        }
        if (dest == "ECUC-FLOAT-PARAM-DEF")
        {
            string v = Regex.Replace(value.Trim(), @"[fF]$", "");
            double d; if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) { value = v; return true; }
            return false;
        }
        if (dest == "ECUC-ENUMERATION-PARAM-DEF" || dest == "ECUC-STRING-PARAM-DEF" || dest == "ECUC-FUNCTION-NAME-DEF" || dest == "ECUC-LINKER-SYMBOL-DEF")
        {
            value = value.Trim().Trim('"');
            return value.Length > 0 && !value.Contains(" ");
        }
        return false;
    }

    private static XmlElement EnsureContainer(XmlDocument doc, XmlElement parent, string shortName, string defPath, string dest)
    {
        string listName = parent.LocalName == "ECUC-MODULE-CONFIGURATION-VALUES" ? "CONTAINERS" : "SUB-CONTAINERS";
        XmlElement list = EnsureChild(doc, parent, listName);
        foreach (XmlNode n in list.ChildNodes)
        {
            var e = n as XmlElement; if (e == null || e.LocalName != "ECUC-CONTAINER-VALUE") continue;
            if (ChildText(e, "SHORT-NAME").Equals(shortName, StringComparison.OrdinalIgnoreCase)) return e;
        }
        XmlElement c = doc.CreateElement("ECUC-CONTAINER-VALUE", AsrNs);
        XmlElement sn = doc.CreateElement("SHORT-NAME", AsrNs); sn.InnerText = shortName; c.AppendChild(sn);
        XmlElement dr = doc.CreateElement("DEFINITION-REF", AsrNs); dr.SetAttribute("DEST", dest); dr.InnerText = defPath; c.AppendChild(dr);
        list.AppendChild(c);
        return c;
    }

    private static void RemoveParameterByDefinitionRef(XmlElement container, string defPath)
    {
        XmlElement list = DirectChild(container, "PARAMETER-VALUES"); if (list == null) return;
        var remove = new List<XmlNode>();
        foreach (XmlNode n in list.ChildNodes)
        {
            var e = n as XmlElement; if (e == null) continue;
            if (ChildText(e, "DEFINITION-REF").Equals(defPath, StringComparison.OrdinalIgnoreCase)) remove.Add(n);
        }
        foreach (XmlNode n in remove) list.RemoveChild(n);
    }

    private static void AddParameter(XmlDocument doc, XmlElement container, ParamDef pd, string value)
    {
        XmlElement list = EnsureChild(doc, container, "PARAMETER-VALUES");
        bool textual = pd.Dest == "ECUC-ENUMERATION-PARAM-DEF" || pd.Dest == "ECUC-STRING-PARAM-DEF" || pd.Dest == "ECUC-FUNCTION-NAME-DEF" || pd.Dest == "ECUC-LINKER-SYMBOL-DEF";
        XmlElement pv = doc.CreateElement(textual ? "ECUC-TEXTUAL-PARAM-VALUE" : "ECUC-NUMERICAL-PARAM-VALUE", AsrNs);
        XmlElement dr = doc.CreateElement("DEFINITION-REF", AsrNs); dr.SetAttribute("DEST", pd.Dest); dr.InnerText = pd.Path; pv.AppendChild(dr);
        XmlElement v = doc.CreateElement("VALUE", AsrNs); v.InnerText = value; pv.AppendChild(v);
        list.AppendChild(pv);
    }

    private static XmlElement EnsureChild(XmlDocument doc, XmlElement parent, string localName)
    {
        XmlElement e = DirectChild(parent, localName); if (e != null) return e;
        e = doc.CreateElement(localName, AsrNs); parent.AppendChild(e); return e;
    }

    private static XmlElement DirectChild(XmlElement parent, string localName)
    {
        foreach (XmlNode n in parent.ChildNodes) { var e = n as XmlElement; if (e != null && e.LocalName == localName) return e; }
        return null;
    }

    private static string ChildText(XmlElement parent, string localName)
    {
        XmlElement e = DirectChild(parent, localName); return e == null ? "" : (e.InnerText ?? "").Trim();
    }

    private static Dictionary<string, string> LoadModuleMap(string path)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path)) return d;
        bool first = true;
        foreach (string raw in File.ReadAllLines(path))
        {
            if (first) { first = false; continue; }
            string[] p = raw.Split(','); if (p.Length >= 2 && !string.IsNullOrWhiteSpace(p[0])) d[p[0].Trim()] = p[1].Trim();
        }
        return d;
    }

    private static string InferClassicToken(string fileName, Dictionary<string, string> moduleMap)
    {
        string stem = Path.GetFileNameWithoutExtension(fileName);
        string prefix = Regex.Split(stem, @"_(?:Arc_)?(?:Cfg|cfg|LCfg|Lcfg|PBcfg|PBCfg)|_")[0];
        string np = Normalize(prefix);
        foreach (string token in moduleMap.Keys)
        {
            if (Normalize(token) == np) return token;
        }
        foreach (var kv in moduleMap)
        {
            if (!string.IsNullOrWhiteSpace(kv.Value) && Normalize(kv.Value) == np) return kv.Key;
        }
        return "";
    }

    private static Dictionary<string, string> LoadIni(string path)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.Trim(); if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
            int eq = line.IndexOf('='); if (eq > 0) d[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
        }
        return d;
    }

    private static string Get(Dictionary<string, string> d, string key) { string v; return d.TryGetValue(key, out v) ? v : ""; }
    private static IEnumerable<string> SplitModules(string s) { return (s ?? "").Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()); }
    private static string Normalize(string s) { return Regex.Replace(s ?? "", "[^A-Za-z0-9]", "").ToUpperInvariant(); }
    private static string Rel(string root, string path) { string r = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar; string p = Path.GetFullPath(path); return p.StartsWith(r, StringComparison.OrdinalIgnoreCase) ? p.Substring(r.Length) : p; }
    private static string Csv(params string[] fields) { return string.Join(",", fields.Select(x => "\"" + (x ?? "").Replace("\"", "\"\"") + "\"").ToArray()); }
}
