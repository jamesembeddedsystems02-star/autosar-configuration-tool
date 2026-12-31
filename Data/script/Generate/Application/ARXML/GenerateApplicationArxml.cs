using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Windows.Forms;

class Script
{
    const string Ns = "http://autosar.org/schema/r4.0";

    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string root = AppContext.BaseDirectory;
            string modelPath = Path.Combine(root, "Data", "application", "ActiveApplication.xml");
            if (!File.Exists(modelPath)) throw new FileNotFoundException("Application model not found. Run Application -> Designer first.", modelPath);
            XmlDocument model = new XmlDocument(); model.Load(modelPath);
            string project = Safe(Attr(model.DocumentElement,"Name","Application"));
            string outDir = Path.Combine(root, "Generated", "Application", project, "arxml");
            Directory.CreateDirectory(outDir);

            WriteArxml(Path.Combine(outDir,"01_BaseTypesAndDataTypes.arxml"), model, true,false,false,false);
            WriteArxml(Path.Combine(outDir,"02_PortInterfaces.arxml"), model, false,true,false,false);
            WriteArxml(Path.Combine(outDir,"03_SoftwareComponents.arxml"), model, false,false,true,false);
            WriteArxml(Path.Combine(outDir,"04_CompositionAndSystemMapping.arxml"), model, false,false,false,true);
            WriteArxml(Path.Combine(outDir, project + "_ApplicationDesign_All.arxml"), model, true,true,true,true);

            string manifest = BuildManifest(model, outDir);
            File.WriteAllText(Path.Combine(outDir,"ApplicationArxmlManifest.txt"), manifest, new UTF8Encoding(false));
            MessageBox.Show("AUTOSAR application ARXML generated.\r\n\r\n" + outDir + "\r\n\r\nGenerated: data types, port interfaces, SWC types, runnables/events, composition/connectors and system/ECU mapping.", "Application ARXML Generation", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch(Exception ex)
        {
            Console.WriteLine("Application ARXML generation failed: " + ex);
            MessageBox.Show(ex.Message, "Application ARXML Generation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void WriteArxml(string path, XmlDocument model, bool types, bool interfaces, bool swcs, bool composition)
    {
        XmlDocument d = new XmlDocument();
        XmlDeclaration dec = d.CreateXmlDeclaration("1.0","utf-8",null); d.AppendChild(dec);
        XmlElement autosar = d.CreateElement("AUTOSAR",Ns); d.AppendChild(autosar);
        autosar.SetAttribute("xmlns:xsi","http://www.w3.org/2001/XMLSchema-instance");
        autosar.SetAttribute("schemaLocation","http://www.w3.org/2001/XMLSchema-instance",Ns+" "+SchemaFile(Attr(model.DocumentElement,"AutosarRelease","")));
        XmlElement pkgs = E(d,autosar,"AR-PACKAGES",null);
        string rootName = PackageName(Attr(model.DocumentElement,"PackageRoot","/Application"));
        XmlElement rootPkg = Package(d,pkgs,rootName);
        XmlElement nested = E(d,rootPkg,"AR-PACKAGES",null);
        if(types) { AddBaseTypes(d,nested,model); AddDataTypes(d,nested,model); }
        if(interfaces) AddInterfaces(d,nested,model);
        if(swcs) AddSwcs(d,nested,model);
        if(composition) { AddCompositions(d,nested,model); AddEcusAndSystem(d,nested,model); }
        Save(d,path);
    }

    private static void AddBaseTypes(XmlDocument d, XmlElement pkgs, XmlDocument m)
    {
        XmlElement p=Package(d,pkgs,"BaseTypes"); XmlElement els=E(d,p,"ELEMENTS",null);
        foreach(string t in UsedBuiltins(m).OrderBy(x=>x,StringComparer.OrdinalIgnoreCase))
        {
            XmlElement b=E(d,els,"SW-BASE-TYPE",null); E(d,b,"SHORT-NAME",Safe(t)); E(d,b,"CATEGORY","FIXED_LENGTH"); E(d,b,"BASE-TYPE-SIZE",Bits(t).ToString(CultureInfo.InvariantCulture));
            string enc=t.StartsWith("float",StringComparison.OrdinalIgnoreCase)?"IEEE754":t.StartsWith("sint",StringComparison.OrdinalIgnoreCase)?"2C":t.Equals("boolean",StringComparison.OrdinalIgnoreCase)?"BOOLEAN":"NONE";
            E(d,b,"BASE-TYPE-ENCODING",enc); E(d,b,"NATIVE-DECLARATION",CType(t));
        }
    }

    private static void AddDataTypes(XmlDocument d, XmlElement pkgs, XmlDocument m)
    {
        XmlElement p=Package(d,pkgs,"ApplicationDataTypes"); XmlElement els=E(d,p,"ELEMENTS",null);
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(XmlElement dt in m.SelectNodes("/ApplicationProject/DataTypes/DataType")) { AddImplementationType(d,els,dt.GetAttribute("Name"),dt.GetAttribute("CType"),dt.GetAttribute("BitSize")); names.Add(dt.GetAttribute("Name")); }
        foreach(string t in UsedBuiltins(m)) if(!names.Contains(t)) AddImplementationType(d,els,t,t,Bits(t).ToString(CultureInfo.InvariantCulture));
    }

    private static void AddImplementationType(XmlDocument d,XmlElement els,string name,string ctype,string bitSize)
    {
        if(string.IsNullOrWhiteSpace(name)) return; if(string.IsNullOrWhiteSpace(ctype)) ctype="uint8";
        XmlElement t=E(d,els,"IMPLEMENTATION-DATA-TYPE",null); E(d,t,"SHORT-NAME",Safe(name)); E(d,t,"CATEGORY","VALUE");
        XmlElement props=E(d,t,"SW-DATA-DEF-PROPS",null); XmlElement vars=E(d,props,"SW-DATA-DEF-PROPS-VARIANTS",null); XmlElement cond=E(d,vars,"SW-DATA-DEF-PROPS-CONDITIONAL",null);
        XmlElement r=E(d,cond,"BASE-TYPE-REF","/"+RootName(d)+"/BaseTypes/"+Safe(BaseBuiltin(ctype))); r.SetAttribute("DEST","SW-BASE-TYPE");
    }

    private static void AddInterfaces(XmlDocument d, XmlElement pkgs, XmlDocument m)
    {
        XmlElement p=Package(d,pkgs,"PortInterfaces"); XmlElement els=E(d,p,"ELEMENTS",null); string root=RootName(d);
        foreach(XmlElement i in m.SelectNodes("/ApplicationProject/Interfaces/Interface"))
        {
            string name=i.GetAttribute("Name"),kind=i.GetAttribute("Kind"); if(string.IsNullOrWhiteSpace(name)) continue;
            if(kind.Equals("ClientServer",StringComparison.OrdinalIgnoreCase))
            {
                XmlElement cs=E(d,els,"CLIENT-SERVER-INTERFACE",null); E(d,cs,"SHORT-NAME",Safe(name)); XmlElement ops=E(d,cs,"OPERATIONS",null);
                var opNames=new List<string>(); foreach(XmlElement e in m.SelectNodes("/ApplicationProject/Elements/Element[@Interface='"+X(name)+"']")){string op=e.GetAttribute("Operation"); if(!string.IsNullOrWhiteSpace(op)&&!opNames.Contains(op,StringComparer.OrdinalIgnoreCase))opNames.Add(op);}
                foreach(string opName in opNames)
                {
                    XmlElement op=E(d,ops,"CLIENT-SERVER-OPERATION",null); E(d,op,"SHORT-NAME",Safe(opName)); XmlElement args=E(d,op,"ARGUMENTS",null);
                    foreach(XmlElement a in m.SelectNodes("/ApplicationProject/Elements/Element[@Interface='"+X(name)+"' and @Operation='"+X(opName)+"']"))
                    {
                        XmlElement ar=E(d,args,"ARGUMENT-DATA-PROTOTYPE",null); E(d,ar,"SHORT-NAME",Safe(a.GetAttribute("Name"))); XmlElement tr=E(d,ar,"TYPE-TREF","/"+root+"/ApplicationDataTypes/"+Safe(a.GetAttribute("Type"))); tr.SetAttribute("DEST","IMPLEMENTATION-DATA-TYPE"); E(d,ar,"DIRECTION",NormalizeDirection(a.GetAttribute("Direction")));
                    }
                }
            }
            else
            {
                XmlElement sr=E(d,els,"SENDER-RECEIVER-INTERFACE",null); E(d,sr,"SHORT-NAME",Safe(name)); XmlElement de=E(d,sr,"DATA-ELEMENTS",null);
                foreach(XmlElement x in m.SelectNodes("/ApplicationProject/Elements/Element[@Interface='"+X(name)+"']"))
                {
                    XmlElement v=E(d,de,"VARIABLE-DATA-PROTOTYPE",null); E(d,v,"SHORT-NAME",Safe(x.GetAttribute("Name"))); XmlElement tr=E(d,v,"TYPE-TREF","/"+root+"/ApplicationDataTypes/"+Safe(x.GetAttribute("Type"))); tr.SetAttribute("DEST","IMPLEMENTATION-DATA-TYPE");
                }
            }
        }
    }

    private static void AddSwcs(XmlDocument d, XmlElement pkgs, XmlDocument m)
    {
        XmlElement p=Package(d,pkgs,"SwcTypes"); XmlElement els=E(d,p,"ELEMENTS",null); string root=RootName(d);
        foreach(XmlElement sw in m.SelectNodes("/ApplicationProject/Components/Swc"))
        {
            string swc=sw.GetAttribute("Name"); if(string.IsNullOrWhiteSpace(swc)) continue; string nodeName=SwcNode(sw.GetAttribute("Kind"));
            XmlElement s=E(d,els,nodeName,null); E(d,s,"SHORT-NAME",Safe(swc)); XmlElement ports=E(d,s,"PORTS",null);
            foreach(XmlElement pt in m.SelectNodes("/ApplicationProject/Ports/Port[@Swc='"+X(swc)+"']"))
            {
                string dir=pt.GetAttribute("Direction").ToUpperInvariant(), pn=pt.GetAttribute("Name"), inf=pt.GetAttribute("Interface"); XmlElement pp;
                if(dir=="P") { pp=E(d,ports,"P-PORT-PROTOTYPE",null); E(d,pp,"SHORT-NAME",Safe(pn)); XmlElement r=E(d,pp,"PROVIDED-INTERFACE-TREF","/"+root+"/PortInterfaces/"+Safe(inf)); r.SetAttribute("DEST",InterfaceDest(m,inf)); }
                else if(dir=="PR") { pp=E(d,ports,"PR-PORT-PROTOTYPE",null); E(d,pp,"SHORT-NAME",Safe(pn)); XmlElement r=E(d,pp,"PROVIDED-REQUIRED-INTERFACE-TREF","/"+root+"/PortInterfaces/"+Safe(inf)); r.SetAttribute("DEST",InterfaceDest(m,inf)); }
                else { pp=E(d,ports,"R-PORT-PROTOTYPE",null); E(d,pp,"SHORT-NAME",Safe(pn)); XmlElement r=E(d,pp,"REQUIRED-INTERFACE-TREF","/"+root+"/PortInterfaces/"+Safe(inf)); r.SetAttribute("DEST",InterfaceDest(m,inf)); }
            }
            XmlElement ibs=E(d,s,"INTERNAL-BEHAVIORS",null); XmlElement ib=E(d,ibs,"SWC-INTERNAL-BEHAVIOR",null); string ibName=Safe(swc)+"_InternalBehavior"; E(d,ib,"SHORT-NAME",ibName);
            AddEvents(d,ib,m,swc,root,ibName); AddRunnables(d,ib,m,swc,root,ibName); E(d,ib,"SUPPORTS-MULTIPLE-INSTANTIATION","false");
        }
    }

    private static void AddRunnables(XmlDocument d,XmlElement ib,XmlDocument m,string swc,string root,string ibName)
    {
        XmlElement runs=E(d,ib,"RUNNABLES",null);
        foreach(XmlElement r in m.SelectNodes("/ApplicationProject/Runnables/Runnable[@Swc='"+X(swc)+"']"))
        {
            string rn=r.GetAttribute("Name"); XmlElement re=E(d,runs,"RUNNABLE-ENTITY",null); E(d,re,"SHORT-NAME",Safe(rn));
            double ms; if(double.TryParse(r.GetAttribute("MinIntervalMs"),NumberStyles.Any,CultureInfo.InvariantCulture,out ms) && ms>0) E(d,re,"MINIMUM-START-INTERVAL",(ms/1000.0).ToString("0.#########",CultureInfo.InvariantCulture));
            E(d,re,"CAN-BE-INVOKED-CONCURRENTLY",Bool(r.GetAttribute("Concurrent"))?"true":"false");
            AddAccesses(d,re,m,swc,rn,root);
            E(d,re,"SYMBOL",Safe(string.IsNullOrWhiteSpace(r.GetAttribute("Symbol"))?rn:r.GetAttribute("Symbol")));
        }
    }

    private static void AddAccesses(XmlDocument d,XmlElement run,XmlDocument m,string swc,string runnable,string root)
    {
        var reads=m.SelectNodes("/ApplicationProject/Accesses/Access[@Swc='"+X(swc)+"' and @Runnable='"+X(runnable)+"' and (@Kind='READ' or @Kind='READWRITE')]");
        var writes=m.SelectNodes("/ApplicationProject/Accesses/Access[@Swc='"+X(swc)+"' and @Runnable='"+X(runnable)+"' and (@Kind='WRITE' or @Kind='READWRITE')]");
        if(reads.Count>0){XmlElement a=E(d,run,"DATA-READ-ACCESSS",null);foreach(XmlElement x in reads)AddVariableAccess(d,a,m,swc,x,root,"Read");}
        if(writes.Count>0){XmlElement a=E(d,run,"DATA-WRITE-ACCESSS",null);foreach(XmlElement x in writes)AddVariableAccess(d,a,m,swc,x,root,"Write");}
    }
    private static void AddVariableAccess(XmlDocument d,XmlElement parent,XmlDocument m,string swc,XmlElement a,string root,string prefix)
    {
        string port=a.GetAttribute("Port"), elem=a.GetAttribute("Element"), inf=PortInterface(m,swc,port); XmlElement va=E(d,parent,"VARIABLE-ACCESS",null); E(d,va,"SHORT-NAME",Safe(prefix+"_"+port+"_"+elem)); XmlElement av=E(d,va,"ACCESSED-VARIABLE",null); XmlElement ir=E(d,av,"AUTOSAR-VARIABLE-IREF",null);
        XmlElement pr=E(d,ir,"PORT-PROTOTYPE-REF","/"+root+"/SwcTypes/"+Safe(swc)+"/"+Safe(port)); pr.SetAttribute("DEST",PortDest(m,swc,port)); XmlElement er=E(d,ir,"TARGET-DATA-PROTOTYPE-REF","/"+root+"/PortInterfaces/"+Safe(inf)+"/"+Safe(elem)); er.SetAttribute("DEST","VARIABLE-DATA-PROTOTYPE");
    }

    private static void AddEvents(XmlDocument d,XmlElement ib,XmlDocument m,string swc,string root,string ibName)
    {
        XmlNodeList list=m.SelectNodes("/ApplicationProject/Events/Event[@Swc='"+X(swc)+"']"); if(list.Count==0)return; XmlElement evs=E(d,ib,"EVENTS",null); int index=0;
        foreach(XmlElement x in list)
        {
            index++; string type=x.GetAttribute("Type"), run=x.GetAttribute("Runnable"), port=x.GetAttribute("Port"), target=x.GetAttribute("ElementOrOperation"); XmlElement ev;
            if(type.Equals("Init",StringComparison.OrdinalIgnoreCase)) ev=E(d,evs,"INIT-EVENT",null);
            else if(type.Equals("DataReceived",StringComparison.OrdinalIgnoreCase)) ev=E(d,evs,"DATA-RECEIVED-EVENT",null);
            else if(type.Equals("OperationInvoked",StringComparison.OrdinalIgnoreCase)) ev=E(d,evs,"OPERATION-INVOKED-EVENT",null);
            else if(type.Equals("Background",StringComparison.OrdinalIgnoreCase)) ev=E(d,evs,"BACKGROUND-EVENT",null);
            else ev=E(d,evs,"TIMING-EVENT",null);
            E(d,ev,"SHORT-NAME",Safe(type+"_"+run+"_"+index)); XmlElement rr=E(d,ev,"START-ON-EVENT-REF","/"+root+"/SwcTypes/"+Safe(swc)+"/"+ibName+"/"+Safe(run)); rr.SetAttribute("DEST","RUNNABLE-ENTITY");
            if(ev.LocalName=="TIMING-EVENT") { double ms; if(!double.TryParse(x.GetAttribute("PeriodMs"),NumberStyles.Any,CultureInfo.InvariantCulture,out ms)||ms<=0)ms=100; E(d,ev,"PERIOD",(ms/1000.0).ToString("0.#########",CultureInfo.InvariantCulture)); }
            else if(ev.LocalName=="DATA-RECEIVED-EVENT") { string inf=PortInterface(m,swc,port); XmlElement di=E(d,ev,"DATA-IREF",null); XmlElement cr=E(d,di,"CONTEXT-R-PORT-REF","/"+root+"/SwcTypes/"+Safe(swc)+"/"+Safe(port));cr.SetAttribute("DEST",PortDest(m,swc,port)); XmlElement tr=E(d,di,"TARGET-DATA-ELEMENT-REF","/"+root+"/PortInterfaces/"+Safe(inf)+"/"+Safe(target));tr.SetAttribute("DEST","VARIABLE-DATA-PROTOTYPE"); }
            else if(ev.LocalName=="OPERATION-INVOKED-EVENT") { string inf=PortInterface(m,swc,port); XmlElement oi=E(d,ev,"OPERATION-IREF",null); XmlElement cr=E(d,oi,"CONTEXT-P-PORT-REF","/"+root+"/SwcTypes/"+Safe(swc)+"/"+Safe(port));cr.SetAttribute("DEST",PortDest(m,swc,port)); XmlElement tr=E(d,oi,"TARGET-PROVIDED-OPERATION-REF","/"+root+"/PortInterfaces/"+Safe(inf)+"/"+Safe(target));tr.SetAttribute("DEST","CLIENT-SERVER-OPERATION"); }
        }
    }

    private static void AddCompositions(XmlDocument d,XmlElement pkgs,XmlDocument m)
    {
        XmlElement p=Package(d,pkgs,"Compositions"); XmlElement els=E(d,p,"ELEMENTS",null); string root=RootName(d);
        foreach(XmlElement c in m.SelectNodes("/ApplicationProject/Compositions/Composition"))
        {
            string comp=c.GetAttribute("Name"); if(string.IsNullOrWhiteSpace(comp))continue; XmlElement ce=E(d,els,"COMPOSITION-SW-COMPONENT-TYPE",null); E(d,ce,"SHORT-NAME",Safe(comp)); XmlElement parts=E(d,ce,"COMPONENTS",null);
            foreach(XmlElement pr in m.SelectNodes("/ApplicationProject/Prototypes/Prototype[@Composition='"+X(comp)+"']")){XmlElement pe=E(d,parts,"SW-COMPONENT-PROTOTYPE",null);E(d,pe,"SHORT-NAME",Safe(pr.GetAttribute("InstanceName")));XmlElement tr=E(d,pe,"TYPE-TREF","/"+root+"/SwcTypes/"+Safe(pr.GetAttribute("SwcType")));tr.SetAttribute("DEST",SwcNode(SwcKind(m,pr.GetAttribute("SwcType"))));}
            XmlElement conns=E(d,ce,"CONNECTORS",null); foreach(XmlElement co in m.SelectNodes("/ApplicationProject/Connectors/Connector[@Composition='"+X(comp)+"']")){XmlElement ae=E(d,conns,"ASSEMBLY-SW-CONNECTOR",null);E(d,ae,"SHORT-NAME",Safe(co.GetAttribute("Name")));XmlElement pi=E(d,ae,"PROVIDER-IREF",null);XmlElement pc=E(d,pi,"CONTEXT-COMPONENT-REF","/"+root+"/Compositions/"+Safe(comp)+"/"+Safe(co.GetAttribute("ProviderInstance")));pc.SetAttribute("DEST","SW-COMPONENT-PROTOTYPE");XmlElement pp=E(d,pi,"TARGET-P-PORT-REF",PrototypePortPath(m,root,comp,co.GetAttribute("ProviderInstance"),co.GetAttribute("ProviderPort")));pp.SetAttribute("DEST","P-PORT-PROTOTYPE");XmlElement ri=E(d,ae,"REQUESTER-IREF",null);XmlElement rc=E(d,ri,"CONTEXT-COMPONENT-REF","/"+root+"/Compositions/"+Safe(comp)+"/"+Safe(co.GetAttribute("RequesterInstance")));rc.SetAttribute("DEST","SW-COMPONENT-PROTOTYPE");XmlElement rp=E(d,ri,"TARGET-R-PORT-REF",PrototypePortPath(m,root,comp,co.GetAttribute("RequesterInstance"),co.GetAttribute("RequesterPort")));rp.SetAttribute("DEST","R-PORT-PROTOTYPE");}
        }
    }

    private static void AddEcusAndSystem(XmlDocument d,XmlElement pkgs,XmlDocument m)
    {
        string root=RootName(d); var ecus=new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach(XmlElement x in m.SelectNodes("/ApplicationProject/Mappings/Mapping")) if(!string.IsNullOrWhiteSpace(x.GetAttribute("Ecu")))ecus.Add(x.GetAttribute("Ecu")); if(ecus.Count==0)ecus.Add("TC375_ECU");
        XmlElement ep=Package(d,pkgs,"EcuInstances");XmlElement ee=E(d,ep,"ELEMENTS",null);foreach(string ecu in ecus){XmlElement x=E(d,ee,"ECU-INSTANCE",null);E(d,x,"SHORT-NAME",Safe(ecu));}
        XmlElement sp=Package(d,pkgs,"Systems");XmlElement se=E(d,sp,"ELEMENTS",null);XmlElement sys=E(d,se,"SYSTEM",null);string pname=Safe(Attr(m.DocumentElement,"Name","Application"));E(d,sys,"SHORT-NAME",pname+"_System");E(d,sys,"CATEGORY","SYSTEM_DESCRIPTION");
        XmlElement maps=E(d,sys,"MAPPINGS",null);XmlElement sm=E(d,maps,"SYSTEM-MAPPING",null);E(d,sm,"SHORT-NAME",pname+"_Mapping");XmlElement swm=E(d,sm,"SW-MAPPINGS",null);int n=0;
        foreach(XmlElement x in m.SelectNodes("/ApplicationProject/Mappings/Mapping")){n++;XmlElement me=E(d,swm,"SWC-TO-ECU-MAPPING",null);E(d,me,"SHORT-NAME","Map_"+Safe(x.GetAttribute("InstanceName"))+"_"+n);XmlElement ci=E(d,E(d,me,"COMPONENT-IREFS",null),"COMPONENT-IREF",null);XmlElement cr=E(d,ci,"CONTEXT-COMPOSITION-REF","/"+root+"/Systems/"+pname+"_System/"+Safe(x.GetAttribute("Composition"))+"_Root");cr.SetAttribute("DEST","ROOT-SW-COMPOSITION-PROTOTYPE");XmlElement tr=E(d,ci,"TARGET-COMPONENT-REF","/"+root+"/Compositions/"+Safe(x.GetAttribute("Composition"))+"/"+Safe(x.GetAttribute("InstanceName")));tr.SetAttribute("DEST","SW-COMPONENT-PROTOTYPE");XmlElement er=E(d,me,"ECU-INSTANCE-REF","/"+root+"/EcuInstances/"+Safe(x.GetAttribute("Ecu")));er.SetAttribute("DEST","ECU-INSTANCE");}
        XmlElement roots=E(d,sys,"ROOT-SOFTWARE-COMPOSITIONS",null);foreach(XmlElement c in m.SelectNodes("/ApplicationProject/Compositions/Composition")){XmlElement rp=E(d,roots,"ROOT-SW-COMPOSITION-PROTOTYPE",null);E(d,rp,"SHORT-NAME",Safe(c.GetAttribute("Name"))+"_Root");XmlElement tr=E(d,rp,"SOFTWARE-COMPOSITION-TREF","/"+root+"/Compositions/"+Safe(c.GetAttribute("Name")));tr.SetAttribute("DEST","COMPOSITION-SW-COMPONENT-TYPE");}
    }

    private static string BuildManifest(XmlDocument m,string outDir)
    {
        int dt=m.SelectNodes("/ApplicationProject/DataTypes/DataType").Count, inf=m.SelectNodes("/ApplicationProject/Interfaces/Interface").Count, sw=m.SelectNodes("/ApplicationProject/Components/Swc").Count, po=m.SelectNodes("/ApplicationProject/Ports/Port").Count, ru=m.SelectNodes("/ApplicationProject/Runnables/Runnable").Count, ev=m.SelectNodes("/ApplicationProject/Events/Event").Count, co=m.SelectNodes("/ApplicationProject/Connectors/Connector").Count, map=m.SelectNodes("/ApplicationProject/Mappings/Mapping").Count;
        return "AUTOSAR Application ARXML Generation\r\nProject="+Attr(m.DocumentElement,"Name","")+"\r\nRelease="+Attr(m.DocumentElement,"AutosarRelease","")+"\r\nOutput="+outDir+"\r\nDataTypes="+dt+"\r\nInterfaces="+inf+"\r\nSWCs="+sw+"\r\nPorts="+po+"\r\nRunnables="+ru+"\r\nEvents="+ev+"\r\nConnectors="+co+"\r\nMappings="+map+"\r\n\r\nNote: generated ARXML is standards-oriented. Validate against the exact AUTOSAR XSD/vendor schema used by the downstream toolchain before production use.\r\n";
    }

    private static string SchemaFile(string release)
    {
        switch((release??"").Trim().ToUpperInvariant())
        {
            case "R24-11": return "AUTOSAR_00053.xsd";
            case "R23-11": return "AUTOSAR_00052.xsd";
            case "R22-11": return "AUTOSAR_00051.xsd";
            case "R21-11": return "AUTOSAR_00050.xsd";
            case "R20-11": return "AUTOSAR_00049.xsd";
            case "R19-11": return "AUTOSAR_00048.xsd";
            default: return "AUTOSAR_00046.xsd"; /* 4.4.0, the release of the bundled BSWMD */
        }
    }

    private static XmlElement Package(XmlDocument d,XmlElement parent,string name){XmlElement p=E(d,parent,"AR-PACKAGE",null);E(d,p,"SHORT-NAME",Safe(name));return p;}
    private static XmlElement E(XmlDocument d,XmlElement p,string n,string v){XmlElement e=d.CreateElement(n,Ns);p.AppendChild(e);if(v!=null)e.InnerText=v;return e;}
    private static void Save(XmlDocument d,string path){Directory.CreateDirectory(Path.GetDirectoryName(path));XmlWriterSettings s=new XmlWriterSettings{Indent=true,Encoding=new UTF8Encoding(false)};using(XmlWriter w=XmlWriter.Create(path,s))d.Save(w);}
    private static string RootName(XmlDocument d){XmlNode n=d.SelectSingleNode("/*[local-name()='AUTOSAR']/*[local-name()='AR-PACKAGES']/*[local-name()='AR-PACKAGE']/*[local-name()='SHORT-NAME']");return n==null?"Application":n.InnerText;}
    private static string PackageName(string s){if(string.IsNullOrWhiteSpace(s))return"Application";string[] p=s.Split(new[]{'/'},StringSplitOptions.RemoveEmptyEntries);return p.Length==0?"Application":Safe(p[p.Length-1]);}
    private static string Attr(XmlElement e,string n,string f){string v=e==null?"":e.GetAttribute(n);return string.IsNullOrWhiteSpace(v)?f:v;}
    private static string Safe(string s){if(string.IsNullOrWhiteSpace(s))return"Unnamed";var b=new StringBuilder();foreach(char c in s.Trim()){if(char.IsLetterOrDigit(c)||c=='_')b.Append(c);else b.Append('_');}if(b.Length==0)b.Append("Unnamed");if(char.IsDigit(b[0]))b.Insert(0,'_');return b.ToString();}
    private static string X(string s){return(s??"").Replace("'","&apos;");}
    private static bool Bool(string s){return s.Equals("true",StringComparison.OrdinalIgnoreCase)||s=="1"||s.Equals("yes",StringComparison.OrdinalIgnoreCase);}
    private static string NormalizeDirection(string s){s=(s??"").ToUpperInvariant();return s=="OUT"?"OUT":s=="INOUT"?"INOUT":"IN";}
    private static int Bits(string t){t=(t??"").ToLowerInvariant();if(t.Contains("64"))return 64;if(t.Contains("32"))return 32;if(t.Contains("16"))return 16;if(t=="boolean")return 8;return 8;}
    private static string CType(string t){return BaseBuiltin(t);}
    private static string BaseBuiltin(string t){string x=(t??"uint8").ToLowerInvariant();foreach(string b in new[]{"boolean","uint8","sint8","uint16","sint16","uint32","sint32","uint64","sint64","float32","float64"})if(x==b)return b;return"uint8";}
    private static HashSet<string> UsedBuiltins(XmlDocument m){var s=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(XmlElement d in m.SelectNodes("/ApplicationProject/DataTypes/DataType"))s.Add(BaseBuiltin(d.GetAttribute("CType")));foreach(XmlElement e in m.SelectNodes("/ApplicationProject/Elements/Element")){string t=e.GetAttribute("Type");if(IsBuiltin(t))s.Add(BaseBuiltin(t));}if(s.Count==0)s.Add("uint8");return s;}
    private static bool IsBuiltin(string t){string x=(t??"").ToLowerInvariant();return new[]{"boolean","uint8","sint8","uint16","sint16","uint32","sint32","uint64","sint64","float32","float64"}.Contains(x);}
    private static string InterfaceDest(XmlDocument m,string name){XmlElement x=m.SelectSingleNode("/ApplicationProject/Interfaces/Interface[@Name='"+X(name)+"']") as XmlElement;return x!=null&&x.GetAttribute("Kind").Equals("ClientServer",StringComparison.OrdinalIgnoreCase)?"CLIENT-SERVER-INTERFACE":"SENDER-RECEIVER-INTERFACE";}
    private static string PortInterface(XmlDocument m,string swc,string port){XmlElement x=m.SelectSingleNode("/ApplicationProject/Ports/Port[@Swc='"+X(swc)+"' and @Name='"+X(port)+"']") as XmlElement;return x==null?"UnknownInterface":x.GetAttribute("Interface");}
    private static string PortDest(XmlDocument m,string swc,string port){XmlElement x=m.SelectSingleNode("/ApplicationProject/Ports/Port[@Swc='"+X(swc)+"' and @Name='"+X(port)+"']") as XmlElement;string d=x==null?"R":x.GetAttribute("Direction").ToUpperInvariant();return d=="P"?"P-PORT-PROTOTYPE":d=="PR"?"PR-PORT-PROTOTYPE":"R-PORT-PROTOTYPE";}
    private static string SwcNode(string kind){kind=(kind??"").ToLowerInvariant();if(kind.Contains("sensor"))return"SENSOR-ACTUATOR-SW-COMPONENT-TYPE";if(kind.Contains("service"))return"SERVICE-SW-COMPONENT-TYPE";if(kind.Contains("complex"))return"COMPLEX-DEVICE-DRIVER-SW-COMPONENT-TYPE";if(kind.Contains("nvblock"))return"NV-BLOCK-SW-COMPONENT-TYPE";if(kind.Contains("parameter"))return"PARAMETER-SW-COMPONENT-TYPE";return"APPLICATION-SW-COMPONENT-TYPE";}
    private static string SwcKind(XmlDocument m,string swc){XmlElement x=m.SelectSingleNode("/ApplicationProject/Components/Swc[@Name='"+X(swc)+"']") as XmlElement;return x==null?"Application":x.GetAttribute("Kind");}
    private static string PrototypePortPath(XmlDocument m,string root,string comp,string inst,string port){XmlElement p=m.SelectSingleNode("/ApplicationProject/Prototypes/Prototype[@Composition='"+X(comp)+"' and @InstanceName='"+X(inst)+"']") as XmlElement;string swc=p==null?inst:p.GetAttribute("SwcType");return"/"+root+"/SwcTypes/"+Safe(swc)+"/"+Safe(port);}
}
