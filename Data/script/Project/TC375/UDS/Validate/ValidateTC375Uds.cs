using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir=AppContext.BaseDirectory;
            string dir=Path.Combine(baseDir,"Data","examples","tc375_uds_mcmcan");
            string cfgPath=Path.Combine(dir,"UdsProjectConfig.ini");
            var errors=new List<string>(); var warnings=new List<string>();
            if(!File.Exists(cfgPath)){errors.Add("Missing UdsProjectConfig.ini");Show(errors,warnings);return;}
            var c=LoadIni(cfgPath);
            uint phys=GetUInt(c,"PhysicalRequestId",errors), func=GetUInt(c,"FunctionalRequestId",errors), resp=GetUInt(c,"ResponseId",errors);
            if(phys>0x7FFu||func>0x7FFu||resp>0x7FFu)errors.Add("Diagnostic IDs must be 11-bit standard CAN IDs.");
            if(phys==func||phys==resp||func==resp)errors.Add("Physical, functional and response CAN IDs must be different.");
            int baud=GetInt(c,"CanNominalBaudRate",errors); if(baud!=500000)warnings.Add("The TC375 reference profile uses 500000 bit/s; current value is "+baud+".");
            int dlc=GetInt(c,"CanDlc",errors); if(dlc!=8)errors.Add("This example ISO-TP implementation uses Classical CAN DLC=8.");
            if(GetInt(c,"CanNode",errors)!=0||GetInt(c,"CanControllerId",errors)!=0)errors.Add("This example supports CAN0 node 0 only.");
            int max=GetInt(c,"MaxDiagnosticPayload",errors); if(max<64||max>4095)errors.Add("MaxDiagnosticPayload must be 64..4095 for this example.");
            int st=GetInt(c,"CanTpSTminMs",errors); if(st<0||st>127)errors.Add("CanTpSTminMs must be 0..127.");
            foreach(string f in new[]{"uds_services.csv","dids.csv","dtcs.csv"})if(!File.Exists(Path.Combine(dir,f)))errors.Add("Missing "+f);
            string ar=Path.Combine(dir,"project_template","arxml","TC375_UDS_MCMCAN_ECUC.arxml");
            if(!File.Exists(ar))errors.Add("Missing ECUC ARXML template."); else {try{var x=new XmlDocument();x.Load(ar);}catch(Exception ex){errors.Add("ARXML template invalid: "+ex.Message);}}
            string rx=Get(c,"RxIlldSymbol",""); if(rx.Length==0)errors.Add("RxIlldSymbol is empty."); else warnings.Add("Verify RX pin symbol '"+rx+"' against your installed TC37x IfxCan_PinMap.h.");
            string tx=Get(c,"TxIlldSymbol",""); if(tx.Length==0)errors.Add("TxIlldSymbol is empty.");
            warnings.Add("SecurityAccess is intentionally a demo XOR seed/key and must be replaced before production use.");
            warnings.Add("RequestDownload/TransferData/TransferExit are disabled; this example does not program flash.");
            Show(errors,warnings);
        }
        catch(Exception ex){MessageBox.Show(ex.ToString(),"TC375 UDS validation",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
    private static void Show(List<string>e,List<string>w){var s=new StringBuilder();s.AppendLine(e.Count==0?"VALIDATION PASS":"VALIDATION FAIL");s.AppendLine();s.AppendLine("Errors: "+e.Count);foreach(string x in e)s.AppendLine("- "+x);s.AppendLine();s.AppendLine("Warnings: "+w.Count);foreach(string x in w)s.AppendLine("- "+x);MessageBox.Show(s.ToString(),"TC375 UDS / MCMCAN validation",MessageBoxButtons.OK,e.Count==0?MessageBoxIcon.Information:MessageBoxIcon.Warning);}
    private static Dictionary<string,string> LoadIni(string p){var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(string raw in File.ReadAllLines(p)){string x=raw.Trim();if(x.Length==0||x.StartsWith("#")||x.StartsWith(";"))continue;int i=x.IndexOf('=');if(i>0)d[x.Substring(0,i).Trim()]=x.Substring(i+1).Trim();}return d;}
    private static string Get(Dictionary<string,string>d,string k,string f){string v;return d.TryGetValue(k,out v)?v:f;}
    private static uint GetUInt(Dictionary<string,string>d,string k,List<string>e){string s=Get(d,k,"");uint v;if(s.StartsWith("0x",StringComparison.OrdinalIgnoreCase)){if(uint.TryParse(s.Substring(2),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out v))return v;}else if(uint.TryParse(s,out v))return v;e.Add("Invalid "+k+": "+s);return 0;}
    private static int GetInt(Dictionary<string,string>d,string k,List<string>e){int v;string s=Get(d,k,"");if(int.TryParse(s,out v))return v;e.Add("Invalid "+k+": "+s);return 0;}
}
