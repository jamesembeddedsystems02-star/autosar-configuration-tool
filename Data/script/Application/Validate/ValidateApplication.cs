using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Windows.Forms;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string root=AppContext.BaseDirectory,path=Path.Combine(root,"Data","application","ActiveApplication.xml"),report=Path.Combine(root,"Data","application","ApplicationValidation.txt");
            if(!File.Exists(path))throw new FileNotFoundException("Application model not found. Run Application -> Designer first.",path);
            XmlDocument d=new XmlDocument();d.Load(path);var issues=Check(d);var sb=new StringBuilder();sb.AppendLine("AUTOSAR Application Model Validation");sb.AppendLine("Project: "+A(d.DocumentElement,"Name"));sb.AppendLine("AUTOSAR: "+A(d.DocumentElement,"AutosarRelease"));sb.AppendLine("Target: "+A(d.DocumentElement,"Target"));sb.AppendLine("Result: "+(issues.Count==0?"PASS":"FAIL"));sb.AppendLine("Issues: "+issues.Count);sb.AppendLine();foreach(string x in issues)sb.AppendLine("- "+x);File.WriteAllText(report,sb.ToString(),new UTF8Encoding(false));
            MessageBox.Show(issues.Count==0?"Application model validation PASS.\r\n\r\n"+report:"Validation found "+issues.Count+" issue(s).\r\n\r\n"+string.Join("\r\n",issues.Take(25).ToArray())+"\r\n\r\nFull report: "+report,"Application Validation",MessageBoxButtons.OK,issues.Count==0?MessageBoxIcon.Information:MessageBoxIcon.Warning);
        }catch(Exception ex){MessageBox.Show(ex.Message,"Application Validation Error",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }

    private static List<string> Check(XmlDocument d)
    {
        var r=new List<string>();if(d.DocumentElement==null||d.DocumentElement.Name!="ApplicationProject"){r.Add("Root element must be ApplicationProject.");return r;}
        var types=S(d,"/ApplicationProject/DataTypes/DataType","Name");foreach(string x in new[]{"boolean","uint8","sint8","uint16","sint16","uint32","sint32","uint64","sint64","float32","float64"})types.Add(x);var inf=S(d,"/ApplicationProject/Interfaces/Interface","Name");var swc=S(d,"/ApplicationProject/Components/Swc","Name");var comp=S(d,"/ApplicationProject/Compositions/Composition","Name");
        Dup(d,"/ApplicationProject/DataTypes/DataType","Name","data type",r);Dup(d,"/ApplicationProject/Interfaces/Interface","Name","interface",r);Dup(d,"/ApplicationProject/Components/Swc","Name","SWC",r);Dup(d,"/ApplicationProject/Compositions/Composition","Name","composition",r);
        foreach(XmlElement x in d.SelectNodes("/ApplicationProject/Elements/Element")){if(!inf.Contains(A(x,"Interface")))r.Add("Unknown interface on element/argument "+A(x,"Name")+": "+A(x,"Interface"));if(!types.Contains(A(x,"Type")))r.Add("Unknown data type on element/argument "+A(x,"Name")+": "+A(x,"Type"));}
        foreach(XmlElement x in d.SelectNodes("/ApplicationProject/Ports/Port")){if(!swc.Contains(A(x,"Swc")))r.Add("Unknown SWC on port "+A(x,"Name"));if(!inf.Contains(A(x,"Interface")))r.Add("Unknown interface on port "+A(x,"Swc")+"/"+A(x,"Name"));string dir=A(x,"Direction").ToUpperInvariant();if(dir!="P"&&dir!="R"&&dir!="PR")r.Add("Invalid port direction on "+A(x,"Swc")+"/"+A(x,"Name")+": "+dir);}
        foreach(XmlElement x in d.SelectNodes("/ApplicationProject/Runnables/Runnable")){if(!swc.Contains(A(x,"Swc")))r.Add("Unknown SWC on runnable "+A(x,"Name"));}
        foreach(XmlElement x in d.SelectNodes("/ApplicationProject/Events/Event")){if(!Exists(d,"/ApplicationProject/Runnables/Runnable","Swc",A(x,"Swc"),"Name",A(x,"Runnable")))r.Add("Event references unknown runnable "+A(x,"Swc")+"/"+A(x,"Runnable"));if(A(x,"Type").Equals("Timing",StringComparison.OrdinalIgnoreCase)){double ms;if(!double.TryParse(A(x,"PeriodMs"),out ms)||ms<=0)r.Add("Timing event "+A(x,"Runnable")+" requires PeriodMs > 0.");}}
        foreach(XmlElement x in d.SelectNodes("/ApplicationProject/Accesses/Access")){if(!Exists(d,"/ApplicationProject/Ports/Port","Swc",A(x,"Swc"),"Name",A(x,"Port")))r.Add("Data access references unknown port "+A(x,"Swc")+"/"+A(x,"Port"));if(!Exists(d,"/ApplicationProject/Runnables/Runnable","Swc",A(x,"Swc"),"Name",A(x,"Runnable")))r.Add("Data access references unknown runnable "+A(x,"Swc")+"/"+A(x,"Runnable"));}
        foreach(XmlElement x in d.SelectNodes("/ApplicationProject/Prototypes/Prototype")){if(!comp.Contains(A(x,"Composition")))r.Add("SWC instance "+A(x,"InstanceName")+" references unknown composition.");if(!swc.Contains(A(x,"SwcType")))r.Add("SWC instance "+A(x,"InstanceName")+" references unknown SWC type "+A(x,"SwcType"));}
        foreach(XmlElement x in d.SelectNodes("/ApplicationProject/Connectors/Connector")){if(!Exists(d,"/ApplicationProject/Prototypes/Prototype","Composition",A(x,"Composition"),"InstanceName",A(x,"ProviderInstance")))r.Add("Connector "+A(x,"Name")+" has unknown provider instance.");if(!Exists(d,"/ApplicationProject/Prototypes/Prototype","Composition",A(x,"Composition"),"InstanceName",A(x,"RequesterInstance")))r.Add("Connector "+A(x,"Name")+" has unknown requester instance.");CheckConnector(d,x,r);}
        foreach(XmlElement x in d.SelectNodes("/ApplicationProject/Mappings/Mapping")){int core;if(!int.TryParse(A(x,"Core"),out core)||core<0||core>2)r.Add("TC375 mapping core must be 0..2 for "+A(x,"InstanceName"));if(string.IsNullOrWhiteSpace(A(x,"OsTask")))r.Add("OS task is missing for mapping "+A(x,"InstanceName"));}
        foreach(XmlElement x in d.SelectNodes("/ApplicationProject/ComMappings/ComMapping")){if(!Exists(d,"/ApplicationProject/Ports/Port","Swc",A(x,"Swc"),"Name",A(x,"Port")))r.Add("COM mapping references unknown port "+A(x,"Swc")+"/"+A(x,"Port"));if(string.IsNullOrWhiteSpace(A(x,"ComSignal")))r.Add("COM mapping for "+A(x,"Swc")+"/"+A(x,"Element")+" is missing ComSignal.");}
        return r;
    }
    private static void CheckConnector(XmlDocument d,XmlElement c,List<string> r){string comp=A(c,"Composition"),pi=A(c,"ProviderInstance"),ri=A(c,"RequesterInstance"),pp=A(c,"ProviderPort"),rp=A(c,"RequesterPort");string ps=PrototypeType(d,comp,pi),rs=PrototypeType(d,comp,ri);XmlElement p=FindPort(d,ps,pp),q=FindPort(d,rs,rp);if(p==null){r.Add("Connector "+A(c,"Name")+" provider port not found: "+pp);return;}if(q==null){r.Add("Connector "+A(c,"Name")+" requester port not found: "+rp);return;}if(!A(p,"Interface").Equals(A(q,"Interface"),StringComparison.OrdinalIgnoreCase))r.Add("Connector "+A(c,"Name")+" connects incompatible interfaces "+A(p,"Interface")+" and "+A(q,"Interface"));if(A(p,"Direction").ToUpperInvariant()!="P"&&A(p,"Direction").ToUpperInvariant()!="PR")r.Add("Connector "+A(c,"Name")+" provider port is not P/PR.");if(A(q,"Direction").ToUpperInvariant()!="R"&&A(q,"Direction").ToUpperInvariant()!="PR")r.Add("Connector "+A(c,"Name")+" requester port is not R/PR.");}
    private static string PrototypeType(XmlDocument d,string c,string i){foreach(XmlElement x in d.SelectNodes("/ApplicationProject/Prototypes/Prototype"))if(A(x,"Composition").Equals(c,StringComparison.OrdinalIgnoreCase)&&A(x,"InstanceName").Equals(i,StringComparison.OrdinalIgnoreCase))return A(x,"SwcType");return"";}
    private static XmlElement FindPort(XmlDocument d,string swc,string p){foreach(XmlElement x in d.SelectNodes("/ApplicationProject/Ports/Port"))if(A(x,"Swc").Equals(swc,StringComparison.OrdinalIgnoreCase)&&A(x,"Name").Equals(p,StringComparison.OrdinalIgnoreCase))return x;return null;}
    private static HashSet<string>S(XmlDocument d,string xp,string a){var s=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(XmlElement x in d.SelectNodes(xp))if(!string.IsNullOrWhiteSpace(A(x,a)))s.Add(A(x,a));return s;}
    private static void Dup(XmlDocument d,string xp,string a,string label,List<string> r){var s=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(XmlElement x in d.SelectNodes(xp)){string v=A(x,a);if(!string.IsNullOrWhiteSpace(v)&&!s.Add(v))r.Add("Duplicate "+label+": "+v);}}
    private static bool Exists(XmlDocument d,string xp,string a1,string v1,string a2,string v2){foreach(XmlElement x in d.SelectNodes(xp))if(A(x,a1).Equals(v1,StringComparison.OrdinalIgnoreCase)&&A(x,a2).Equals(v2,StringComparison.OrdinalIgnoreCase))return true;return false;}
    private static string A(XmlElement e,string a){return e==null?"":e.GetAttribute(a);}
}
