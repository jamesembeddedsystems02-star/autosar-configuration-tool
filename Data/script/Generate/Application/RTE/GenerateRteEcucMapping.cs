using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using System.Windows.Forms;

class Script
{
    const string Ns="http://autosar.org/schema/r4.0";
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string root=AppContext.BaseDirectory,modelPath=Path.Combine(root,"Data","application","ActiveApplication.xml");if(!File.Exists(modelPath))throw new FileNotFoundException("Application model not found.",modelPath);XmlDocument m=new XmlDocument();m.Load(modelPath);string project=Safe(m.DocumentElement.GetAttribute("Name")),appRoot=PackageName(m.DocumentElement.GetAttribute("PackageRoot"));string outDir=Path.Combine(root,"Generated","Application",project,"ecuc");Directory.CreateDirectory(outDir);string outPath=Path.Combine(outDir,"Rte_ApplicationMapping.arxml");
            XmlDocument d=new XmlDocument();d.AppendChild(d.CreateXmlDeclaration("1.0","utf-8",null));XmlElement ar=d.CreateElement("AUTOSAR",Ns);d.AppendChild(ar);ar.SetAttribute("xmlns:xsi","http://www.w3.org/2001/XMLSchema-instance");ar.SetAttribute("schemaLocation","http://www.w3.org/2001/XMLSchema-instance",Ns+" AUTOSAR_00046.xsd");XmlElement ps=E(d,ar,"AR-PACKAGES",null),p=E(d,ps,"AR-PACKAGE",null);E(d,p,"SHORT-NAME","AutosarConfigurator");XmlElement els=E(d,p,"ELEMENTS",null),mod=E(d,els,"ECUC-MODULE-CONFIGURATION-VALUES",null);mod.SetAttribute("UUID",Guid.NewGuid().ToString());E(d,mod,"SHORT-NAME","Rte_ApplicationMapping");XmlElement mr=E(d,mod,"DEFINITION-REF","/AUTOSAR/EcucDefs/Rte");mr.SetAttribute("DEST","ECUC-MODULE-DEF");E(d,mod,"IMPLEMENTATION-CONFIG-VARIANT","VARIANT-PRE-COMPILE");XmlElement containers=E(d,mod,"CONTAINERS",null);int instCount=0,eventCount=0;
            foreach(XmlElement map in m.SelectNodes("/ApplicationProject/Mappings/Mapping"))
            {
                string comp=map.GetAttribute("Composition"),inst=map.GetAttribute("InstanceName"),swc=map.GetAttribute("SwcType"),task=map.GetAttribute("OsTask");if(string.IsNullOrWhiteSpace(inst)||string.IsNullOrWhiteSpace(swc))continue;instCount++;XmlElement cv=Container(d,containers,"RteSwComponentInstance_"+Safe(inst),"/AUTOSAR/EcucDefs/Rte/RteSwComponentInstance");XmlElement refs=E(d,cv,"REFERENCE-VALUES",null);Ref(d,refs,"/AUTOSAR/EcucDefs/Rte/RteSwComponentInstance/RteSoftwareComponentInstanceRef","ECUC-FOREIGN-REFERENCE-DEF","/"+appRoot+"/Compositions/"+Safe(comp)+"/"+Safe(inst),"SW-COMPONENT-PROTOTYPE");XmlElement subs=E(d,cv,"SUB-CONTAINERS",null);int pos=0;
                foreach(XmlElement ev in m.SelectNodes("/ApplicationProject/Events/Event[@Swc='"+X(swc)+"']"))
                {
                    string rn=ev.GetAttribute("Runnable"),type=ev.GetAttribute("Type");if(string.IsNullOrWhiteSpace(rn))continue;eventCount++;XmlElement em=Container(d,subs,"RteEventToTask_"+Safe(type)+"_"+Safe(rn),"/AUTOSAR/EcucDefs/Rte/RteSwComponentInstance/RteEventToTaskMapping");XmlElement pv=E(d,em,"PARAMETER-VALUES",null);Num(d,pv,"/AUTOSAR/EcucDefs/Rte/RteSwComponentInstance/RteEventToTaskMapping/RtePositionInTask",pos.ToString());pos++;XmlElement er=E(d,em,"REFERENCE-VALUES",null);string eventShort=Safe(type+"_"+rn+"_"+(pos));Ref(d,er,"/AUTOSAR/EcucDefs/Rte/RteSwComponentInstance/RteEventToTaskMapping/RteEventRef","ECUC-FOREIGN-REFERENCE-DEF","/"+appRoot+"/SwcTypes/"+Safe(swc)+"/"+Safe(swc)+"_InternalBehavior/"+eventShort,"RTE-EVENT");if(!string.IsNullOrWhiteSpace(task))Ref(d,er,"/AUTOSAR/EcucDefs/Rte/RteSwComponentInstance/RteEventToTaskMapping/RteMappedToTaskRef","ECUC-REFERENCE-DEF","/AutosarConfigurator/Os/"+Safe(task),"ECUC-CONTAINER-VALUE");
                }
            }
            using(XmlWriter w=XmlWriter.Create(outPath,new XmlWriterSettings{Indent=true,Encoding=new UTF8Encoding(false)}))d.Save(w);File.WriteAllText(Path.Combine(outDir,"README.txt"),"Generated Rte ECUC application mapping overlay.\r\nSWC instances="+instCount+"\r\nEvent mappings="+eventCount+"\r\n\r\nThis file is generated separately and is NOT auto-copied into Data/instance. Verify the application RTE-event paths and configure matching OsTask containers before importing/merging into a production Rte ECUC configuration.\r\n",new UTF8Encoding(false));MessageBox.Show("RTE ECUC mapping overlay generated.\r\n\r\n"+outPath+"\r\n\r\nIt is kept outside Data/instance to avoid duplicate Rte module identities. Review/merge it after OS tasks and final application ARXML are established.","RTE ECUC Application Mapping",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }catch(Exception ex){MessageBox.Show(ex.Message,"RTE ECUC Mapping Error",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
    private static XmlElement E(XmlDocument d,XmlElement p,string n,string v){XmlElement e=d.CreateElement(n,Ns);p.AppendChild(e);if(v!=null)e.InnerText=v;return e;}
    private static XmlElement Container(XmlDocument d,XmlElement p,string name,string def){XmlElement c=E(d,p,"ECUC-CONTAINER-VALUE",null);E(d,c,"SHORT-NAME",name);XmlElement r=E(d,c,"DEFINITION-REF",def);r.SetAttribute("DEST","ECUC-PARAM-CONF-CONTAINER-DEF");return c;}
    private static void Ref(XmlDocument d,XmlElement p,string def,string defDest,string val,string valDest){XmlElement x=E(d,p,"ECUC-REFERENCE-VALUE",null);XmlElement dr=E(d,x,"DEFINITION-REF",def);dr.SetAttribute("DEST",defDest);XmlElement vr=E(d,x,"VALUE-REF",val);vr.SetAttribute("DEST",valDest);}
    private static void Num(XmlDocument d,XmlElement p,string def,string val){XmlElement x=E(d,p,"ECUC-NUMERICAL-PARAM-VALUE",null);XmlElement dr=E(d,x,"DEFINITION-REF",def);dr.SetAttribute("DEST","ECUC-INTEGER-PARAM-DEF");E(d,x,"VALUE",val);}
    private static string Safe(string s){if(string.IsNullOrWhiteSpace(s))return"Unnamed";var b=new StringBuilder();foreach(char c in s)if(char.IsLetterOrDigit(c)||c=='_')b.Append(c);else b.Append('_');if(b.Length==0)b.Append("Unnamed");return b.ToString();}
    private static string PackageName(string s){string[] a=(s??"").Split(new[]{'/'},StringSplitOptions.RemoveEmptyEntries);return a.Length==0?"Application":Safe(a[a.Length-1]);}
    private static string X(string s){return(s??"").Replace("'","");}
}
