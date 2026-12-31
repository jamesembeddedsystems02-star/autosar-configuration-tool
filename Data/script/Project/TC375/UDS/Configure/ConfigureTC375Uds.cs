using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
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
            string dir = Path.Combine(baseDir, "Data", "examples", "tc375_uds_mcmcan");
            string cfgPath = Path.Combine(dir, "UdsProjectConfig.ini");
            if (!File.Exists(cfgPath)) throw new FileNotFoundException("UDS example configuration not found", cfgPath);
            var cfg = LoadIni(cfgPath);

            using (var form = new Form())
            {
                form.Text = "TC375 UDS / MCMCAN Example Configuration";
                form.Width = 820; form.Height = 690; form.StartPosition = FormStartPosition.CenterScreen;
                form.MinimizeBox = false; form.MaximizeBox = false;

                int y = 18;
                var project = AddText(form, "Project name", Get(cfg,"ProjectName","TC375_UDS_MCMCAN"), ref y);
                var device = AddText(form, "TC375 derivative", Get(cfg,"Device","SAK-TC375TP-96F300W-AA"), ref y);
                var baud = AddText(form, "CAN nominal baud", Get(cfg,"CanNominalBaudRate","500000"), ref y);
                var phys = AddText(form, "Physical request ID", Get(cfg,"PhysicalRequestId","0x7E0"), ref y);
                var func = AddText(form, "Functional request ID", Get(cfg,"FunctionalRequestId","0x7DF"), ref y);
                var resp = AddText(form, "Response ID", Get(cfg,"ResponseId","0x7E8"), ref y);
                var bs = AddText(form, "ISO-TP block size", Get(cfg,"CanTpBlockSize","8"), ref y);
                var stmin = AddText(form, "ISO-TP STmin (ms)", Get(cfg,"CanTpSTminMs","5"), ref y);
                var p2 = AddText(form, "DCM P2 max (ms)", Get(cfg,"DcmP2ServerMaxMs","50"), ref y);
                var p2s = AddText(form, "DCM P2* max (ms)", Get(cfg,"DcmP2StarServerMaxMs","5000"), ref y);
                var max = AddText(form, "Max diagnostic payload", Get(cfg,"MaxDiagnosticPayload","1024"), ref y);
                var rxPort = AddText(form, "MCMCAN RX port", Get(cfg,"RxPort","P20.7"), ref y);
                var txPort = AddText(form, "MCMCAN TX port", Get(cfg,"TxPort","P20.8"), ref y);
                var rxSym = AddText(form, "iLLD RX pin symbol", Get(cfg,"RxIlldSymbol","IfxCan_RXD00B_P20_7_IN"), ref y);
                var txSym = AddText(form, "iLLD TX pin symbol", Get(cfg,"TxIlldSymbol","IfxCan_TXD00_P20_8_OUT"), ref y);

                var padding = new CheckBox { Left=180, Top=y+4, Width=210, Text="Enable ISO-TP padding", Checked=Get(cfg,"PaddingEnabled","true").Equals("true",StringComparison.OrdinalIgnoreCase) };
                form.Controls.Add(padding);
                var paddingByte = new TextBox { Left=520, Top=y, Width=120, Text=Get(cfg,"PaddingByte","0x55") };
                form.Controls.Add(new Label { Left=405, Top=y+4, Width=110, Text="Padding byte" });
                form.Controls.Add(paddingByte); y += 38;

                var info = new Label { Left=18, Top=y, Width=760, Height=58, Text="This profile drives the generated example project. Services/DIDs/DTCs are editable in Data\\examples\\tc375_uds_mcmcan\\*.csv. The SecurityAccess algorithm is demo-only." };
                form.Controls.Add(info); y += 68;

                var save = new Button { Left=560, Top=y, Width=100, Text="Save" };
                var cancel = new Button { Left=670, Top=y, Width=100, Text="Cancel" };
                form.Controls.Add(save); form.Controls.Add(cancel);
                cancel.Click += (s,e) => { form.DialogResult=DialogResult.Cancel; form.Close(); };
                save.Click += (s,e) =>
                {
                    try
                    {
                        ValidateCanId(phys.Text, "Physical request ID");
                        ValidateCanId(func.Text, "Functional request ID");
                        ValidateCanId(resp.Text, "Response ID");
                        ValidateInt(baud.Text, 10000, 2000000, "CAN baud rate");
                        ValidateInt(bs.Text, 0, 255, "Block size");
                        ValidateInt(stmin.Text, 0, 127, "STmin");
                        ValidateInt(max.Text, 64, 4095, "Max payload");

                        cfg["ProjectName"] = project.Text.Trim(); cfg["Device"] = device.Text.Trim();
                        cfg["CanNominalBaudRate"] = baud.Text.Trim(); cfg["PhysicalRequestId"] = phys.Text.Trim();
                        cfg["FunctionalRequestId"] = func.Text.Trim(); cfg["ResponseId"] = resp.Text.Trim();
                        cfg["CanTpBlockSize"] = bs.Text.Trim(); cfg["CanTpSTminMs"] = stmin.Text.Trim();
                        cfg["DcmP2ServerMaxMs"] = p2.Text.Trim(); cfg["DcmP2StarServerMaxMs"] = p2s.Text.Trim();
                        cfg["MaxDiagnosticPayload"] = max.Text.Trim(); cfg["RxPort"] = rxPort.Text.Trim(); cfg["TxPort"] = txPort.Text.Trim();
                        cfg["RxIlldSymbol"] = rxSym.Text.Trim(); cfg["TxIlldSymbol"] = txSym.Text.Trim();
                        cfg["PaddingEnabled"] = padding.Checked ? "true" : "false"; cfg["PaddingByte"] = paddingByte.Text.Trim();
                        SaveIni(cfgPath, cfg);
                        form.DialogResult=DialogResult.OK; form.Close();
                    }
                    catch(Exception ex) { MessageBox.Show(ex.Message,"TC375 UDS",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
                };

                if (form.ShowDialog() == DialogResult.OK)
                    MessageBox.Show("TC375 UDS example profile saved.\r\n\r\nNext: Script -> Project -> TC375 -> UDS -> Validate, then Script -> Generate -> Infineon -> TC375 -> UDS -> GenerateTC375UdsProject.", "TC375 UDS", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch(Exception ex) { MessageBox.Show(ex.ToString(),"TC375 UDS configuration",MessageBoxButtons.OK,MessageBoxIcon.Error); }
    }

    private static TextBox AddText(Form f,string label,string value,ref int y)
    {
        f.Controls.Add(new Label { Left=18, Top=y+4, Width=155, Text=label });
        var t=new TextBox { Left=180, Top=y, Width=590, Text=value }; f.Controls.Add(t); y+=36; return t;
    }
    private static void ValidateInt(string s,int min,int max,string label){int v;if(!int.TryParse(s,out v)||v<min||v>max)throw new Exception(label+" must be between "+min+" and "+max+".");}
    private static void ValidateCanId(string s,string label){uint v=ParseUInt(s);if(v>0x7FFu)throw new Exception(label+" must be a standard 11-bit CAN ID (0x000..0x7FF).");}
    private static uint ParseUInt(string s){s=(s??"").Trim();uint v;if(s.StartsWith("0x",StringComparison.OrdinalIgnoreCase)){if(!uint.TryParse(s.Substring(2),System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture,out v))throw new Exception("Invalid numeric value: "+s);}else if(!uint.TryParse(s,out v))throw new Exception("Invalid numeric value: "+s);return v;}
    private static Dictionary<string,string> LoadIni(string p){var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(string raw in File.ReadAllLines(p)){string x=raw.Trim();if(x.Length==0||x.StartsWith("#")||x.StartsWith(";"))continue;int i=x.IndexOf('=');if(i>0)d[x.Substring(0,i).Trim()]=x.Substring(i+1).Trim();}return d;}
    private static string Get(Dictionary<string,string>d,string k,string f){string v;return d.TryGetValue(k,out v)?v:f;}
    private static void SaveIni(string p,Dictionary<string,string>d){var sb=new StringBuilder();sb.AppendLine("# TC375 UDS on MCMCAN example configuration - edited by AUTOSAR Configurator");foreach(var kv in d)sb.AppendLine(kv.Key+"="+kv.Value);File.WriteAllText(p,sb.ToString(),new UTF8Encoding(false));}
}
