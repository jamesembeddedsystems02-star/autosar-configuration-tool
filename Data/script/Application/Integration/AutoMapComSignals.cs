using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Windows.Forms;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string root=AppContext.BaseDirectory,modelPath=Path.Combine(root,"Data","application","ActiveApplication.xml"),comPath=Path.Combine((AppContext.GetData("EcucInstanceDirectory") as string ?? Path.Combine(root, "Data", "instance")), "Com_Template.arxml");
            if(!File.Exists(modelPath))throw new FileNotFoundException("Application model not found.",modelPath);if(!File.Exists(comPath))throw new FileNotFoundException("COM ECUC instance not found.",comPath);
            XmlDocument m=new XmlDocument();m.Load(modelPath);XmlDocument c=new XmlDocument();c.Load(comPath);var signals=FindSignals(c);XmlElement sec=m.SelectSingleNode("/ApplicationProject/ComMappings") as XmlElement;if(sec==null){sec=m.CreateElement("ComMappings");m.DocumentElement.AppendChild(sec);}int added=0;
            foreach(XmlElement p in m.SelectNodes("/ApplicationProject/Ports/Port"))
            {
                string swc=p.GetAttribute("Swc"),port=p.GetAttribute("Name"),inf=p.GetAttribute("Interface"),dir=p.GetAttribute("Direction").ToUpperInvariant();
                foreach(XmlElement e in m.SelectNodes("/ApplicationProject/Elements/Element[@Interface='"+X(inf)+"' and @Operation='']"))
                {
                    string en=e.GetAttribute("Name"),key=N(en);string sig; if(!signals.TryGetValue(key,out sig))continue;if(Has(sec,swc,port,en))continue;XmlElement x=m.CreateElement("ComMapping");x.SetAttribute("Swc",swc);x.SetAttribute("Port",port);x.SetAttribute("Element",en);x.SetAttribute("ComSignal",sig);x.SetAttribute("ComIPdu","");x.SetAttribute("Direction",dir=="P"?"TX":"RX");sec.AppendChild(x);added++;
                }
            }
            m.Save(modelPath);string msg="COM signals discovered: "+signals.Count+"\r\nNew exact-name application mappings: "+added+"\r\n\r\nReview the COM Mapping tab in Application -> Designer. IPdu association remains explicit because ECUC layouts differ by vendor/toolchain.";MessageBox.Show(msg,"Application / COM Auto Mapping",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }catch(Exception ex){MessageBox.Show(ex.Message,"Application / COM Mapping Error",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
    private static Dictionary<string,string> FindSignals(XmlDocument d){var r=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(XmlElement x in d.SelectNodes("//*[local-name()='ECUC-CONTAINER-VALUE']")){XmlNode dr=x.SelectSingleNode("./*[local-name()='DEFINITION-REF']"),sn=x.SelectSingleNode("./*[local-name()='SHORT-NAME']");if(dr==null||sn==null)continue;string last=Last(dr.InnerText);if(last.IndexOf("ComSignal",StringComparison.OrdinalIgnoreCase)<0||last.IndexOf("Group",StringComparison.OrdinalIgnoreCase)>=0)continue;string n=sn.InnerText.Trim();if(!string.IsNullOrWhiteSpace(n)&&!r.ContainsKey(N(n)))r[N(n)]=n;}return r;}
    private static bool Has(XmlElement s,string swc,string port,string elem){foreach(XmlElement x in s.SelectNodes("ComMapping"))if(x.GetAttribute("Swc").Equals(swc,StringComparison.OrdinalIgnoreCase)&&x.GetAttribute("Port").Equals(port,StringComparison.OrdinalIgnoreCase)&&x.GetAttribute("Element").Equals(elem,StringComparison.OrdinalIgnoreCase))return true;return false;}
    private static string Last(string p){string[] a=(p??"").Split(new[]{'/'},StringSplitOptions.RemoveEmptyEntries);return a.Length==0?"":a[a.Length-1];}
    private static string N(string s){return Regex.Replace((s??"").ToLowerInvariant(),"[^a-z0-9]","");}
    private static string X(string s){return(s??"").Replace("'","");}
}
