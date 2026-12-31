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

    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        using (var dialog = new OpenFileDialog())
        {
            dialog.Title = "Import Vector CANdela CDD diagnostic data";
            dialog.Filter = "CANdela diagnostic description (*.cdd)|*.cdd|XML files (*.xml)|*.xml|All files (*.*)|*.*";
            dialog.Multiselect = false;
            if (dialog.ShowDialog() != DialogResult.OK) return;

            try
            {
                string raw = File.ReadAllText(dialog.FileName);
                var source = new XmlDocument();
                source.PreserveWhitespace = false;
                try { source.LoadXml(raw); }
                catch (Exception ex) { throw new InvalidDataException("This CDD is not readable XML. Binary/proprietary CDD variants are not supported by this importer. " + ex.Message); }

                var dids = new HashSet<int>();
                var dtcs = new HashSet<int>();
                ScanXml(source, dids, dtcs);
                ScanText(raw, dids, dtcs);
                var services = FindServiceIds(raw);

                string baseDir = AppContext.BaseDirectory;
                string instanceDir = (AppContext.GetData("EcucInstanceDirectory") as string ?? Path.Combine(baseDir, "Data", "instance"));
                string reportDir = Path.Combine(baseDir, "Data", "imports");
                Directory.CreateDirectory(instanceDir);
                Directory.CreateDirectory(reportDir);

                string token = "CDD_" + Sanitize(Path.GetFileNameWithoutExtension(dialog.FileName)) + "_";
                string dcmFile = Path.Combine(instanceDir, "Dcm_Template.arxml");
                string demFile = Path.Combine(instanceDir, "Dem_Template.arxml");
                EnsureMinimalModuleFile(dcmFile, "Dcm", "VARIANT-POST-BUILD");
                EnsureMinimalModuleFile(demFile, "Dem", "VARIANT-POST-BUILD");

                if (dids.Count > 0)
                {
                    var dcm = Load(dcmFile);
                    XmlElement module = GetModule(dcm);
                    XmlElement cfg = EnsureContainer(dcm, module, "DcmConfigSet", "/AUTOSAR/EcucDefs/Dcm/DcmConfigSet");
                    XmlElement dsp = EnsureContainer(dcm, cfg, "DcmDsp", "/AUTOSAR/EcucDefs/Dcm/DcmConfigSet/DcmDsp");
                    RemoveChildrenWithPrefix(dsp, token);

                    foreach (int did in dids.OrderBy(x => x))
                    {
                        string baseName = token + "DID_" + did.ToString("X4");
                        string infoName = baseName + "_Info";
                        XmlElement info = AddContainer(dcm, dsp, infoName, "/AUTOSAR/EcucDefs/Dcm/DcmConfigSet/DcmDsp/DcmDspDidInfo");
                        AddNumericalParam(dcm, info, "/AUTOSAR/EcucDefs/Dcm/DcmConfigSet/DcmDsp/DcmDspDidInfo/DcmDspDidDynamicallyDefined", "ECUC-BOOLEAN-PARAM-DEF", "false");

                        XmlElement didC = AddContainer(dcm, dsp, baseName, "/AUTOSAR/EcucDefs/Dcm/DcmConfigSet/DcmDsp/DcmDspDid");
                        AddNumericalParam(dcm, didC, "/AUTOSAR/EcucDefs/Dcm/DcmConfigSet/DcmDsp/DcmDspDid/DcmDspDidIdentifier", "ECUC-INTEGER-PARAM-DEF", did.ToString(CultureInfo.InvariantCulture));
                        AddNumericalParam(dcm, didC, "/AUTOSAR/EcucDefs/Dcm/DcmConfigSet/DcmDsp/DcmDspDid/DcmDspDidUsed", "ECUC-BOOLEAN-PARAM-DEF", "true");
                        AddTextParam(dcm, didC, "/AUTOSAR/EcucDefs/Dcm/DcmConfigSet/DcmDsp/DcmDspDid/DcmDspDidUsePort", "ECUC-ENUMERATION-PARAM-DEF", "USE_DATA_ELEMENT_SPECIFIC_INTERFACES");
                        AddReference(dcm, didC, "/AUTOSAR/EcucDefs/Dcm/DcmConfigSet/DcmDsp/DcmDspDid/DcmDspDidInfoRef", "ECUC-REFERENCE-DEF", "/AutosarConfigurator/Dcm/DcmConfigSet/DcmDsp/" + infoName);
                    }
                    dcm.Save(dcmFile);
                }

                if (dtcs.Count > 0)
                {
                    var dem = Load(demFile);
                    XmlElement module = GetModule(dem);
                    XmlElement cfg = EnsureContainer(dem, module, "DemConfigSet", "/AUTOSAR/EcucDefs/Dem/DemConfigSet");
                    RemoveChildrenWithPrefix(cfg, token);

                    foreach (int dtc in dtcs.OrderBy(x => x))
                    {
                        string baseName = token + "DTC_" + dtc.ToString("X6");
                        string attrName = baseName + "_Attributes";
                        XmlElement attr = AddContainer(dem, cfg, attrName, "/AUTOSAR/EcucDefs/Dem/DemConfigSet/DemDTCAttributes");
                        AddNumericalParam(dem, attr, "/AUTOSAR/EcucDefs/Dem/DemConfigSet/DemDTCAttributes/DemAgingAllowed", "ECUC-BOOLEAN-PARAM-DEF", "false");
                        AddNumericalParam(dem, attr, "/AUTOSAR/EcucDefs/Dem/DemConfigSet/DemDTCAttributes/DemDTCPriority", "ECUC-INTEGER-PARAM-DEF", "1");

                        XmlElement dtcC = AddContainer(dem, cfg, baseName, "/AUTOSAR/EcucDefs/Dem/DemConfigSet/DemDTC");
                        AddNumericalParam(dem, dtcC, "/AUTOSAR/EcucDefs/Dem/DemConfigSet/DemDTC/DemDtcValue", "ECUC-INTEGER-PARAM-DEF", dtc.ToString(CultureInfo.InvariantCulture));
                        AddReference(dem, dtcC, "/AUTOSAR/EcucDefs/Dem/DemConfigSet/DemDTC/DemDTCAttributesRef", "ECUC-REFERENCE-DEF", "/AutosarConfigurator/Dem/DemConfigSet/" + attrName);
                    }
                    dem.Save(demFile);
                }

                string reportFile = Path.Combine(reportDir, Sanitize(Path.GetFileNameWithoutExtension(dialog.FileName)) + "_cdd_import_report.txt");
                var sb = new StringBuilder();
                sb.AppendLine("CDD import report");
                sb.AppendLine("Source: " + dialog.FileName);
                sb.AppendLine("DIDs found: " + dids.Count);
                foreach (int x in dids.OrderBy(x => x)) sb.AppendLine("  DID 0x" + x.ToString("X4") + " (" + x + ")");
                sb.AppendLine("DTCs found: " + dtcs.Count);
                foreach (int x in dtcs.OrderBy(x => x)) sb.AppendLine("  DTC 0x" + x.ToString("X6") + " (" + x + ")");
                sb.AppendLine("Candidate UDS service IDs found: " + services.Count);
                foreach (int x in services.OrderBy(x => x)) sb.AppendLine("  SID 0x" + x.ToString("X2"));
                sb.AppendLine();
                sb.AppendLine("Notes:");
                sb.AppendLine("- CDD layouts differ across CANdela projects. DID/DTC extraction is best-effort and should be reviewed.");
                sb.AppendLine("- DCM DID access permissions, data callbacks/ports, sizes, sessions/security and signal mapping must be completed.");
                sb.AppendLine("- DEM event mapping and memory-destination references must be completed for the target ECU.");
                File.WriteAllText(reportFile, sb.ToString(), Encoding.UTF8);

                Console.WriteLine("CDD import completed: " + dids.Count + " DID(s), " + dtcs.Count + " DTC(s), " + services.Count + " candidate service SID(s).");
                Console.WriteLine("Report: " + reportFile);
                MessageBox.Show(
                    "CDD import completed.\r\n\r\nDIDs: " + dids.Count + "\r\nDTCs: " + dtcs.Count + "\r\nCandidate UDS SIDs: " + services.Count +
                    "\r\n\r\nDIDs were added to Dcm and DTCs to Dem when detected. A review report is in Data\\imports.\r\n\r\nUse Reload to refresh the configurator. Complete target-specific DCM/DEM references, access permissions, data callbacks and memory mapping before code generation.",
                    "CDD Import", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Console.WriteLine("CDD import failed: " + ex);
                MessageBox.Show(ex.Message, "CDD Import Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private static void ScanXml(XmlDocument doc, HashSet<int> dids, HashSet<int> dtcs)
    {
        foreach (XmlNode n in doc.SelectNodes("//*"))
        {
            string marker = (n.LocalName ?? "").ToUpperInvariant();
            bool didContext = marker.Contains("DID") || marker.Contains("DATAIDENT") || marker.Contains("DATA_IDENTIFIER");
            bool dtcContext = marker.Contains("DTC") || marker.Contains("TROUBLECODE") || marker.Contains("TROUBLE_CODE");

            if (didContext) AddNumbers(n.InnerText, dids, 0xFFFF, 4);
            if (dtcContext) AddNumbers(n.InnerText, dtcs, 0xFFFFFF, 6);

            if (n.Attributes != null)
            {
                foreach (XmlAttribute a in n.Attributes)
                {
                    string am = (a.LocalName ?? "").ToUpperInvariant();
                    if (didContext || am.Contains("DID") || am.Contains("DATAIDENT")) AddNumbers(a.Value, dids, 0xFFFF, 4);
                    if (dtcContext || am.Contains("DTC") || am.Contains("TROUBLE")) AddNumbers(a.Value, dtcs, 0xFFFFFF, 6);
                }
            }
        }
    }

    private static void ScanText(string raw, HashSet<int> dids, HashSet<int> dtcs)
    {
        foreach (Match m in Regex.Matches(raw, @"(?is)(?:\bDID\b|DATA[\s_\-]*IDENT(?:IFIER)?)[^0-9A-Fa-f]{0,48}(?:0x|#)?([0-9A-Fa-f]{4})"))
            AddHex(m.Groups[1].Value, dids, 0xFFFF);
        foreach (Match m in Regex.Matches(raw, @"(?is)(?:\bDTC\b|TROUBLE[\s_\-]*CODE)[^0-9A-Fa-f]{0,48}(?:0x|#)?([0-9A-Fa-f]{4,6})"))
            AddHex(m.Groups[1].Value, dtcs, 0xFFFFFF);
    }

    private static void AddNumbers(string text, HashSet<int> set, int max, int expectedHexDigits)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        foreach (Match m in Regex.Matches(text, @"(?:0x|#)([0-9A-Fa-f]{1,6})")) AddHex(m.Groups[1].Value, set, max);
        string t = text.Trim();
        if (Regex.IsMatch(t, "^[0-9]+$") && int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int dec) && dec >= 0 && dec <= max) set.Add(dec);
        if (Regex.IsMatch(t, "^[0-9A-Fa-f]{" + expectedHexDigits + "}$")) AddHex(t, set, max);
    }

    private static void AddHex(string hex, HashSet<int> set, int max)
    {
        if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v) && v >= 0 && v <= max) set.Add(v);
    }

    private static HashSet<int> FindServiceIds(string raw)
    {
        int[] known = new[] { 0x10,0x11,0x14,0x19,0x22,0x23,0x24,0x27,0x28,0x2A,0x2C,0x2E,0x2F,0x31,0x34,0x35,0x36,0x37,0x38,0x3D,0x3E,0x83,0x84,0x85,0x86,0x87 };
        var result = new HashSet<int>();
        foreach (int sid in known)
        {
            string hex = sid.ToString("X2");
            if (Regex.IsMatch(raw, @"(?is)(?:SERVICE|SID|UDS).{0,80}(?:0x|#)?" + hex + @"\b") || Regex.IsMatch(raw, @"(?is)(?:0x|#)" + hex + @"\b.{0,80}(?:SERVICE|SID|UDS)"))
                result.Add(sid);
        }
        return result;
    }

    private static XmlDocument Load(string path)
    {
        var d = new XmlDocument(); d.PreserveWhitespace = false; d.Load(path); return d;
    }

    private static XmlElement GetModule(XmlDocument doc)
    {
        var n = doc.SelectSingleNode("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']") as XmlElement;
        if (n == null) throw new InvalidDataException("No ECUC-MODULE-CONFIGURATION-VALUES found.");
        return n;
    }

    private static XmlElement EnsureContainer(XmlDocument doc, XmlElement parent, string shortName, string defPath)
    {
        XmlElement list = EnsureChild(doc, parent, parent.LocalName == "ECUC-MODULE-CONFIGURATION-VALUES" ? "CONTAINERS" : "SUB-CONTAINERS");
        foreach (XmlNode n in list.ChildNodes)
        {
            var e = n as XmlElement;
            if (e == null || e.LocalName != "ECUC-CONTAINER-VALUE") continue;
            var sn = DirectChild(e, "SHORT-NAME");
            if (sn != null && sn.InnerText == shortName) return e;
        }
        return AddContainerToList(doc, list, shortName, defPath);
    }

    private static XmlElement AddContainer(XmlDocument doc, XmlElement parent, string shortName, string defPath)
    {
        XmlElement list = EnsureChild(doc, parent, parent.LocalName == "ECUC-MODULE-CONFIGURATION-VALUES" ? "CONTAINERS" : "SUB-CONTAINERS");
        return AddContainerToList(doc, list, shortName, defPath);
    }

    private static XmlElement AddContainerToList(XmlDocument doc, XmlElement list, string shortName, string defPath)
    {
        XmlElement c = doc.CreateElement("ECUC-CONTAINER-VALUE", AsrNs);
        XmlElement sn = doc.CreateElement("SHORT-NAME", AsrNs); sn.InnerText = shortName; c.AppendChild(sn);
        XmlElement dr = doc.CreateElement("DEFINITION-REF", AsrNs); dr.SetAttribute("DEST", "ECUC-PARAM-CONF-CONTAINER-DEF"); dr.InnerText = defPath; c.AppendChild(dr);
        list.AppendChild(c); return c;
    }

    private static void RemoveChildrenWithPrefix(XmlElement parent, string prefix)
    {
        XmlElement list = DirectChild(parent, "SUB-CONTAINERS");
        if (list == null) return;
        var remove = new List<XmlNode>();
        foreach (XmlNode n in list.ChildNodes)
        {
            var e = n as XmlElement;
            if (e == null || e.LocalName != "ECUC-CONTAINER-VALUE") continue;
            XmlElement sn = DirectChild(e, "SHORT-NAME");
            if (sn != null && sn.InnerText.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) remove.Add(e);
        }
        foreach (XmlNode n in remove) list.RemoveChild(n);
    }

    private static void AddNumericalParam(XmlDocument doc, XmlElement container, string defPath, string dest, string value)
    {
        XmlElement list = EnsureChild(doc, container, "PARAMETER-VALUES");
        XmlElement pv = doc.CreateElement("ECUC-NUMERICAL-PARAM-VALUE", AsrNs);
        XmlElement dr = doc.CreateElement("DEFINITION-REF", AsrNs); dr.SetAttribute("DEST", dest); dr.InnerText = defPath; pv.AppendChild(dr);
        XmlElement v = doc.CreateElement("VALUE", AsrNs); v.InnerText = value; pv.AppendChild(v); list.AppendChild(pv);
    }

    private static void AddTextParam(XmlDocument doc, XmlElement container, string defPath, string dest, string value)
    {
        XmlElement list = EnsureChild(doc, container, "PARAMETER-VALUES");
        XmlElement pv = doc.CreateElement("ECUC-TEXTUAL-PARAM-VALUE", AsrNs);
        XmlElement dr = doc.CreateElement("DEFINITION-REF", AsrNs); dr.SetAttribute("DEST", dest); dr.InnerText = defPath; pv.AppendChild(dr);
        XmlElement v = doc.CreateElement("VALUE", AsrNs); v.InnerText = value; pv.AppendChild(v); list.AppendChild(pv);
    }

    private static void AddReference(XmlDocument doc, XmlElement container, string defPath, string dest, string valueRef)
    {
        XmlElement list = EnsureChild(doc, container, "REFERENCE-VALUES");
        XmlElement rv = doc.CreateElement("ECUC-REFERENCE-VALUE", AsrNs);
        XmlElement dr = doc.CreateElement("DEFINITION-REF", AsrNs); dr.SetAttribute("DEST", dest); dr.InnerText = defPath; rv.AppendChild(dr);
        XmlElement vr = doc.CreateElement("VALUE-REF", AsrNs); vr.SetAttribute("DEST", "ECUC-CONTAINER-VALUE"); vr.InnerText = valueRef; rv.AppendChild(vr); list.AppendChild(rv);
    }

    private static XmlElement EnsureChild(XmlDocument doc, XmlElement parent, string localName)
    {
        XmlElement e = DirectChild(parent, localName);
        if (e != null) return e;
        e = doc.CreateElement(localName, AsrNs); parent.AppendChild(e); return e;
    }

    private static XmlElement DirectChild(XmlElement parent, string localName)
    {
        foreach (XmlNode n in parent.ChildNodes) { var e = n as XmlElement; if (e != null && e.LocalName == localName) return e; }
        return null;
    }

    private static void EnsureMinimalModuleFile(string path, string module, string variant)
    {
        if (File.Exists(path)) return;
        string xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n" +
            "<AUTOSAR xmlns=\"" + AsrNs + "\"><AR-PACKAGES><AR-PACKAGE><SHORT-NAME>AutosarConfigurator</SHORT-NAME><ELEMENTS>" +
            "<ECUC-MODULE-CONFIGURATION-VALUES><SHORT-NAME>" + module + "</SHORT-NAME><DEFINITION-REF DEST=\"ECUC-MODULE-DEF\">/AUTOSAR/EcucDefs/" + module + "</DEFINITION-REF>" +
            "<IMPLEMENTATION-CONFIG-VARIANT>" + variant + "</IMPLEMENTATION-CONFIG-VARIANT></ECUC-MODULE-CONFIGURATION-VALUES>" +
            "</ELEMENTS></AR-PACKAGE></AR-PACKAGES></AUTOSAR>";
        File.WriteAllText(path, xml, Encoding.UTF8);
    }

    private static string Sanitize(string value)
    {
        if (value == null) value = "Item";
        char[] chars = value.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray();
        string s = new string(chars).Trim('_'); if (string.IsNullOrEmpty(s)) s = "Item"; if (char.IsDigit(s[0])) s = "N_" + s; return s;
    }
}
