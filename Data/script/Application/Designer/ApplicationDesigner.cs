using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Windows.Forms;
using System.Drawing;

class Script
{
    private class GridSpec
    {
        public string Title;
        public string Section;
        public string Item;
        public string[] Attributes;
        public Dictionary<string,string[]> Choices = new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase);
    }

    private class GridBinding
    {
        public GridSpec Spec;
        public DataGridView Grid;
    }

    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string root = AppContext.BaseDirectory;
            string appDir = Path.Combine(root, "Data", "application");
            string modelPath = Path.Combine(appDir, "ActiveApplication.xml");
            string example = Path.Combine(appDir, "templates", "ApplicationProject.example.xml");
            Directory.CreateDirectory(appDir);
            if (!File.Exists(modelPath))
            {
                if (File.Exists(example)) File.Copy(example, modelPath, true);
                else File.WriteAllText(modelPath, "<?xml version=\"1.0\"?><ApplicationProject Name=\"NewApplication\" AutosarRelease=\"R24-11\" PackageRoot=\"/Application\" Target=\"Infineon_AURIX_TC375\" />", new UTF8Encoding(false));
            }

            XmlDocument doc = new XmlDocument();
            doc.Load(modelPath);
            XmlElement project = doc.DocumentElement;
            if (project == null || project.Name != "ApplicationProject") throw new InvalidDataException("ActiveApplication.xml does not contain an ApplicationProject root element.");

            using (Form form = new Form())
            {
                form.Text = "AUTOSAR Application Designer - SWC / Interface / RTE Model";
                form.Width = 1240;
                form.Height = 800;
                form.StartPosition = FormStartPosition.CenterScreen;
                form.MinimizeBox = false;
                form.MaximizeBox = true;

                Panel projectBar = new Panel { Dock = DockStyle.Top, Height = 74 };
                Label nameL = new Label { Left = 10, Top = 10, Width = 90, Text = "Project:" };
                TextBox nameT = new TextBox { Left = 100, Top = 7, Width = 220, Text = Attr(project, "Name", "NewApplication") };
                Label relL = new Label { Left = 340, Top = 10, Width = 100, Text = "AUTOSAR:" };
                ComboBox relT = new ComboBox { Left = 435, Top = 7, Width = 120, DropDownStyle = ComboBoxStyle.DropDown };
                relT.Items.AddRange(new object[] { "R24-11", "R23-11", "R22-11", "4.4.0", "4.3.1", "4.2.2" }); relT.Text = Attr(project, "AutosarRelease", "R24-11");
                Label pkgL = new Label { Left = 575, Top = 10, Width = 90, Text = "Package:" };
                TextBox pkgT = new TextBox { Left = 660, Top = 7, Width = 190, Text = Attr(project, "PackageRoot", "/Application") };
                Label tgtL = new Label { Left = 870, Top = 10, Width = 70, Text = "Target:" };
                ComboBox tgtT = new ComboBox { Left = 935, Top = 7, Width = 270, DropDownStyle = ComboBoxStyle.DropDown };
                tgtT.Items.AddRange(new object[] { "Infineon_AURIX_TC375", "Generic_AUTOSAR_Classic" }); tgtT.Text = Attr(project, "Target", "Infineon_AURIX_TC375");
                Label hint = new Label { Left = 10, Top = 42, Width = 1180, Height = 25, Text = "Model application data types, interfaces, SWCs, ports, runnables/events, compositions/connectors, ECU/core/task mappings and COM signal mappings. Delete selected rows with the Delete key." };
                projectBar.Controls.AddRange(new Control[] { nameL, nameT, relL, relT, pkgL, pkgT, tgtL, tgtT, hint });

                TabControl tabs = new TabControl { Dock = DockStyle.Fill };
                var bindings = new List<GridBinding>();
                foreach (GridSpec spec in Specs())
                {
                    TabPage page = new TabPage(spec.Title);
                    DataGridView grid = BuildGrid(spec);
                    grid.Dock = DockStyle.Fill;
                    page.Controls.Add(grid);
                    tabs.TabPages.Add(page);
                    LoadGrid(doc, spec, grid);
                    bindings.Add(new GridBinding { Spec = spec, Grid = grid });
                }

                Panel buttons = new Panel { Dock = DockStyle.Bottom, Height = 52 };
                Button save = new Button { Left = 10, Top = 10, Width = 120, Text = "Save Model" };
                Button validate = new Button { Left = 140, Top = 10, Width = 120, Text = "Validate" };
                Button reload = new Button { Left = 270, Top = 10, Width = 120, Text = "Reload" };
                Button close = new Button { Left = 1085, Top = 10, Width = 120, Text = "Close" };
                Label status = new Label { Left = 410, Top = 14, Width = 650, Height = 28, Text = "Model: " + modelPath };
                buttons.Controls.AddRange(new Control[] { save, validate, reload, close, status });

                Action persist = () =>
                {
                    XmlDocument outDoc = new XmlDocument();
                    XmlDeclaration dec = outDoc.CreateXmlDeclaration("1.0", "utf-8", null); outDoc.AppendChild(dec);
                    XmlElement r = outDoc.CreateElement("ApplicationProject"); outDoc.AppendChild(r);
                    r.SetAttribute("Name", nameT.Text.Trim());
                    r.SetAttribute("AutosarRelease", relT.Text.Trim());
                    r.SetAttribute("PackageRoot", pkgT.Text.Trim());
                    r.SetAttribute("Target", tgtT.Text.Trim());
                    foreach (GridBinding b in bindings) SaveGrid(outDoc, r, b.Spec, b.Grid);
                    string[] issues = Validate(outDoc).ToArray();
                    Directory.CreateDirectory(Path.GetDirectoryName(modelPath));
                    outDoc.Save(modelPath);
                    status.Text = issues.Length == 0 ? "Saved. Validation PASS." : "Saved with " + issues.Length + " validation issue(s).";
                    if (issues.Length > 0)
                    {
                        File.WriteAllLines(Path.Combine(appDir, "ApplicationValidation.txt"), issues, new UTF8Encoding(false));
                        MessageBox.Show(string.Join("\r\n", issues.Take(25).ToArray()) + (issues.Length > 25 ? "\r\n..." : ""), "Application Model Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    else
                    {
                        File.WriteAllText(Path.Combine(appDir, "ApplicationValidation.txt"), "PASS", new UTF8Encoding(false));
                        MessageBox.Show("Application model saved and validated successfully.\r\n\r\nNext: Script → Generate → Application → ARXML, then Generate → Application → Code.", "AUTOSAR Application Designer", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                };

                save.Click += (s,e) => persist();
                validate.Click += (s,e) =>
                {
                    XmlDocument temp = new XmlDocument(); XmlElement r = temp.CreateElement("ApplicationProject"); temp.AppendChild(r);
                    r.SetAttribute("Name", nameT.Text.Trim()); r.SetAttribute("AutosarRelease", relT.Text.Trim()); r.SetAttribute("PackageRoot", pkgT.Text.Trim()); r.SetAttribute("Target", tgtT.Text.Trim());
                    foreach (GridBinding b in bindings) SaveGrid(temp, r, b.Spec, b.Grid);
                    var issues = Validate(temp).ToList();
                    if (issues.Count == 0) MessageBox.Show("Validation PASS", "AUTOSAR Application Designer", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    else MessageBox.Show(string.Join("\r\n", issues.Take(30).ToArray()), "Validation - " + issues.Count + " issue(s)", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                };
                reload.Click += (s,e) => { form.DialogResult = DialogResult.Retry; form.Close(); };
                close.Click += (s,e) => form.Close();

                form.Controls.Add(tabs); form.Controls.Add(buttons); form.Controls.Add(projectBar);
                DialogResult dr = form.ShowDialog();
                if (dr == DialogResult.Retry) ScriptRun(bswmdManager, instanceManager);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Application Designer failed: " + ex);
            MessageBox.Show(ex.Message, "Application Designer Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static IEnumerable<GridSpec> Specs()
    {
        yield return Spec("Data Types", "DataTypes", "DataType", new[]{"Name","CType","BitSize","Unit","InitValue"}, "CType", new[]{"boolean","uint8","sint8","uint16","sint16","uint32","sint32","uint64","sint64","float32","float64"});
        yield return Spec("Interfaces", "Interfaces", "Interface", new[]{"Name","Kind"}, "Kind", new[]{"SenderReceiver","ClientServer"});
        yield return Spec("Data / Arguments", "Elements", "Element", new[]{"Interface","Operation","Name","Type","Direction"}, "Direction", new[]{"","IN","OUT","INOUT"});
        yield return Spec("SW Components", "Components", "Swc", new[]{"Name","Kind"}, "Kind", new[]{"Application","SensorActuator","Service","ComplexDeviceDriver","NvBlock","Parameter"});
        yield return Spec("Ports", "Ports", "Port", new[]{"Swc","Name","Direction","Interface"}, "Direction", new[]{"P","R","PR"});
        yield return Spec("Runnables", "Runnables", "Runnable", new[]{"Swc","Name","Symbol","MinIntervalMs","Concurrent"}, "Concurrent", new[]{"false","true"});
        yield return Spec("Events", "Events", "Event", new[]{"Swc","Type","Runnable","PeriodMs","Port","ElementOrOperation"}, "Type", new[]{"Timing","Init","DataReceived","OperationInvoked","ModeSwitch","Background"});
        yield return Spec("Data Access", "Accesses", "Access", new[]{"Swc","Runnable","Port","Element","Kind"}, "Kind", new[]{"READ","WRITE","READWRITE"});
        yield return Spec("Compositions", "Compositions", "Composition", new[]{"Name"}, null, null);
        yield return Spec("SWC Instances", "Prototypes", "Prototype", new[]{"Composition","InstanceName","SwcType"}, null, null);
        yield return Spec("Connectors", "Connectors", "Connector", new[]{"Composition","Name","ProviderInstance","ProviderPort","RequesterInstance","RequesterPort"}, null, null);
        yield return Spec("ECU / OS Mapping", "Mappings", "Mapping", new[]{"Composition","InstanceName","SwcType","Ecu","Core","OsTask","Priority"}, "Core", new[]{"","0","1","2"});
        yield return Spec("COM Mapping", "ComMappings", "ComMapping", new[]{"Swc","Port","Element","ComSignal","ComIPdu","Direction"}, "Direction", new[]{"RX","TX"});
    }

    private static GridSpec Spec(string title, string section, string item, string[] attrs, string choiceAttr, string[] choiceValues)
    {
        GridSpec s = new GridSpec { Title = title, Section = section, Item = item, Attributes = attrs };
        if (!string.IsNullOrWhiteSpace(choiceAttr) && choiceValues != null) s.Choices[choiceAttr] = choiceValues;
        return s;
    }

    private static DataGridView BuildGrid(GridSpec spec)
    {
        DataGridView g = new DataGridView();
        g.AllowUserToAddRows = true; g.AllowUserToDeleteRows = true; g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect; g.MultiSelect = true; g.RowHeadersWidth = 45; g.DataError += (sender, e) => { e.ThrowException = false; };
        foreach (string a in spec.Attributes)
        {
            string[] choices;
            if (spec.Choices.TryGetValue(a, out choices))
            {
                DataGridViewComboBoxColumn c = new DataGridViewComboBoxColumn { Name = a, HeaderText = a, FlatStyle = FlatStyle.Flat };
                foreach (string v in choices) c.Items.Add(v);
                g.Columns.Add(c);
            }
            else g.Columns.Add(new DataGridViewTextBoxColumn { Name = a, HeaderText = a });
        }
        return g;
    }

    private static void LoadGrid(XmlDocument doc, GridSpec spec, DataGridView grid)
    {
        XmlNodeList nodes = doc.SelectNodes("/ApplicationProject/" + spec.Section + "/" + spec.Item);
        foreach (XmlElement el in nodes)
        {
            int idx = grid.Rows.Add();
            for (int i=0;i<spec.Attributes.Length;i++) grid.Rows[idx].Cells[i].Value = el.GetAttribute(spec.Attributes[i]);
        }
    }

    private static void SaveGrid(XmlDocument doc, XmlElement root, GridSpec spec, DataGridView grid)
    {
        XmlElement section = doc.CreateElement(spec.Section); root.AppendChild(section);
        foreach (DataGridViewRow row in grid.Rows)
        {
            if (row.IsNewRow) continue;
            bool any = false; for (int i=0;i<spec.Attributes.Length;i++) if (!string.IsNullOrWhiteSpace(Cell(row,i))) { any=true; break; }
            if (!any) continue;
            XmlElement el = doc.CreateElement(spec.Item); section.AppendChild(el);
            for (int i=0;i<spec.Attributes.Length;i++) el.SetAttribute(spec.Attributes[i], Cell(row,i));
        }
    }

    private static IEnumerable<string> Validate(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        if (root == null) { yield return "Application project root is missing."; yield break; }
        if (string.IsNullOrWhiteSpace(root.GetAttribute("Name"))) yield return "Project Name is required.";

        var types = Set(doc, "/ApplicationProject/DataTypes/DataType", "Name");
        foreach (string b in new[]{"boolean","uint8","sint8","uint16","sint16","uint32","sint32","uint64","sint64","float32","float64"}) types.Add(b);
        var interfaces = Set(doc, "/ApplicationProject/Interfaces/Interface", "Name");
        var swcs = Set(doc, "/ApplicationProject/Components/Swc", "Name");
        var comps = Set(doc, "/ApplicationProject/Compositions/Composition", "Name");

        foreach (string issue in Duplicates(doc, "/ApplicationProject/DataTypes/DataType", "Name", "data type")) yield return issue;
        foreach (string issue in Duplicates(doc, "/ApplicationProject/Interfaces/Interface", "Name", "interface")) yield return issue;
        foreach (string issue in Duplicates(doc, "/ApplicationProject/Components/Swc", "Name", "SWC")) yield return issue;
        foreach (string issue in Duplicates(doc, "/ApplicationProject/Compositions/Composition", "Name", "composition")) yield return issue;

        foreach (XmlElement e in doc.SelectNodes("/ApplicationProject/Elements/Element"))
        {
            if (!interfaces.Contains(e.GetAttribute("Interface"))) yield return "Element " + e.GetAttribute("Name") + " references unknown interface " + e.GetAttribute("Interface") + ".";
            if (!types.Contains(e.GetAttribute("Type"))) yield return "Element/argument " + e.GetAttribute("Name") + " references unknown type " + e.GetAttribute("Type") + ".";
        }
        foreach (XmlElement p in doc.SelectNodes("/ApplicationProject/Ports/Port"))
        {
            if (!swcs.Contains(p.GetAttribute("Swc"))) yield return "Port " + p.GetAttribute("Name") + " references unknown SWC " + p.GetAttribute("Swc") + ".";
            if (!interfaces.Contains(p.GetAttribute("Interface"))) yield return "Port " + p.GetAttribute("Name") + " references unknown interface " + p.GetAttribute("Interface") + ".";
        }
        foreach (XmlElement r in doc.SelectNodes("/ApplicationProject/Runnables/Runnable")) if (!swcs.Contains(r.GetAttribute("Swc"))) yield return "Runnable " + r.GetAttribute("Name") + " references unknown SWC.";
        foreach (XmlElement ev in doc.SelectNodes("/ApplicationProject/Events/Event"))
        {
            string swc=ev.GetAttribute("Swc"), run=ev.GetAttribute("Runnable");
            if (!Exists(doc, "/ApplicationProject/Runnables/Runnable", "Swc", swc, "Name", run)) yield return "Event for " + swc + " references unknown runnable " + run + ".";
            if (ev.GetAttribute("Type").Equals("Timing",StringComparison.OrdinalIgnoreCase)) { double d; if (!double.TryParse(ev.GetAttribute("PeriodMs"), out d) || d <= 0) yield return "Timing event for " + run + " needs PeriodMs > 0."; }
        }
        foreach (XmlElement pr in doc.SelectNodes("/ApplicationProject/Prototypes/Prototype"))
        {
            if (!comps.Contains(pr.GetAttribute("Composition"))) yield return "Prototype " + pr.GetAttribute("InstanceName") + " references unknown composition.";
            if (!swcs.Contains(pr.GetAttribute("SwcType"))) yield return "Prototype " + pr.GetAttribute("InstanceName") + " references unknown SWC type " + pr.GetAttribute("SwcType") + ".";
        }
        foreach (XmlElement m in doc.SelectNodes("/ApplicationProject/Mappings/Mapping"))
        {
            int core; if (!int.TryParse(m.GetAttribute("Core"), out core) || core < 0 || core > 2) yield return "Mapping " + m.GetAttribute("InstanceName") + " has invalid TC375 core; expected 0, 1 or 2.";
        }
    }

    private static HashSet<string> Set(XmlDocument d,string xpath,string attr)
    {
        var s=new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach(XmlElement e in d.SelectNodes(xpath)) if(!string.IsNullOrWhiteSpace(e.GetAttribute(attr))) s.Add(e.GetAttribute(attr)); return s;
    }
    private static IEnumerable<string> Duplicates(XmlDocument d,string xpath,string attr,string label)
    {
        var s=new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach(XmlElement e in d.SelectNodes(xpath)){string v=e.GetAttribute(attr); if(string.IsNullOrWhiteSpace(v)) continue; if(!s.Add(v)) yield return "Duplicate " + label + " name: " + v;}
    }
    private static bool Exists(XmlDocument d,string xpath,string a1,string v1,string a2,string v2){foreach(XmlElement e in d.SelectNodes(xpath)) if(e.GetAttribute(a1).Equals(v1,StringComparison.OrdinalIgnoreCase)&&e.GetAttribute(a2).Equals(v2,StringComparison.OrdinalIgnoreCase)) return true; return false;}
    private static string Attr(XmlElement e,string n,string f){string v=e.GetAttribute(n); return string.IsNullOrWhiteSpace(v)?f:v;}
    private static string Cell(DataGridViewRow r,int i){object v=r.Cells[i].Value; return v==null?"":v.ToString().Trim();}
}
