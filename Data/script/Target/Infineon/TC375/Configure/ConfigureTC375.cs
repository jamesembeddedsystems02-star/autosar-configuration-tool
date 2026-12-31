using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

class Script
{
    private class ModuleInfo
    {
        public string Autosar = "";
        public string Classic = "";
        public string Peripheral = "";
        public string ClassName = "";
        public string Note = "";
        public override string ToString() { return Autosar + "  [" + Peripheral + "]  - " + ClassName; }
    }

    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir = AppContext.BaseDirectory;
            string targetDir = Path.Combine(baseDir, "Data", "targets", "infineon", "tc375");
            string moduleCsv = Path.Combine(targetDir, "mcal_modules.csv");
            string profilePath = Path.Combine(targetDir, "ActiveTarget.ini");
            string starterDir = Path.Combine(targetDir, "arxml", "starter");
            if (!Directory.Exists(targetDir) || !File.Exists(moduleCsv))
                throw new DirectoryNotFoundException("TC375 target pack is incomplete: " + targetDir);

            var modules = LoadModules(moduleCsv);
            var old = LoadIni(File.Exists(profilePath) ? profilePath : Path.Combine(targetDir, "TargetProfile.ini"));

            using (var form = new Form())
            {
                form.Text = "Infineon AURIX TC375 Target Configuration";
                form.Width = 900; form.Height = 820; form.StartPosition = FormStartPosition.CenterScreen;
                form.MinimizeBox = false; form.MaximizeBox = false;

                form.Controls.Add(new Label { Left = 16, Top = 18, Width = 110, Text = "Derivative:" });
                var derivative = new TextBox { Left = 130, Top = 14, Width = 330, Text = Get(old, "Derivative", Get(old, "DefaultDerivative", "SAK-TC375TP-96F300W-AA")) };
                form.Controls.Add(derivative);
                form.Controls.Add(new Label { Left = 480, Top = 18, Width = 80, Text = "Compiler:" });
                var compiler = new ComboBox { Left = 560, Top = 14, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
                compiler.Items.Add("TASKING_AURIX_DEVELOPMENT_STUDIO"); compiler.Items.Add("GCC_TRICORE_EXTERNAL");
                compiler.SelectedIndex = Get(old, "Compiler", "").IndexOf("GCC", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0;
                form.Controls.Add(compiler);

                form.Controls.Add(new Label { Left = 16, Top = 54, Width = 110, Text = "iLLD root:" });
                var illd = new TextBox { Left = 130, Top = 50, Width = 730, Text = Get(old, "IlldRoot", "External\\Infineon\\iLLD") };
                form.Controls.Add(illd);
                form.Controls.Add(new Label { Left = 16, Top = 86, Width = 110, Text = "MC-ISAR root:" });
                var mcal = new TextBox { Left = 130, Top = 82, Width = 730, Text = Get(old, "VendorMcalRoot", "External\\Infineon\\MC-ISAR") };
                form.Controls.Add(mcal);

                form.Controls.Add(new Label { Left = 16, Top = 120, Width = 600, Text = "TC375 AUTOSAR modules (module -> peripheral mapping):" });
                var checkedList = new CheckedListBox { Left = 16, Top = 144, Width = 844, Height = 350, CheckOnClick = true, HorizontalScrollbar = true };
                foreach (var mi in modules) checkedList.Items.Add(mi, false);
                form.Controls.Add(checkedList);

                form.Controls.Add(new Label { Left = 16, Top = 510, Width = 844, Text = "TC375 Lite Kit CAN0 Node 0: TX=P20.8, RX=P20.7, TLE9251 STB=P20.6 (LOW=normal)" });
                form.Controls.Add(new Label { Left = 16, Top = 542, Width = 90, Text = "Baudrate:" });
                var canBaud = new TextBox { Left = 105, Top = 538, Width = 120, Text = Get(old, "CanBaudrate", "500000") };
                form.Controls.Add(canBaud);
                form.Controls.Add(new Label { Left = 245, Top = 542, Width = 75, Text = "Tx CAN ID:" });
                var canTxId = new TextBox { Left = 320, Top = 538, Width = 110, Text = Get(old, "CanTxId", "0x123U") };
                form.Controls.Add(canTxId);
                form.Controls.Add(new Label { Left = 450, Top = 542, Width = 82, Text = "Period ms:" });
                var canPeriod = new TextBox { Left = 532, Top = 538, Width = 90, Text = Get(old, "CanTxPeriodMs", "500") };
                form.Controls.Add(canPeriod);
                form.Controls.Add(new Label { Left = 642, Top = 542, Width = 40, Text = "DLC:" });
                var canDlc = new TextBox { Left = 682, Top = 538, Width = 60, Text = Get(old, "CanTxDlc", "8") };
                form.Controls.Add(canDlc);

                var defaults = new Button { Left = 16, Top = 625, Width = 130, Text = "Core defaults" };
                var all = new Button { Left = 156, Top = 625, Width = 110, Text = "Select all" };
                var clear = new Button { Left = 276, Top = 625, Width = 90, Text = "Clear" };
                var activate = new CheckBox { Left = 390, Top = 629, Width = 245, Checked = true, Text = "Activate TC375 starter ARXML" };
                var save = new Button { Left = 650, Top = 625, Width = 100, Text = "Save" };
                var cancel = new Button { Left = 760, Top = 625, Width = 100, Text = "Cancel" };
                form.Controls.Add(defaults); form.Controls.Add(all); form.Controls.Add(clear); form.Controls.Add(activate); form.Controls.Add(save); form.Controls.Add(cancel);

                var selected = new HashSet<string>(Split(Get(old, "Modules", "")), StringComparer.OrdinalIgnoreCase);
                if (selected.Count == 0)
                    foreach (var mi in modules.Where(x => x.ClassName.Equals("core", StringComparison.OrdinalIgnoreCase) || x.ClassName.Equals("support", StringComparison.OrdinalIgnoreCase) && x.Autosar.Equals("Crc", StringComparison.OrdinalIgnoreCase))) selected.Add(mi.Autosar);
                for (int i = 0; i < checkedList.Items.Count; i++) if (selected.Contains(((ModuleInfo)checkedList.Items[i]).Autosar)) checkedList.SetItemChecked(i, true);

                Action chooseDefaults = () =>
                {
                    for (int i = 0; i < checkedList.Items.Count; i++)
                    {
                        var mi = (ModuleInfo)checkedList.Items[i];
                        checkedList.SetItemChecked(i, mi.ClassName.Equals("core", StringComparison.OrdinalIgnoreCase) || mi.Autosar.Equals("Crc", StringComparison.OrdinalIgnoreCase));
                    }
                };
                defaults.Click += (s,e) => chooseDefaults();
                all.Click += (s,e) => { for (int i=0;i<checkedList.Items.Count;i++) checkedList.SetItemChecked(i,true); };
                clear.Click += (s,e) => { for (int i=0;i<checkedList.Items.Count;i++) checkedList.SetItemChecked(i,false); };
                cancel.Click += (s,e) => { form.DialogResult = DialogResult.Cancel; form.Close(); };
                save.Click += (s,e) =>
                {
                    var chosen = new List<ModuleInfo>(); foreach (object item in checkedList.CheckedItems) chosen.Add((ModuleInfo)item);
                    if (chosen.Count == 0) { MessageBox.Show("Select at least one module.", "TC375", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    uint canId, baud, period, dlc;
                    try
                    {
                        canId = ParseUInt(canTxId.Text); baud = ParseUInt(canBaud.Text); period = ParseUInt(canPeriod.Text); dlc = ParseUInt(canDlc.Text);
                    }
                    catch { MessageBox.Show("CAN values must be numeric. Hex CAN IDs such as 0x123U are supported.", "TC375 CAN", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (canId > 0x7FFU) { MessageBox.Show("Tx CAN ID must be an 11-bit standard identifier (0x000..0x7FF).", "TC375 CAN", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (baud < 10000U || baud > 1000000U) { MessageBox.Show("CAN baudrate must be 10000..1000000 bit/s.", "TC375 CAN", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (period < 1U || period > 60000U) { MessageBox.Show("Periodic Tx period must be 1..60000 ms.", "TC375 CAN", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    if (dlc < 1U || dlc > 8U) { MessageBox.Show("Classical CAN DLC must be 1..8.", "TC375 CAN", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    Directory.CreateDirectory(targetDir);
                    var sb = new StringBuilder();
                    sb.AppendLine("# Active Infineon AURIX TC375 target - generated by AUTOSAR Configurator V2.0.2");
                    sb.AppendLine("TargetFamily=AURIX_TC3XX"); sb.AppendLine("Device=TC375"); sb.AppendLine("Derivative=" + derivative.Text.Trim());
                    sb.AppendLine("Package=LQFP176"); sb.AppendLine("CoreArchitecture=TriCore"); sb.AppendLine("CpuCores=3"); sb.AppendLine("NominalCpuMHz=300");
                    sb.AppendLine("AutosarDefinitionSet=AUTOSAR_4.4_included_BSWMD"); sb.AppendLine("Compiler=" + compiler.SelectedItem.ToString());
                    sb.AppendLine("IlldRoot=" + illd.Text.Trim()); sb.AppendLine("VendorMcalRoot=" + mcal.Text.Trim());
                    sb.AppendLine("Board=KIT_A2G_TC375_LITE");
                    sb.AppendLine("CanController=0"); sb.AppendLine("CanNode=0");
                    sb.AppendLine("CanBaudrate=" + baud.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("CanTxId=0x" + canId.ToString("X", CultureInfo.InvariantCulture) + "U");
                    sb.AppendLine("CanTxPeriodMs=" + period.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("CanTxDlc=" + dlc.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("CanTxPin=IfxCan_TXD00_P20_8_OUT"); sb.AppendLine("CanRxPin=IfxCan_RXD00B_P20_7_IN");
                    sb.AppendLine("CanStbPort=MODULE_P20"); sb.AppendLine("CanStbPin=6");
                    sb.AppendLine("Modules=" + string.Join(",", chosen.Select(x => x.Autosar).ToArray()));
                    sb.AppendLine("ClassicTokens=" + string.Join(",", chosen.Select(x => x.Classic).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()));
                    sb.AppendLine("ClassicBoard=tc375_mcal_adapter");
                    sb.AppendLine("ClassicBoardDirectory=Data\\targets\\infineon\\tc375\\classic-platform\\boards\\tc375_mcal_adapter");
                    sb.AppendLine("OutputDirectory=Generated\\TC375");
                    File.WriteAllText(profilePath, sb.ToString(), new UTF8Encoding(false));

                    WriteClassicProfile(baseDir, chosen, compiler.SelectedItem.ToString());
                    int activated = 0; string backup = "";
                    if (activate.Checked) activated = ActivateStarters(baseDir, targetDir, starterDir, chosen, out backup);
                    WriteSelectionReport(targetDir, chosen, derivative.Text.Trim(), compiler.SelectedItem.ToString(), activated, backup);
                    form.DialogResult = DialogResult.OK; form.Close();
                };

                if (form.ShowDialog() == DialogResult.OK)
                {
                    MessageBox.Show("TC375 target profile saved.\r\n\r\nThe Classic Platform active project now points to the synthetic tc375_mcal_adapter board.\r\n\r\nIf starter ARXML was activated, restart the configurator before editing modules.\r\nThen use Script -> Generate -> Infineon -> TC375 -> McalAdapter.", "TC375 Target", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("TC375 target configuration failed: " + ex);
            MessageBox.Show(ex.Message, "TC375 Target Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static int ActivateStarters(string baseDir, string targetDir, string starterDir, List<ModuleInfo> chosen, out string backupDir)
    {
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        backupDir = Path.Combine(targetDir, "backups", stamp); Directory.CreateDirectory(Path.Combine(backupDir, "instance")); Directory.CreateDirectory(Path.Combine(backupDir, "template"));
        int count=0;
        foreach (var mi in chosen)
        {
            string src=Path.Combine(starterDir, mi.Autosar + "_TC375_Starter.arxml"); if (!File.Exists(src)) continue;
            foreach (string kind in new[]{"instance","template"})
            {
                string dst=Path.Combine((kind=="instance" ? AppContext.GetData("EcucInstanceDirectory") as string : null) ?? Path.Combine(baseDir,"Data",kind),mi.Autosar+"_Template.arxml"); if (!File.Exists(dst)) continue;
                File.Copy(dst, Path.Combine(backupDir,kind,Path.GetFileName(dst)), true); File.Copy(src,dst,true);
            }
            count++;
        }
        return count;
    }

    private static void WriteClassicProfile(string baseDir, List<ModuleInfo> chosen, string compiler)
    {
        string dataDir=Path.Combine(baseDir,"Data","projects","classic-platform"); Directory.CreateDirectory(dataDir);
        var tokens=chosen.Select(x=>x.Classic).Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (!tokens.Contains("KERNEL",StringComparer.OrdinalIgnoreCase)) tokens.Insert(0,"KERNEL");
        var sb=new StringBuilder(); sb.AppendLine("# Classic Platform profile generated by TC375 target configurator"); sb.AppendLine("ProjectRoot=Projects\\classic-platform-master");
        sb.AppendLine("Board=tc375_mcal_adapter"); sb.AppendLine("BoardDirectory=Data\\targets\\infineon\\tc375\\classic-platform\\boards\\tc375_mcal_adapter");
        sb.AppendLine("Architecture=aurix"); sb.AppendLine("ArchitectureFamily=tricore"); sb.AppendLine("Compiler="+(compiler.IndexOf("GCC",StringComparison.OrdinalIgnoreCase)>=0?"gcc":"tasking")); sb.AppendLine("SelectCore=0");
        sb.AppendLine("Modules="+string.Join(",",tokens.ToArray())); sb.AppendLine("OutputDirectory=Generated\\ClassicPlatform\\tc375_mcal_adapter");
        File.WriteAllText(Path.Combine(dataDir,"ActiveProject.ini"),sb.ToString(),new UTF8Encoding(false));
    }

    private static void WriteSelectionReport(string targetDir,List<ModuleInfo> chosen,string derivative,string compiler,int activated,string backup)
    {
        var sb=new StringBuilder(); sb.AppendLine("AURIX TC375 target selection"); sb.AppendLine("Generated: "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")); sb.AppendLine("Derivative: "+derivative); sb.AppendLine("Compiler: "+compiler); sb.AppendLine("Activated starter ARXML modules: "+activated); sb.AppendLine("Backup: "+backup); sb.AppendLine();
        foreach(var m in chosen) sb.AppendLine(m.Autosar+" -> "+m.Peripheral+" -> Classic token "+m.Classic+" | "+m.Note);
        File.WriteAllText(Path.Combine(targetDir,"ActiveTargetReport.txt"),sb.ToString(),new UTF8Encoding(false));
    }

    private static List<ModuleInfo> LoadModules(string path)
    {
        var list=new List<ModuleInfo>(); bool first=true; foreach(string raw in File.ReadAllLines(path)) { if(first){first=false;continue;} string[] p=ParseCsv(raw); if(p.Length<5) continue; list.Add(new ModuleInfo{Autosar=p[0],Classic=p[1],Peripheral=p[2],ClassName=p[3],Note=p[4]}); } return list;
    }
    private static string[] ParseCsv(string line) { var r=new List<string>(); var sb=new StringBuilder(); bool q=false; for(int i=0;i<line.Length;i++){char c=line[i]; if(c=='"'){ if(q && i+1<line.Length && line[i+1]=='"'){sb.Append('"');i++;} else q=!q;} else if(c==','&&!q){r.Add(sb.ToString());sb.Length=0;} else sb.Append(c);} r.Add(sb.ToString()); return r.ToArray(); }
    private static Dictionary<string,string> LoadIni(string path){var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase); if(!File.Exists(path))return d; foreach(string raw in File.ReadAllLines(path)){string line=raw.Trim();if(line.Length==0||line.StartsWith("#")||line.StartsWith(";"))continue;int eq=line.IndexOf('=');if(eq>0)d[line.Substring(0,eq).Trim()]=line.Substring(eq+1).Trim();}return d;}
    private static string Get(Dictionary<string,string>d,string k,string f){string v;return d.TryGetValue(k,out v)?v:f;}
    private static uint ParseUInt(string text){string s=(text??"").Trim();while(s.EndsWith("U",StringComparison.OrdinalIgnoreCase)||s.EndsWith("L",StringComparison.OrdinalIgnoreCase))s=s.Substring(0,s.Length-1).Trim();if(s.StartsWith("0x",StringComparison.OrdinalIgnoreCase))return UInt32.Parse(s.Substring(2),NumberStyles.HexNumber,CultureInfo.InvariantCulture);return UInt32.Parse(s,NumberStyles.Integer,CultureInfo.InvariantCulture);}
    private static IEnumerable<string> Split(string s){return (s??"").Split(new[]{',',';',' '},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim());}
}
