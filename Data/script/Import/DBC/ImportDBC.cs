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
            dialog.Title = "Import CAN DBC into AUTOSAR configuration";
            dialog.Filter = "CAN database (*.dbc)|*.dbc|All files (*.*)|*.*";
            dialog.Multiselect = false;
            if (dialog.ShowDialog() != DialogResult.OK) return;

            try
            {
                var dbc = ParseDbc(dialog.FileName);
                if (dbc.Messages.Count == 0)
                    throw new InvalidDataException("No BO_ messages were found in the DBC file.");

                string localNode = null;
                if (dbc.Nodes.Count > 0)
                {
                    using (var nodeDialog = new NodeDialog(dbc.Nodes))
                    {
                        if (nodeDialog.ShowDialog() == DialogResult.OK)
                            localNode = nodeDialog.SelectedNode;
                    }
                }

                string baseDir = AppContext.BaseDirectory;
                string instanceDir = (AppContext.GetData("EcucInstanceDirectory") as string ?? Path.Combine(baseDir, "Data", "instance"));
                string reportDir = Path.Combine(baseDir, "Data", "imports");
                Directory.CreateDirectory(instanceDir);
                Directory.CreateDirectory(reportDir);

                string token = "DBC_" + Sanitize(Path.GetFileNameWithoutExtension(dialog.FileName)) + "_";
                string ecucFile = Path.Combine(instanceDir, "EcuC_Template.arxml");
                string comFile = Path.Combine(instanceDir, "Com_Template.arxml");
                string canIfFile = Path.Combine(instanceDir, "CanIf_Template.arxml");

                EnsureMinimalModuleFile(ecucFile, "EcuC", "VARIANT-POST-BUILD");
                EnsureMinimalModuleFile(comFile, "Com", "VARIANT-POST-BUILD");
                EnsureMinimalModuleFile(canIfFile, "CanIf", "VARIANT-POST-BUILD");

                var ecucDoc = Load(ecucFile);
                var comDoc = Load(comFile);
                var canIfDoc = Load(canIfFile);

                XmlElement ecucModule = GetModule(ecucDoc);
                XmlElement comModule = GetModule(comDoc);
                XmlElement canIfModule = GetModule(canIfDoc);

                XmlElement ecucConfigSet = EnsureContainer(ecucDoc, ecucModule, "EcucConfigSet", "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet");
                XmlElement pduCollection = EnsureContainer(ecucDoc, ecucConfigSet, "EcucPduCollection", "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet/EcucPduCollection");
                RemoveChildrenWithPrefix(pduCollection, token);

                XmlElement comConfig = EnsureContainer(comDoc, comModule, "ComConfig", "/AUTOSAR/EcucDefs/Com/ComConfig");
                RemoveChildrenWithPrefix(comConfig, token);

                XmlElement canIfInit = EnsureContainer(canIfDoc, canIfModule, "CanIfInitCfg", "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg");
                RemoveChildrenWithPrefix(canIfInit, token);

                // PDU IDs must be unique and without gaps, also together with earlier imports.
                HashSet<int> rxIds = UsedIds(canIfInit, "/CanIfRxPduId");
                HashSet<int> txIds = UsedIds(canIfInit, "/CanIfTxPduId");
                var report = new List<string>();
                report.Add("Message,CanIdHex,Dlc,Transmitter,Direction,Signal,StartBit,Length,Endian,Signed,Factor,Offset,Unit,Receivers,Multiplexing,ComSignalType");

                foreach (var msg in dbc.Messages)
                {
                    string pduName = token + Sanitize(msg.Name);
                    bool isTx = !string.IsNullOrEmpty(localNode) && string.Equals(msg.Transmitter, localNode, StringComparison.OrdinalIgnoreCase);
                    string direction = isTx ? "SEND" : "RECEIVE";

                    XmlElement pdu = AddContainer(ecucDoc, pduCollection, pduName, "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet/EcucPduCollection/Pdu");
                    AddNumericalParam(ecucDoc, pdu, "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet/EcucPduCollection/Pdu/PduLength", "ECUC-INTEGER-PARAM-DEF", msg.Dlc.ToString(CultureInfo.InvariantCulture));
                    string pduRef = "/AutosarConfigurator/EcuC/EcucConfigSet/EcucPduCollection/" + pduName;

                    var signalRefs = new List<string>();
                    foreach (var sig in msg.Signals)
                    {
                        string sigName = token + Sanitize(msg.Name) + "_" + Sanitize(sig.Name);
                        XmlElement cs = AddContainer(comDoc, comConfig, sigName, "/AUTOSAR/EcucDefs/Com/ComConfig/ComSignal");
                        AddNumericalParam(comDoc, cs, "/AUTOSAR/EcucDefs/Com/ComConfig/ComSignal/ComBitPosition", "ECUC-INTEGER-PARAM-DEF", sig.StartBit.ToString(CultureInfo.InvariantCulture));
                        AddNumericalParam(comDoc, cs, "/AUTOSAR/EcucDefs/Com/ComConfig/ComSignal/ComBitSize", "ECUC-INTEGER-PARAM-DEF", sig.Length.ToString(CultureInfo.InvariantCulture));
                        AddTextParam(comDoc, cs, "/AUTOSAR/EcucDefs/Com/ComConfig/ComSignal/ComSignalEndianness", "ECUC-ENUMERATION-PARAM-DEF", sig.LittleEndian ? "LITTLE_ENDIAN" : "BIG_ENDIAN");
                        string comType = ToComType(sig);
                        AddTextParam(comDoc, cs, "/AUTOSAR/EcucDefs/Com/ComConfig/ComSignal/ComSignalType", "ECUC-ENUMERATION-PARAM-DEF", comType);
                        if (comType == "UINT8_N")
                            AddNumericalParam(comDoc, cs, "/AUTOSAR/EcucDefs/Com/ComConfig/ComSignal/ComSignalLength", "ECUC-INTEGER-PARAM-DEF", ((sig.Length + 7) / 8).ToString(CultureInfo.InvariantCulture));
                        signalRefs.Add("/AutosarConfigurator/Com/ComConfig/" + sigName);

                        report.Add(Csv(msg.Name) + "," + Csv("0x" + msg.CanId.ToString("X")) + "," + msg.Dlc + "," + Csv(msg.Transmitter) + "," + direction + "," + Csv(sig.Name) + "," + sig.StartBit + "," + sig.Length + "," + (sig.LittleEndian ? "Little" : "Big") + "," + sig.Signed + "," + sig.Factor.ToString(CultureInfo.InvariantCulture) + "," + sig.Offset.ToString(CultureInfo.InvariantCulture) + "," + Csv(sig.Unit) + "," + Csv(string.Join(";", sig.Receivers)) + "," + sig.Multiplexing + "," + comType);
                    }

                    XmlElement ipdu = AddContainer(comDoc, comConfig, pduName, "/AUTOSAR/EcucDefs/Com/ComConfig/ComIPdu");
                    AddTextParam(comDoc, ipdu, "/AUTOSAR/EcucDefs/Com/ComConfig/ComIPdu/ComIPduDirection", "ECUC-ENUMERATION-PARAM-DEF", direction);
                    AddTextParam(comDoc, ipdu, "/AUTOSAR/EcucDefs/Com/ComConfig/ComIPdu/ComIPduSignalProcessing", "ECUC-ENUMERATION-PARAM-DEF", "IMMEDIATE");
                    AddTextParam(comDoc, ipdu, "/AUTOSAR/EcucDefs/Com/ComConfig/ComIPdu/ComIPduType", "ECUC-ENUMERATION-PARAM-DEF", "NORMAL");
                    AddReference(comDoc, ipdu, "/AUTOSAR/EcucDefs/Com/ComConfig/ComIPdu/ComPduIdRef", "ECUC-REFERENCE-DEF", pduRef);
                    foreach (string sr in signalRefs)
                        AddReference(comDoc, ipdu, "/AUTOSAR/EcucDefs/Com/ComConfig/ComIPdu/ComIPduSignalRef", "ECUC-REFERENCE-DEF", sr);

                    bool extended = msg.Extended || msg.CanId > 0x7FF;
                    bool fd = msg.Dlc > 8;
                    if (isTx)
                    {
                        XmlElement tx = AddContainer(canIfDoc, canIfInit, pduName, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfTxPduCfg");
                        AddNumericalParam(canIfDoc, tx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfTxPduCfg/CanIfTxPduCanId", "ECUC-INTEGER-PARAM-DEF", msg.CanId.ToString(CultureInfo.InvariantCulture));
                        AddTextParam(canIfDoc, tx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfTxPduCfg/CanIfTxPduCanIdType", "ECUC-ENUMERATION-PARAM-DEF", extended ? (fd ? "EXTENDED_FD_CAN" : "EXTENDED_CAN") : (fd ? "STANDARD_FD_CAN" : "STANDARD_CAN"));
                        AddNumericalParam(canIfDoc, tx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfTxPduCfg/CanIfTxPduId", "ECUC-INTEGER-PARAM-DEF", NextFreeId(txIds).ToString(CultureInfo.InvariantCulture));
                        AddNumericalParam(canIfDoc, tx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfTxPduCfg/CanIfTxPduReadNotifyStatus", "ECUC-BOOLEAN-PARAM-DEF", "false");
                        AddNumericalParam(canIfDoc, tx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfTxPduCfg/CanIfTxPduTruncation", "ECUC-BOOLEAN-PARAM-DEF", "true");
                        AddTextParam(canIfDoc, tx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfTxPduCfg/CanIfTxPduType", "ECUC-ENUMERATION-PARAM-DEF", "STATIC");
                        AddReference(canIfDoc, tx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfTxPduCfg/CanIfTxPduRef", "ECUC-REFERENCE-DEF", pduRef);
                    }
                    else
                    {
                        XmlElement rx = AddContainer(canIfDoc, canIfInit, pduName, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfRxPduCfg");
                        AddNumericalParam(canIfDoc, rx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfRxPduCfg/CanIfRxPduCanId", "ECUC-INTEGER-PARAM-DEF", msg.CanId.ToString(CultureInfo.InvariantCulture));
                        AddTextParam(canIfDoc, rx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfRxPduCfg/CanIfRxPduCanIdType", "ECUC-ENUMERATION-PARAM-DEF", extended ? (fd ? "EXTENDED_FD_CAN" : "EXTENDED_CAN") : (fd ? "STANDARD_FD_CAN" : "STANDARD_CAN"));
                        AddNumericalParam(canIfDoc, rx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfRxPduCfg/CanIfRxPduDataLength", "ECUC-INTEGER-PARAM-DEF", msg.Dlc.ToString(CultureInfo.InvariantCulture));
                        AddNumericalParam(canIfDoc, rx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfRxPduCfg/CanIfRxPduDataLengthCheck", "ECUC-BOOLEAN-PARAM-DEF", "true");
                        AddNumericalParam(canIfDoc, rx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfRxPduCfg/CanIfRxPduId", "ECUC-INTEGER-PARAM-DEF", NextFreeId(rxIds).ToString(CultureInfo.InvariantCulture));
                        AddNumericalParam(canIfDoc, rx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfRxPduCfg/CanIfRxPduReadData", "ECUC-BOOLEAN-PARAM-DEF", "false");
                        AddNumericalParam(canIfDoc, rx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfRxPduCfg/CanIfRxPduReadNotifyStatus", "ECUC-BOOLEAN-PARAM-DEF", "false");
                        AddReference(canIfDoc, rx, "/AUTOSAR/EcucDefs/CanIf/CanIfInitCfg/CanIfRxPduCfg/CanIfRxPduRef", "ECUC-REFERENCE-DEF", pduRef);
                    }
                }

                ecucDoc.Save(ecucFile);
                comDoc.Save(comFile);
                canIfDoc.Save(canIfFile);

                string reportFile = Path.Combine(reportDir, Sanitize(Path.GetFileNameWithoutExtension(dialog.FileName)) + "_dbc_import.csv");
                File.WriteAllLines(reportFile, report, Encoding.UTF8);

                int signalCount = dbc.Messages.Sum(m => m.Signals.Count);
                Console.WriteLine("DBC import completed: " + dbc.Messages.Count + " messages, " + signalCount + " signals.");
                Console.WriteLine("Updated EcuC, Com and CanIf instance templates. Report: " + reportFile);

                int multiplexed = dbc.Messages.Sum(m => m.Signals.Count(s => s.Multiplexing.StartsWith("m", StringComparison.Ordinal)));
                string warnings = "";
                if (multiplexed > 0)
                    warnings += "\r\n\r\nWARNING: " + multiplexed + " multiplexed signal(s) were imported as normal Com signals that share the same bits. Read them only for the matching multiplexor value, and configure IpduM before sending them. See the Multiplexing column of the report.";
                if (dbc.UnreadLines.Count > 0)
                    warnings += "\r\n\r\nWARNING: these signal lines could not be read and were skipped:\r\n" + string.Join("\r\n", dbc.UnreadLines.Take(10));
                if (warnings.Length > 0) Console.WriteLine(warnings.Trim());

                string note = string.IsNullOrEmpty(localNode)
                    ? "No local ECU node was selected/found, so messages were imported as RECEIVE."
                    : "Local ECU node: " + localNode + ". Messages transmitted by that node were imported as SEND.";
                MessageBox.Show(
                    "Imported " + dbc.Messages.Count + " message(s) and " + signalCount + " signal(s).\r\n\r\n" + note +
                    "\r\n\r\nUpdated modules: EcuC, Com, CanIf.\r\nA CSV import report was written to Data\\imports.\r\n\r\nUse Reload to refresh the configurator. Hardware-object/buffer references in CanIf must be completed for your ECU/MCAL." + warnings,
                    "DBC Import", MessageBoxButtons.OK, warnings.Length > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Console.WriteLine("DBC import failed: " + ex);
                MessageBox.Show(ex.Message, "DBC Import Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private static DbcModel ParseDbc(string path)
    {
        var model = new DbcModel();
        DbcMessage current = null;
        var rxBo = new Regex(@"^\s*BO_\s+(\d+)\s+([^\s:]+)\s*:\s*(\d+)\s+([^\s]+)", RegexOptions.Compiled);
        var rxSg = new Regex(@"^\s*SG_\s+([^\s:]+)(?:\s+(M|m\d+M?))?\s*:\s*(\d+)\|(\d+)@([01])([+-])\s*\(([-+0-9.eE]+),\s*([-+0-9.eE]+)\)\s*\[([-+0-9.eE]+)\|([-+0-9.eE]+)\]\s*""([^""]*)""\s*(.*)$", RegexOptions.Compiled);
        var rxFloat = new Regex(@"^\s*SIG_VALTYPE_\s+(\d+)\s+([^\s:]+)\s*:?\s*([12])\s*;", RegexOptions.Compiled);
        int lineNumber = 0;
        foreach (string raw in File.ReadLines(path))
        {
            lineNumber++;
            string line = raw.TrimEnd();
            Match mf = rxFloat.Match(line);
            if (mf.Success)
            {
                ulong id = ulong.Parse(mf.Groups[1].Value, CultureInfo.InvariantCulture);
                foreach (var s in model.Messages.Where(m => m.RawId == id).SelectMany(m => m.Signals).Where(s => s.Name == mf.Groups[2].Value))
                    s.FloatBits = mf.Groups[3].Value == "1" ? 32 : 64;
                continue;
            }
            if (line.TrimStart().StartsWith("BU_:", StringComparison.Ordinal))
            {
                string rest = line.Substring(line.IndexOf(':') + 1);
                foreach (string n in rest.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                    if (!model.Nodes.Contains(n)) model.Nodes.Add(n);
                continue;
            }
            Match mb = rxBo.Match(line);
            if (mb.Success)
            {
                // Vector tools collect signals without a message here; it is never sent.
                if (mb.Groups[2].Value == "VECTOR__INDEPENDENT_SIG_MSG") { current = null; continue; }
                ulong rawId = ulong.Parse(mb.Groups[1].Value, CultureInfo.InvariantCulture);
                bool ext = (rawId & 0x80000000UL) != 0 || rawId > 0x7FFUL;
                uint canId = (uint)(rawId & 0x1FFFFFFFUL);
                current = new DbcMessage {
                    RawId = rawId,
                    CanId = canId,
                    Extended = ext,
                    Name = mb.Groups[2].Value,
                    Dlc = int.Parse(mb.Groups[3].Value, CultureInfo.InvariantCulture),
                    Transmitter = mb.Groups[4].Value
                };
                model.Messages.Add(current);
                continue;
            }
            if (current == null) continue;
            Match ms = rxSg.Match(line);
            if (ms.Success)
            {
                var sig = new DbcSignal();
                sig.Name = ms.Groups[1].Value;
                sig.Multiplexing = ms.Groups[2].Value;
                sig.StartBit = int.Parse(ms.Groups[3].Value, CultureInfo.InvariantCulture);
                sig.Length = int.Parse(ms.Groups[4].Value, CultureInfo.InvariantCulture);
                sig.LittleEndian = ms.Groups[5].Value == "1";
                sig.Signed = ms.Groups[6].Value == "-";
                double.TryParse(ms.Groups[7].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out sig.Factor);
                double.TryParse(ms.Groups[8].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out sig.Offset);
                sig.Unit = ms.Groups[11].Value;
                string receivers = ms.Groups[12].Value.Trim();
                if (!string.IsNullOrEmpty(receivers))
                    sig.Receivers.AddRange(receivers.Split(new[] { ',', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));
                current.Signals.Add(sig);
            }
            else if (line.TrimStart().StartsWith("SG_ ", StringComparison.Ordinal))
                model.UnreadLines.Add("line " + lineNumber + ": " + line.Trim());
        }
        return model;
    }

    private static int NextFreeId(HashSet<int> used)
    {
        int id = 0;
        while (!used.Add(id)) id++;
        return id;
    }

    private static HashSet<int> UsedIds(XmlElement owner, string definitionSuffix)
    {
        var used = new HashSet<int>();
        int id;
        foreach (XmlNode v in owner.SelectNodes(".//*[local-name()='ECUC-NUMERICAL-PARAM-VALUE']"))
        {
            var e = (XmlElement)v;
            XmlElement definition = DirectChild(e, "DEFINITION-REF"), value = DirectChild(e, "VALUE");
            if (definition != null && value != null && definition.InnerText.Trim().EndsWith(definitionSuffix, StringComparison.Ordinal)
                && int.TryParse(value.InnerText.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
                used.Add(id);
        }
        return used;
    }

    private static string ToComType(DbcSignal sig)
    {
        if (sig.FloatBits == 32 && sig.Length == 32) return "FLOAT32";
        if (sig.FloatBits == 64 && sig.Length == 64) return "FLOAT64";
        if (sig.Length == 1 && !sig.Signed) return "BOOLEAN";
        if (sig.Length <= 8) return sig.Signed ? "SINT8" : "UINT8";
        if (sig.Length <= 16) return sig.Signed ? "SINT16" : "UINT16";
        if (sig.Length <= 32) return sig.Signed ? "SINT32" : "UINT32";
        if (sig.Length <= 64) return sig.Signed ? "SINT64" : "UINT64";
        return "UINT8_N";
    }

    private static XmlDocument Load(string path)
    {
        var d = new XmlDocument();
        d.PreserveWhitespace = false;
        d.Load(path);
        return d;
    }

    private static XmlElement GetModule(XmlDocument doc)
    {
        var n = doc.SelectSingleNode("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']") as XmlElement;
        if (n == null) throw new InvalidDataException("No ECUC-MODULE-CONFIGURATION-VALUES found in " + doc.BaseURI);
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
        list.AppendChild(c);
        return c;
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
        XmlElement v = doc.CreateElement("VALUE", AsrNs); v.InnerText = value; pv.AppendChild(v);
        list.AppendChild(pv);
    }

    private static void AddTextParam(XmlDocument doc, XmlElement container, string defPath, string dest, string value)
    {
        XmlElement list = EnsureChild(doc, container, "PARAMETER-VALUES");
        XmlElement pv = doc.CreateElement("ECUC-TEXTUAL-PARAM-VALUE", AsrNs);
        XmlElement dr = doc.CreateElement("DEFINITION-REF", AsrNs); dr.SetAttribute("DEST", dest); dr.InnerText = defPath; pv.AppendChild(dr);
        XmlElement v = doc.CreateElement("VALUE", AsrNs); v.InnerText = value; pv.AppendChild(v);
        list.AppendChild(pv);
    }

    private static void AddReference(XmlDocument doc, XmlElement container, string defPath, string dest, string valueRef)
    {
        XmlElement list = EnsureChild(doc, container, "REFERENCE-VALUES");
        XmlElement rv = doc.CreateElement("ECUC-REFERENCE-VALUE", AsrNs);
        XmlElement dr = doc.CreateElement("DEFINITION-REF", AsrNs); dr.SetAttribute("DEST", dest); dr.InnerText = defPath; rv.AppendChild(dr);
        XmlElement vr = doc.CreateElement("VALUE-REF", AsrNs); vr.SetAttribute("DEST", "ECUC-CONTAINER-VALUE"); vr.InnerText = valueRef; rv.AppendChild(vr);
        list.AppendChild(rv);
    }

    private static XmlElement EnsureChild(XmlDocument doc, XmlElement parent, string localName)
    {
        XmlElement e = DirectChild(parent, localName);
        if (e != null) return e;
        e = doc.CreateElement(localName, AsrNs);
        parent.AppendChild(e);
        return e;
    }

    private static XmlElement DirectChild(XmlElement parent, string localName)
    {
        foreach (XmlNode n in parent.ChildNodes)
        {
            var e = n as XmlElement;
            if (e != null && e.LocalName == localName) return e;
        }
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
        string s = new string(chars).Trim('_');
        if (string.IsNullOrEmpty(s)) s = "Item";
        if (char.IsDigit(s[0])) s = "N_" + s;
        return s;
    }

    private static string Csv(string value)
    {
        value = value ?? "";
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    private sealed class DbcModel
    {
        public readonly List<string> Nodes = new List<string>();
        public readonly List<DbcMessage> Messages = new List<DbcMessage>();
        public readonly List<string> UnreadLines = new List<string>();
    }

    private sealed class DbcMessage
    {
        public ulong RawId;
        public uint CanId;
        public bool Extended;
        public string Name;
        public int Dlc;
        public string Transmitter;
        public readonly List<DbcSignal> Signals = new List<DbcSignal>();
    }

    private sealed class DbcSignal
    {
        public string Name;
        public int StartBit;
        public int Length;
        public bool LittleEndian;
        public bool Signed;
        public double Factor = 1.0;
        public double Offset = 0.0;
        public string Unit = "";
        public string Multiplexing = "";
        public int FloatBits;
        public readonly List<string> Receivers = new List<string>();
    }

    private sealed class NodeDialog : Form
    {
        private readonly ComboBox combo = new ComboBox();
        public string SelectedNode { get { return combo.SelectedItem as string; } }

        public NodeDialog(IEnumerable<string> nodes)
        {
            Text = "Select Local ECU Node";
            Width = 480;
            Height = 180;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;

            var label = new Label();
            label.Left = 15; label.Top = 15; label.Width = 440; label.Height = 35;
            label.Text = "Select this ECU's DBC node. Messages transmitted by it will be TX; other messages will be RX.";
            Controls.Add(label);

            combo.Left = 15; combo.Top = 55; combo.Width = 440; combo.DropDownStyle = ComboBoxStyle.DropDownList;
            foreach (string n in nodes) combo.Items.Add(n);
            if (combo.Items.Count > 0) combo.SelectedIndex = 0;
            Controls.Add(combo);

            var ok = new Button(); ok.Text = "OK"; ok.Left = 295; ok.Top = 95; ok.Width = 75; ok.DialogResult = DialogResult.OK;
            var cancel = new Button(); cancel.Text = "Cancel"; cancel.Left = 380; cancel.Top = 95; cancel.Width = 75; cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(ok); Controls.Add(cancel);
            AcceptButton = ok; CancelButton = cancel;
        }
    }
}
