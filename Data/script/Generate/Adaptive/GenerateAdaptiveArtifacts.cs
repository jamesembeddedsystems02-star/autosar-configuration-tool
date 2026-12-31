using Ecuc.EcucBase.EBswmd; using Ecuc.EcucBase.EInstance; using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using System.Text.RegularExpressions; using System.Xml; using System.Windows.Forms;
class Script
{
 public void ScriptRun(EcucBswmdManager b,EcucInstanceManager i){try{string root=AppContext.BaseDirectory,p=Path.Combine(root,"Data","adaptive","AdaptiveProject.xml");if(!File.Exists(p))throw new FileNotFoundException("Create an Adaptive project first.",p);XmlDocument d=new XmlDocument();d.Load(p);XmlElement r=d.DocumentElement;string project=Id(A(r,"Name","AdaptiveProject")),o=Path.Combine(root,"Generated","AdaptivePlatform",project),ar=Path.Combine(o,"arxml"),man=Path.Combine(o,"manifests"),inc=Path.Combine(o,"src","include"),src=Path.Combine(o,"src","src");Directory.CreateDirectory(ar);Directory.CreateDirectory(man);Directory.CreateDirectory(inc);Directory.CreateDirectory(src);WriteArxml(d,Path.Combine(ar,project+"_Adaptive.arxml"));WriteManifests(d,man);WriteCpp(d,inc,src);WriteCmake(d,o);WriteReadme(d,o);MessageBox.Show("Adaptive AUTOSAR artifacts generated.\r\n\r\n"+o+"\r\n\r\nIncludes ARXML, execution/service/machine manifests and C++17 ara::com-style skeletons.","Adaptive Generation",MessageBoxButtons.OK,MessageBoxIcon.Information);}catch(Exception ex){Console.WriteLine(ex);MessageBox.Show(ex.Message,"Adaptive Generation Error",MessageBoxButtons.OK,MessageBoxIcon.Error);}}
 static void WriteArxml(XmlDocument m,string path)
 {
  string root=Id(A(m.DocumentElement,"Name","AdaptiveProject"));
  XmlWriterSettings s=new XmlWriterSettings{Indent=true,Encoding=new UTF8Encoding(false)};
  using(XmlWriter w=XmlWriter.Create(path,s))
  {
   w.WriteStartDocument();w.WriteStartElement("AUTOSAR","http://autosar.org/schema/r4.0");
   w.WriteAttributeString("xmlns","xsi",null,"http://www.w3.org/2001/XMLSchema-instance");
   w.WriteAttributeString("xsi","schemaLocation","http://www.w3.org/2001/XMLSchema-instance","http://autosar.org/schema/r4.0 "+SchemaFile(A(m.DocumentElement,"AutosarRelease","R24-11")));
   w.WriteStartElement("AR-PACKAGES");w.WriteStartElement("AR-PACKAGE");E(w,"SHORT-NAME",root);
   w.WriteStartElement("ELEMENTS");
   foreach(string t in UsedTypes(m)){w.WriteStartElement("STD-CPP-IMPLEMENTATION-DATA-TYPE");E(w,"SHORT-NAME",TypeId(t));E(w,"CATEGORY","VALUE");w.WriteEndElement();}
   foreach(XmlElement si in m.SelectNodes("/AdaptiveProject/ServiceInterface"))
   {
    w.WriteStartElement("SERVICE-INTERFACE");E(w,"SHORT-NAME",Id(si.GetAttribute("Name")));Desc(w,"SOME/IP service "+si.GetAttribute("ServiceId"));
    E(w,"MAJOR-VERSION",A(si,"MajorVersion","1"));
    E(w,"MINOR-VERSION",A(si,"MinorVersion","0"));
    XmlNodeList events=si.SelectNodes("Event"),fields=si.SelectNodes("Field"),methods=si.SelectNodes("Method");
    if(events.Count>0){w.WriteStartElement("EVENTS");foreach(XmlElement x in events){w.WriteStartElement("VARIABLE-DATA-PROTOTYPE");E(w,"SHORT-NAME",Id(x.GetAttribute("Name")));Desc(w,"SOME/IP event "+x.GetAttribute("EventId"));TypeRef(w,root,x.GetAttribute("DataType"));w.WriteEndElement();}w.WriteEndElement();}
    if(fields.Count>0){w.WriteStartElement("FIELDS");foreach(XmlElement x in fields){w.WriteStartElement("FIELD");E(w,"SHORT-NAME",Id(x.GetAttribute("Name")));Desc(w,"SOME/IP getter "+x.GetAttribute("GetterId")+", setter "+x.GetAttribute("SetterId")+", notifier "+x.GetAttribute("NotifierId"));TypeRef(w,root,x.GetAttribute("DataType"));E(w,"HAS-GETTER",Has(x,"GetterId"));E(w,"HAS-NOTIFIER",Has(x,"NotifierId"));E(w,"HAS-SETTER",Has(x,"SetterId"));w.WriteEndElement();}w.WriteEndElement();}
    if(methods.Count>0){w.WriteStartElement("METHODS");foreach(XmlElement x in methods){w.WriteStartElement("CLIENT-SERVER-OPERATION");E(w,"SHORT-NAME",Id(x.GetAttribute("Name")));Desc(w,"SOME/IP method "+x.GetAttribute("MethodId"));string q=Type(x.GetAttribute("RequestType")),p=Type(x.GetAttribute("ResponseType"));if(q!="void"||p!="void"){w.WriteStartElement("ARGUMENTS");Argument(w,root,"request",q,"IN");Argument(w,root,"response",p,"OUT");w.WriteEndElement();}w.WriteEndElement();}w.WriteEndElement();}
    w.WriteEndElement();
   }
   foreach(XmlElement x in m.SelectNodes("/AdaptiveProject/Executable")){w.WriteStartElement("EXECUTABLE");E(w,"SHORT-NAME",Id(x.GetAttribute("Name")));E(w,"CATEGORY","APPLICATION_LEVEL");w.WriteEndElement();}
   w.WriteEndDocument();
  }
 }
 static string SchemaFile(string release){switch(release.Trim().ToUpperInvariant()){case"R23-11":return"AUTOSAR_00052.xsd";case"R22-11":return"AUTOSAR_00051.xsd";case"R21-11":return"AUTOSAR_00050.xsd";case"R20-11":return"AUTOSAR_00049.xsd";case"R19-11":return"AUTOSAR_00048.xsd";default:return"AUTOSAR_00053.xsd";}}
 static SortedSet<string> UsedTypes(XmlDocument m){var t=new SortedSet<string>(StringComparer.Ordinal);foreach(XmlNode a in m.SelectNodes("/AdaptiveProject/ServiceInterface/*/@DataType|/AdaptiveProject/ServiceInterface/Method/@RequestType|/AdaptiveProject/ServiceInterface/Method/@ResponseType"))if(Type(a.Value)!="void")t.Add(Type(a.Value));return t;}
 static string TypeId(string t){return Id(t.StartsWith("std::")?t.Substring(5):t);}
 static void TypeRef(XmlWriter w,string root,string t){w.WriteStartElement("TYPE-TREF");w.WriteAttributeString("DEST","STD-CPP-IMPLEMENTATION-DATA-TYPE");w.WriteString("/"+root+"/"+TypeId(Type(t)));w.WriteEndElement();}
 static void Argument(XmlWriter w,string root,string name,string type,string direction){if(type=="void")return;w.WriteStartElement("ARGUMENT-DATA-PROTOTYPE");E(w,"SHORT-NAME",name);TypeRef(w,root,type);E(w,"DIRECTION",direction);w.WriteEndElement();}
 static void Desc(XmlWriter w,string text){w.WriteStartElement("DESC");w.WriteStartElement("L-2");w.WriteAttributeString("L","EN");w.WriteString(text);w.WriteEndElement();w.WriteEndElement();}
 static string Has(XmlElement e,string id){return string.IsNullOrWhiteSpace(e.GetAttribute(id))?"false":"true";}
 static void WriteManifests(XmlDocument m,string dir){XmlElement r=m.DocumentElement;var machine=new StringBuilder();machine.Append("{\n  \"schemaVersion\": 1,\n  \"machine\": \"").Append(J(A(r,"Machine","Machine"))).Append("\",\n  \"target\": \"").Append(J(A(r,"Target","Linux_x86_64"))).Append("\",\n  \"networkInterface\": \"").Append(J(A(r,"NetworkInterface","eth0"))).Append("\"\n}\n");File.WriteAllText(Path.Combine(dir,"machine_manifest.json"),machine.ToString(),new UTF8Encoding(false));
 var exec=new StringBuilder("{\n  \"executables\": [\n");int n=0;foreach(XmlElement x in m.SelectNodes("/AdaptiveProject/Executable")){if(n++>0)exec.Append(",\n");exec.Append("    {\"name\": \"").Append(J(x.GetAttribute("Name"))).Append("\", \"binary\": \"").Append(J(x.GetAttribute("Binary"))).Append("\", \"startup\": \"").Append(J(x.GetAttribute("Startup"))).Append("\", \"restart\": \"").Append(J(x.GetAttribute("Restart"))).Append("\", \"terminationTimeoutMs\": ").Append(Num(x.GetAttribute("TerminationTimeoutMs"),5000)).Append("}");}exec.Append("\n  ]\n}\n");File.WriteAllText(Path.Combine(dir,"execution_manifest.json"),exec.ToString(),new UTF8Encoding(false));
 var svc=new StringBuilder("{\n  \"serviceInstances\": [\n");n=0;foreach(XmlElement x in m.SelectNodes("/AdaptiveProject/ServiceInstance")){if(n++>0)svc.Append(",\n");svc.Append("    {\"interface\": \"").Append(J(x.GetAttribute("Interface"))).Append("\", \"instance\": \"").Append(J(x.GetAttribute("Instance"))).Append("\", \"serviceId\": \"").Append(J(ServiceId(m,x.GetAttribute("Interface")))).Append("\", \"instanceId\": \"").Append(J(x.GetAttribute("InstanceId"))).Append("\", \"role\": \"").Append(J(x.GetAttribute("Role"))).Append("\", \"address\": \"").Append(J(x.GetAttribute("UnicastAddress"))).Append("\", \"port\": ").Append(Num(x.GetAttribute("Port"),30509)).Append(", \"protocol\": \"").Append(J(x.GetAttribute("Protocol"))).Append("\"}");}svc.Append("\n  ]\n}\n");File.WriteAllText(Path.Combine(dir,"service_instance_manifest.json"),svc.ToString(),new UTF8Encoding(false));}
 // Contract of one service. The proxy is the client side, the skeleton the server side.
 // Field members are named Field_Get etc. so that they cannot clash with methods.
 static string ServiceClass(XmlElement si,bool proxy)
 {
  string c=Id(si.GetAttribute("Name"))+(proxy?"Proxy":"Skeleton");var s=new StringBuilder("class "+c+" {\npublic:\n    virtual ~"+c+"() = default;\n");
  s.Append(proxy?"    virtual bool StartFindService() = 0;\n    virtual void StopFindService() = 0;\n":"    virtual bool OfferService() = 0;\n    virtual void StopOfferService() = 0;\n");
  foreach(XmlElement x in si.SelectNodes("Method")){string q=Type(x.GetAttribute("RequestType")),p=Type(x.GetAttribute("ResponseType"));s.Append("    virtual "+(proxy?"std::future<"+p+">":p)+" "+Id(x.GetAttribute("Name"))+"("+(q=="void"?"":q+" request")+") = 0;\n");}
  foreach(XmlElement x in si.SelectNodes("Event")){string n=Id(x.GetAttribute("Name"));Notification(s,"Subscribe"+n,"Unsubscribe"+n,"Send"+n,Type(x.GetAttribute("DataType")),proxy);}
  foreach(XmlElement x in si.SelectNodes("Field"))
  {
   string n=Id(x.GetAttribute("Name")),t=Type(x.GetAttribute("DataType")),r=proxy?"std::future<"+t+">":t;
   if(!string.IsNullOrWhiteSpace(x.GetAttribute("GetterId")))s.Append("    virtual "+r+" "+n+"_Get() = 0;\n");
   if(!string.IsNullOrWhiteSpace(x.GetAttribute("SetterId")))s.Append("    virtual "+r+" "+n+"_Set("+t+" value) = 0;\n");
   if(!string.IsNullOrWhiteSpace(x.GetAttribute("NotifierId")))Notification(s,n+"_Subscribe",n+"_Unsubscribe",n+"_Notify",t,proxy);
  }
  return s.Append("};\n\n").ToString();
 }
 static void Notification(StringBuilder s,string subscribe,string unsubscribe,string send,string type,bool proxy)
 {
  if(proxy)s.Append("    virtual void "+subscribe+"(std::function<void("+type+")> handler) = 0;\n    virtual void "+unsubscribe+"() = 0;\n");
  else s.Append("    virtual void "+send+"("+type+" value) = 0;\n");
 }
 static string ServiceHeader(XmlDocument m,bool skeletons,bool proxies)
 {
  string ns=string.Join("::",A(m.DocumentElement,"Namespace","adaptive").Split(new[]{"::"},StringSplitOptions.RemoveEmptyEntries).Select(x=>Id(x.Trim())).ToArray());
  var h=new StringBuilder("#pragma once\n#include <cstdint>\n#include <functional>\n#include <future>\n#include <string>\n#include <vector>\n// Generated API-neutral contracts. Bind these adapters to your vendor ara::com implementation.\nnamespace "+ns+" {\n\n");
  foreach(XmlElement si in m.SelectNodes("/AdaptiveProject/ServiceInterface")){if(skeletons)h.Append(ServiceClass(si,false));if(proxies)h.Append(ServiceClass(si,true));}
  return h.Append("} // namespace "+ns+"\n").ToString();
 }
 static void WriteCpp(XmlDocument m,string inc,string src){File.WriteAllText(Path.Combine(inc,"AdaptiveServices.hpp"),ServiceHeader(m,true,true),new UTF8Encoding(false));
 var cxx=new StringBuilder("#include \"AdaptiveServices.hpp\"\n#include <atomic>\n#include <csignal>\n#include <chrono>\n#include <thread>\n// Replace this lifecycle shim with ara::exec::ExecutionClient and ara::log in the target SDK.\nstatic std::atomic_bool running{true};\nstatic void stop(int){ running=false; }\nint main(){ std::signal(SIGTERM,stop); std::signal(SIGINT,stop); /* Report Running; offer configured services. */ while(running) std::this_thread::sleep_for(std::chrono::milliseconds(100)); /* Stop offers; report Terminating. */ return 0; }\n");File.WriteAllText(Path.Combine(src,"main.cpp"),cxx.ToString(),new UTF8Encoding(false));}
 static void WriteCmake(XmlDocument m,string o){string bin="adaptive_app";XmlElement e=m.SelectSingleNode("/AdaptiveProject/Executable") as XmlElement;if(e!=null)bin=Id(e.GetAttribute("Binary"));string s="cmake_minimum_required(VERSION 3.16)\nproject("+bin+" LANGUAGES CXX)\nset(CMAKE_CXX_STANDARD 17)\nset(CMAKE_CXX_STANDARD_REQUIRED ON)\nadd_executable("+bin+" src/src/main.cpp)\ntarget_include_directories("+bin+" PRIVATE src/include)\n# Add vendor Adaptive AUTOSAR SDK packages and ara::com/exec/log libraries here.\n";File.WriteAllText(Path.Combine(o,"CMakeLists.txt"),s,new UTF8Encoding(false));}
 static void WriteReadme(XmlDocument m,string o){string s="# Generated Adaptive AUTOSAR workspace\n\nGenerated from `Data/adaptive/AdaptiveProject.xml`.\n\n- `arxml/`: service-interface and executable exchange model\n- `manifests/`: machine, execution, and service-instance deployment descriptors\n- `src/`: C++17 API-neutral skeletons ready for binding to a vendor Adaptive SDK\n\n## Build smoke test\n\n```sh\ncmake -S . -B build\ncmake --build build\n```\n\n## Production boundary\n\nThe generated C++ intentionally does not fake a proprietary `ara::com`, `ara::exec`, or `ara::log` runtime. Map the generated contracts and JSON descriptors to the exact manifest schema and generated APIs of your licensed Adaptive AUTOSAR stack, then validate on the target POSIX platform.\n";File.WriteAllText(Path.Combine(o,"README.md"),s,new UTF8Encoding(false));}
 static string ServiceId(XmlDocument m,string n){XmlElement x=m.SelectSingleNode("/AdaptiveProject/ServiceInterface[@Name='"+(n??"").Replace("'","")+"']") as XmlElement;return x==null?"":x.GetAttribute("ServiceId");}
 static string Type(string x){return string.IsNullOrWhiteSpace(x)?"std::uint8_t":x;}
 static string Id(string x){string y=Regex.Replace(x??"","[^A-Za-z0-9_]","_");if(y.Length==0)y="Unnamed";if(char.IsDigit(y[0]))y="_"+y;return y;}
 static string A(XmlElement e,string n,string f){string x=e==null?"":e.GetAttribute(n);return string.IsNullOrWhiteSpace(x)?f:x;}
 static string J(string x){return(x??"").Replace("\\","\\\\").Replace("\"","\\\"").Replace("\r"," ").Replace("\n"," ");}
 static int Num(string x,int f){int n;return int.TryParse(x,out n)?n:f;}
 static void E(XmlWriter w,string n,string v){w.WriteElementString(n,v??"");}
}
