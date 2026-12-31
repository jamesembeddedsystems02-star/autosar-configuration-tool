using Ecuc.EcucBase.EBswmd; using Ecuc.EcucBase.EInstance; using System; using System.Collections.Generic; using System.IO; using System.Xml; using System.Windows.Forms;
class Script
{
 public void ScriptRun(EcucBswmdManager b,EcucInstanceManager i){string p=Path.Combine(AppContext.BaseDirectory,"Data","adaptive","AdaptiveProject.xml");var errors=new List<string>();var warnings=new List<string>();try{XmlDocument d=new XmlDocument();d.Load(p);XmlElement r=d.DocumentElement;if(r==null||r.Name!="AdaptiveProject")errors.Add("Root must be AdaptiveProject.");Req(r,new[]{"Name","AutosarRelease","Namespace","Target","Machine"},errors);
  var services=new HashSet<int>();var instances=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(XmlElement s in d.SelectNodes("/AdaptiveProject/ServiceInterface"))
  {
   string svc=s.GetAttribute("Name");Req(s,new[]{"Name","ServiceId","MajorVersion","MinorVersion"},errors);CheckId(svc,"ServiceId",s,services,0,0xFFFF,errors);
   // Method and event IDs share one number space inside each service.
   var ids=new HashSet<int>();
   foreach(XmlNode node in s.ChildNodes)
   {
    XmlElement x=node as XmlElement;if(x==null)continue;Req(x,new[]{"Name"},errors);string at=svc+"/"+x.GetAttribute("Name");
    if(x.Name=="Method"){CheckId(at,"MethodId",x,ids,0,0x7FFF,errors);CheckType(at,"RequestType",x,errors);CheckType(at,"ResponseType",x,errors);}
    else if(x.Name=="Event"){CheckId(at,"EventId",x,ids,0x8000,0xFFFE,errors);CheckType(at,"DataType",x,errors);}
    else if(x.Name=="Field")
    {
     string[] parts={"GetterId","SetterId","NotifierId"};bool any=false;
     foreach(string id in parts)if(!string.IsNullOrWhiteSpace(x.GetAttribute(id))){any=true;CheckId(at,id,x,ids,id=="NotifierId"?0x8000:0,id=="NotifierId"?0xFFFE:0x7FFF,errors);}
     if(!any)errors.Add(at+" needs a getter, setter or notifier ID.");CheckType(at,"DataType",x,errors);
    }
    else errors.Add("Unsupported service element "+x.Name+".");
   }
  }
  foreach(XmlElement x in d.SelectNodes("/AdaptiveProject/ServiceInstance")){Req(x,new[]{"Interface","Instance","InstanceId","Role","UnicastAddress","Port","Protocol"},errors);if(!instances.Add(x.GetAttribute("Interface")+"/"+ParseId(x.GetAttribute("InstanceId"))))errors.Add("Duplicate instance ID "+x.GetAttribute("InstanceId")+" for interface "+x.GetAttribute("Interface"));int port;if(!int.TryParse(x.GetAttribute("Port"),out port)||port<1||port>65535)errors.Add("Invalid transport port for "+x.GetAttribute("Instance"));if(d.SelectSingleNode("/AdaptiveProject/ServiceInterface[@Name='"+x.GetAttribute("Interface").Replace("'","")+"']")==null)errors.Add("Service instance references unknown interface "+x.GetAttribute("Interface"));}if(d.SelectNodes("/AdaptiveProject/Executable").Count==0)errors.Add("At least one Executable is required.");foreach(XmlElement x in d.SelectNodes("/AdaptiveProject/Executable"))Req(x,new[]{"Name","Binary","Startup","Restart","TerminationTimeoutMs"},errors);if(r.GetAttribute("Target").IndexOf("TC375",StringComparison.OrdinalIgnoreCase)>=0)warnings.Add("TC375 is normally a Classic AUTOSAR MCU. Select a POSIX/Linux target for Adaptive deployment.");}catch(Exception ex){errors.Add(ex.Message);}string text="Adaptive AUTOSAR validation\r\n\r\nErrors: "+errors.Count+"\r\nWarnings: "+warnings.Count+"\r\n";foreach(string x in errors)text+="\r\nERROR: "+x;foreach(string x in warnings)text+="\r\nWARNING: "+x;Console.WriteLine(text);MessageBox.Show(text,errors.Count==0?"Validation passed":"Validation failed",MessageBoxButtons.OK,errors.Count==0?MessageBoxIcon.Information:MessageBoxIcon.Error);}
 static void Req(XmlElement e,string[] a,List<string> z){if(e==null){z.Add("Missing element.");return;}foreach(string n in a)if(string.IsNullOrWhiteSpace(e.GetAttribute(n)))z.Add(e.Name+" is missing "+n+".");}
 static int ParseId(string v){v=(v??"").Trim();int q;string x=v.StartsWith("0x",StringComparison.OrdinalIgnoreCase)?v.Substring(2):v;return int.TryParse(x,System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture,out q)?q:-1;}
 static void CheckId(string at,string n,XmlElement x,HashSet<int> used,int min,int max,List<string> e){string v=x.GetAttribute(n);int id=ParseId(v);if(id<min||id>max)e.Add(at+": "+n+" must be 0x"+min.ToString("X4")+"..0x"+max.ToString("X4")+", but is '"+v+"'.");else if(!used.Add(id))e.Add(at+": "+n+" "+v+" is already used.");}
 static void CheckType(string at,string n,XmlElement x,List<string> e){string v=x.GetAttribute(n);if(!string.IsNullOrWhiteSpace(v)&&!System.Text.RegularExpressions.Regex.IsMatch(v,@"\A[A-Za-z_][A-Za-z0-9_:<>, ]*\z"))e.Add(at+": "+n+" '"+v+"' is not a C++ type.");}
}
