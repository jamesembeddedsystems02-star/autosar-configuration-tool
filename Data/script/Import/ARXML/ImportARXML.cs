using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        using (var dialog = new OpenFileDialog())
        {
            dialog.Title = "Import AUTOSAR ECUC ARXML (safe merge)";
            dialog.Filter = "AUTOSAR ARXML (*.arxml)|*.arxml|XML files (*.xml)|*.xml|All files (*.*)|*.*";
            dialog.Multiselect = true;
            if (dialog.ShowDialog() != DialogResult.OK) return;

            string baseDir = AppContext.BaseDirectory;
            string instanceDir = (AppContext.GetData("EcucInstanceDirectory") as string ?? Path.Combine(baseDir, "Data", "instance"));
            string stagingDir = Path.Combine(baseDir, "Data", "imports", "arxml_staging");
            Directory.CreateDirectory(instanceDir);
            Directory.CreateDirectory(stagingDir);

            var merged = new List<string>();
            var staged = new List<string>();
            var rejected = new List<string>();
            var targets = new Dictionary<string, XmlDocument>(StringComparer.OrdinalIgnoreCase);
            // Path of each imported module in its own project -> its path in this project.
            var moved = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (string source in dialog.FileNames)
            {
                try
                {
                    var sourceDoc = new XmlDocument();
                    sourceDoc.PreserveWhitespace = false;
                    sourceDoc.Load(source);
                    if (sourceDoc.DocumentElement == null || !string.Equals(sourceDoc.DocumentElement.LocalName, "AUTOSAR", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Root element is not AUTOSAR.");

                    XmlNodeList modules = sourceDoc.SelectNodes("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']");
                    if (modules == null || modules.Count == 0)
                    {
                        string dest = UniqueStagingPath(stagingDir, source);
                        File.Copy(source, dest, false);
                        staged.Add(Path.GetFileName(source) + " (no ECUC module configuration values; staged only)");
                        continue;
                    }

                    foreach (XmlNode moduleNode in modules)
                    {
                        XmlElement importedModule = moduleNode as XmlElement;
                        if (importedModule == null) continue;
                        string shortName = ChildText(importedModule, "SHORT-NAME");
                        string defRef = ChildText(importedModule, "DEFINITION-REF");
                        if (string.IsNullOrWhiteSpace(shortName) && string.IsNullOrWhiteSpace(defRef))
                            throw new InvalidDataException("Imported ECUC module is missing SHORT-NAME and DEFINITION-REF.");

                        string target = FindExistingModuleFile(instanceDir, shortName, defRef);
                        if (target == null)
                        {
                            // Unknown/unprovisioned module: do not copy it directly into Data/instance,
                            // because a new unmatched identity can make the configurator fail on reload.
                            string dest = UniqueStagingPath(stagingDir, source);
                            if (!File.Exists(dest)) File.Copy(source, dest, false);
                            staged.Add((shortName ?? defRef) + " (no pre-provisioned instance; staged safely)");
                            continue;
                        }

                        XmlDocument targetDoc;
                        if (!targets.TryGetValue(target, out targetDoc))
                        {
                            targetDoc = new XmlDocument();
                            targetDoc.PreserveWhitespace = false;
                            targetDoc.Load(target);
                            targets[target] = targetDoc;
                        }
                        XmlElement targetModule = targetDoc.SelectSingleNode("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']") as XmlElement;
                        if (targetModule == null) throw new InvalidDataException("Target file has no ECUC-MODULE-CONFIGURATION-VALUES: " + target);

                        // Preserve SHORT-NAME, UUID, DEFINITION-REF, IMPLEMENTATION-CONFIG-VARIANT and
                        // MODULE-DESCRIPTION-REF in the target. Replace only configurable payload sections.
                        ReplaceSection(targetDoc, targetModule, importedModule, "PARAMETER-VALUES");
                        ReplaceSection(targetDoc, targetModule, importedModule, "REFERENCE-VALUES");
                        ReplaceSection(targetDoc, targetModule, importedModule, "CONTAINERS");

                        moved[AsrPath(importedModule)] = AsrPath(targetModule);
                        merged.Add((shortName ?? defRef) + " -> " + Path.GetFileName(target));
                    }
                }
                catch (Exception ex)
                {
                    rejected.Add(Path.GetFileName(source) + ": " + ex.Message);
                }
            }

            foreach (XmlDocument doc in targets.Values) MoveReferences(doc, moved);

            string backupDir = Path.Combine(baseDir, "Data", "imports", "backup", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            if (targets.Count > 0) Directory.CreateDirectory(backupDir);
            foreach (string target in targets.Keys) File.Copy(target, Path.Combine(backupDir, Path.GetFileName(target)), true);
            foreach (var target in targets) target.Value.Save(target.Key);
            List<string> dangling = FindDanglingReferences(instanceDir);

            Console.WriteLine("Safe ARXML merge: " + merged.Count + " module(s) merged, " + staged.Count + " staged, " + rejected.Count + " rejected.");
            foreach (string x in merged) Console.WriteLine("  + " + x);
            foreach (string x in staged) Console.WriteLine("  ~ " + x);
            foreach (string x in rejected) Console.WriteLine("  ! " + x);

            foreach (string x in dangling) Console.WriteLine("  ? unresolved reference " + x);

            string msg = "Merged " + merged.Count + " ECUC module(s) while preserving configurator identity keys.";
            if (staged.Count > 0) msg += "\r\n\r\nStaged safely (not auto-loaded):\r\n" + string.Join("\r\n", staged.Take(8));
            if (rejected.Count > 0) msg += "\r\n\r\nRejected:\r\n" + string.Join("\r\n", rejected.Take(8));
            if (dangling.Count > 0) msg += "\r\n\r\nWARNING: " + dangling.Count + " reference(s) point to elements that are not in this project. The Console lists all of them:\r\n" + string.Join("\r\n", dangling.Take(8));
            if (targets.Count > 0) msg += "\r\n\r\nThe replaced files were saved to:\r\n" + backupDir;
            msg += "\r\n\r\nUse Reload after reviewing the import. Unknown modules are kept under Data\\imports\\arxml_staging instead of being copied directly into Data\\instance.";
            MessageBox.Show(msg, "ARXML Import", MessageBoxButtons.OK, rejected.Count + dangling.Count == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
    }

    private static string AsrPath(XmlElement element)
    {
        string path = "";
        for (XmlElement e = element; e != null; e = e.ParentNode as XmlElement)
        {
            string name = ChildText(e, "SHORT-NAME");
            if (!string.IsNullOrEmpty(name)) path = "/" + name + path;
        }
        return path;
    }

    // Every reference inside a value, but not the DEFINITION-REF that names its type.
    private static IEnumerable<XmlElement> References(XmlDocument doc)
    {
        return doc.SelectNodes("//*[local-name()='REFERENCE-VALUES']//*[not(*) and local-name()!='DEFINITION-REF' and substring(local-name(), string-length(local-name()) - 3)='-REF']").Cast<XmlElement>();
    }

    private static void MoveReferences(XmlDocument doc, Dictionary<string, string> moved)
    {
        foreach (XmlElement reference in References(doc))
        {
            string value = reference.InnerText.Trim();
            string best = null;
            foreach (string from in moved.Keys)
                if ((value == from || value.StartsWith(from + "/", StringComparison.Ordinal)) && (best == null || from.Length > best.Length)) best = from;
            if (best != null) reference.InnerText = moved[best] + value.Substring(best.Length);
        }
    }

    // References to ECUC containers must stay inside the project; others can point to system descriptions.
    private static List<string> FindDanglingReferences(string instanceDir)
    {
        var paths = new HashSet<string>(StringComparer.Ordinal);
        var docs = new List<KeyValuePair<string, XmlDocument>>();
        foreach (string file in Directory.GetFiles(instanceDir, "*.arxml", SearchOption.TopDirectoryOnly))
        {
            var doc = new XmlDocument();
            doc.Load(file);
            docs.Add(new KeyValuePair<string, XmlDocument>(Path.GetFileName(file), doc));
            foreach (XmlElement c in doc.SelectNodes("//*[local-name()='ECUC-CONTAINER-VALUE']")) paths.Add(AsrPath(c));
        }
        return docs.SelectMany(d => References(d.Value)
            .Where(x => x.GetAttribute("DEST") == "ECUC-CONTAINER-VALUE" && x.InnerText.Trim().Length > 0 && !paths.Contains(x.InnerText.Trim()))
            .Select(x => d.Key + " -> " + x.InnerText.Trim())).Distinct().ToList();
    }

    private static string FindExistingModuleFile(string instanceDir, string shortName, string defRef)
    {
        foreach (string file in Directory.GetFiles(instanceDir, "*.arxml", SearchOption.TopDirectoryOnly))
        {
            try
            {
                var doc = new XmlDocument();
                doc.Load(file);
                XmlElement m = doc.SelectSingleNode("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']") as XmlElement;
                if (m == null) continue;
                string sn = ChildText(m, "SHORT-NAME");
                string dr = ChildText(m, "DEFINITION-REF");
                if (!string.IsNullOrWhiteSpace(defRef) && string.Equals(dr, defRef, StringComparison.Ordinal)) return file;
                if (string.IsNullOrWhiteSpace(defRef) && !string.IsNullOrWhiteSpace(shortName) && string.Equals(sn, shortName, StringComparison.Ordinal)) return file;
            }
            catch { }
        }
        return null;
    }

    private static void ReplaceSection(XmlDocument targetDoc, XmlElement targetModule, XmlElement importedModule, string localName)
    {
        XmlElement existing = DirectChild(targetModule, localName);
        XmlElement incoming = DirectChild(importedModule, localName);
        if (incoming == null) return;
        XmlNode cloned = targetDoc.ImportNode(incoming, true);
        if (existing != null) targetModule.ReplaceChild(cloned, existing);
        else targetModule.AppendChild(cloned);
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
        return e == null ? null : e.InnerText.Trim();
    }

    private static string UniqueStagingPath(string dir, string source)
    {
        string stem = Path.GetFileNameWithoutExtension(source);
        string ext = Path.GetExtension(source);
        string dest = Path.Combine(dir, stem + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmssfff") + ext);
        return dest;
    }
}
