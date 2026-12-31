using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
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
            string b=AppContext.BaseDirectory, t=Path.Combine(b,"Data","targets","infineon","tc375"); var errors=new List<string>(); var warnings=new List<string>();
            foreach(string req in new[]{"TargetProfile.ini","mcal_modules.csv","peripherals.csv","target_manifest.json","classic-platform\\boards\\tc375_mcal_adapter\\build_config.mk"}) if(!File.Exists(Path.Combine(t,req))) errors.Add("Missing target file: "+req);
            string starter=Path.Combine(t,"arxml","starter"); if(!Directory.Exists(starter)) errors.Add("Missing starter ARXML directory.");
            else foreach(string f in Directory.GetFiles(starter,"*.arxml")){try{var d=new XmlDocument();d.Load(f);if(d.SelectSingleNode("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']")==null)errors.Add("No ECUC module element: "+Path.GetFileName(f));}catch(Exception ex){errors.Add(Path.GetFileName(f)+": "+ex.Message);}}
            var ids=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(string f in Directory.GetFiles((AppContext.GetData("EcucInstanceDirectory") as string ?? Path.Combine(b, "Data", "instance")),"*.arxml")){try{var d=new XmlDocument();d.Load(f);foreach(XmlNode n in d.SelectNodes("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']")){string sn=Child(n,"SHORT-NAME"),dr=Child(n,"DEFINITION-REF");string id=sn+"|"+dr; if(ids.ContainsKey(id))errors.Add("Duplicate active module identity: "+id+" in "+Path.GetFileName(f)+" and "+ids[id]);else ids[id]=Path.GetFileName(f);}}catch(Exception ex){errors.Add("Active instance parse error "+Path.GetFileName(f)+": "+ex.Message);}}
            string active=Path.Combine(t,"ActiveTarget.ini"); if(!File.Exists(active)) warnings.Add("No ActiveTarget.ini yet. Run ConfigureTC375.");
            string report=Path.Combine(t,"reports","TC375_Validation.txt"); Directory.CreateDirectory(Path.GetDirectoryName(report)); var sb=new StringBuilder(); sb.AppendLine("TC375 target validation");sb.AppendLine("Date: "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));sb.AppendLine("Active ECUC modules: "+ids.Count);sb.AppendLine("Errors: "+errors.Count);sb.AppendLine("Warnings: "+warnings.Count);sb.AppendLine();foreach(string x in errors)sb.AppendLine("ERROR: "+x);foreach(string x in warnings)sb.AppendLine("WARN: "+x);File.WriteAllText(report,sb.ToString(),new UTF8Encoding(false));
            MessageBox.Show((errors.Count==0?"TC375 target validation PASSED.":"TC375 target validation FAILED.")+"\r\nErrors: "+errors.Count+"\r\nWarnings: "+warnings.Count+"\r\n\r\nReport: Data\\targets\\infineon\\tc375\\reports\\TC375_Validation.txt","TC375 Validation",MessageBoxButtons.OK,errors.Count==0?MessageBoxIcon.Information:MessageBoxIcon.Error);
        }
        catch(Exception ex){Console.WriteLine(ex);MessageBox.Show(ex.Message,"TC375 Validation Error",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
    private static string Child(XmlNode p,string name){foreach(XmlNode n in p.ChildNodes)if(n.LocalName==name)return(n.InnerText??"").Trim();return"";}
}
