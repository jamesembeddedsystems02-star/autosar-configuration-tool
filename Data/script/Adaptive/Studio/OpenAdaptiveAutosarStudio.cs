using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Windows.Forms;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        AdaptiveStudioWindow window;
        try{window=new AdaptiveStudioWindow();}
        catch(Exception ex){MessageBox.Show("The Adaptive project could not be read. Nothing was changed.\r\n\r\n"+ex.Message,"Adaptive AUTOSAR Studio",MessageBoxButtons.OK,MessageBoxIcon.Error);return;}
        using(window)window.ShowDialog();
    }
}

class AdaptiveStudioWindow : Form
{
    readonly string path=Path.Combine(AppContext.BaseDirectory,"Data","adaptive","AdaptiveProject.xml");
    readonly string catalogPath=Path.Combine(AppContext.BaseDirectory,"Data","adaptive","AdaptiveModuleCatalog.xml");
    readonly TreeView tree=new TreeView{Dock=DockStyle.Fill,HideSelection=false};
    readonly PropertyGrid grid=new PropertyGrid{Dock=DockStyle.Fill,HelpVisible=true};
    readonly DataGridView table=new DataGridView{Dock=DockStyle.Fill,AutoGenerateColumns=true,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,AllowUserToAddRows=false};
    readonly RichTextBox log=new RichTextBox{Dock=DockStyle.Fill,ReadOnly=true,BackColor=Color.FromArgb(24,29,36),ForeColor=Color.Gainsboro,Font=new Font("Consolas",9)};
    XmlDocument model=new XmlDocument();
    XmlDocument catalog=new XmlDocument();
    BindingList<ComponentRow> rows=new BindingList<ComponentRow>();
    string savedState="";
    readonly List<ModuleItem> modules=new List<ModuleItem>();
    readonly ToolStripComboBox generator=new ToolStripComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=220};

    public AdaptiveStudioWindow()
    {
        Text="Adaptive AUTOSAR Studio — Dedicated Platform Interface";Width=1450;Height=900;StartPosition=FormStartPosition.CenterScreen;MinimumSize=new Size(1050,650);
        BuildModules();
        ToolStrip tools=new ToolStrip{GripStyle=ToolStripGripStyle.Hidden};
        tools.Items.Add("Save",null,(s,e)=>Save());tools.Items.Add(new ToolStripSeparator());
        tools.Items.Add("+ Adaptive Component",null,(s,e)=>AddComponent());tools.Items.Add("+ Service Interface",null,(s,e)=>AddService());tools.Items.Add("+ Method",null,(s,e)=>AddMember("Method"));tools.Items.Add("+ Event",null,(s,e)=>AddMember("Event"));tools.Items.Add("+ Field",null,(s,e)=>AddMember("Field"));tools.Items.Add("+ Service Instance",null,(s,e)=>AddInstance());tools.Items.Add("+ Executable",null,(s,e)=>AddExecutable());tools.Items.Add(new ToolStripSeparator());
        tools.Items.Add("Validate",null,(s,e)=>ValidateModel());tools.Items.Add(new ToolStripSeparator());tools.Items.Add(new ToolStripLabel("Code generation:"));generator.Items.AddRange(new object[]{"Complete C++17 Adaptive App","ara::com Skeleton Only","ara::com Proxy Only","Configuration Header Only","Manifests Only"});generator.SelectedIndex=0;tools.Items.Add(generator);tools.Items.Add("Generate C++",null,(s,e)=>GenerateCpp());
        SplitContainer main=new SplitContainer{Dock=DockStyle.Fill,SplitterDistance=330};SplitContainer right=new SplitContainer{Dock=DockStyle.Fill,Orientation=Orientation.Horizontal,SplitterDistance=580};SplitContainer edit=new SplitContainer{Dock=DockStyle.Fill,SplitterDistance=760};
        TabControl tabs=new TabControl{Dock=DockStyle.Fill};TabPage comp=new TabPage("Adaptive Components");comp.Controls.Add(table);TabPage arch=new TabPage("Platform Architecture");arch.Controls.Add(Architecture());tabs.TabPages.Add(comp);tabs.TabPages.Add(arch);
        edit.Panel1.Controls.Add(tabs);edit.Panel2.Controls.Add(grid);right.Panel1.Controls.Add(edit);right.Panel2.Controls.Add(log);main.Panel1.Controls.Add(tree);main.Panel2.Controls.Add(right);Controls.Add(main);Controls.Add(tools);
        tree.AfterSelect+=(s,e)=>{if(e.Node.Tag!=null)grid.SelectedObject=e.Node.Tag;};table.SelectionChanged+=(s,e)=>{if(table.CurrentRow!=null&&table.CurrentRow.DataBoundItem!=null)grid.SelectedObject=table.CurrentRow.DataBoundItem;};FormClosing+=(s,e)=>{if(!ConfirmClose())e.Cancel=true;};LoadModel();
    }

    Control Architecture()
    {
        Panel p=new Panel{Dock=DockStyle.Fill,AutoScroll=true,BackColor=Color.White};string[] a={"Adaptive Applications + Adaptive Software Components","ARA APIs: core · com · exec · log · diag · per · crypto · phm · ucm · iam","Adaptive Platform Functional Clusters","POSIX OS · Networking · Hardware / Hypervisor"};
        for(int i=0;i<a.Length;i++)p.Controls.Add(new Label{Left=55,Top=45+i*105,Width=620,Height=68,Text=a[i],TextAlign=ContentAlignment.MiddleCenter,Font=new Font("Segoe UI",11,FontStyle.Bold),BackColor=i==0?Color.FromArgb(35,105,175):Color.FromArgb(225,235,245),ForeColor=i==0?Color.White:Color.Black,BorderStyle=BorderStyle.FixedSingle});return p;
    }

    void LoadModel()
    {
        catalog.Load(catalogPath);
        if(File.Exists(path)){model.Load(path);if(model.DocumentElement.Name!="AdaptiveProject")throw new InvalidDataException(path+" is not an Adaptive project.");}
        else{model.AppendChild(model.CreateXmlDeclaration("1.0","utf-8",null));XmlElement r=model.CreateElement("AdaptiveProject");r.SetAttribute("Name","AdaptiveVehiclePlatform");r.SetAttribute("AutosarRelease","R24-11");r.SetAttribute("Namespace","globalscalar::adaptive");r.SetAttribute("Target","Linux_x86_64");r.SetAttribute("Machine","VehicleHpc");model.AppendChild(r);}
        rows.Clear();foreach(XmlElement x in model.SelectNodes("/AdaptiveProject/Components/AdaptiveComponent"))rows.Add(new ComponentRow{Name=x.GetAttribute("Name"),Kind=x.GetAttribute("Kind"),Executable=x.GetAttribute("Executable"),Language=x.GetAttribute("Language"),ProvidedServices=x.GetAttribute("ProvidedServices"),RequiredServices=x.GetAttribute("RequiredServices")});
        if(rows.Count==0)rows.Add(new ComponentRow{Name="VehicleControlComponent",Kind="AdaptiveApplicationSwComponentType",Executable=First("/AdaptiveProject/Executable","Name","VehicleStateApp"),Language="C++17",ProvidedServices=First("/AdaptiveProject/ServiceInterface","Name","VehicleState")});
        table.DataSource=rows;BuildTree();savedState=State();Write("Adaptive project loaded: "+path);
    }

    void BuildTree()
    {
        tree.BeginUpdate();tree.Nodes.Clear();TreeNode root=N(A(model.DocumentElement,"Name","Adaptive Project"),new XmlAttributes(model.DocumentElement));
        TreeNode app=N("Application Design",null);TreeNode cs=N("Adaptive Software Components",null);foreach(ComponentRow c in rows)cs.Nodes.Add(N(c.Name,c));app.Nodes.Add(cs);app.Nodes.Add(XmlGroup("Service Interfaces","/AdaptiveProject/ServiceInterface","Name"));app.Nodes.Add(XmlGroup("Service Instances","/AdaptiveProject/ServiceInstance","Instance"));app.Nodes.Add(XmlGroup("Executables & Processes","/AdaptiveProject/Executable","Name"));root.Nodes.Add(app);
        TreeNode cfg=N("Adaptive Platform Modules & Parameters",null);foreach(XmlElement m in catalog.SelectNodes("/AdaptiveModuleCatalog/Module")){TreeNode mn=N(m.GetAttribute("Name"),new CatalogInfo(m));foreach(XmlElement sm in m.SelectNodes("SubModule")){TreeNode sn=N(sm.GetAttribute("Name"),new CatalogInfo(sm));foreach(XmlElement p in sm.SelectNodes("Parameter"))sn.Nodes.Add(N(p.GetAttribute("Name"),new CatalogParameter(p)));mn.Nodes.Add(sn);}cfg.Nodes.Add(mn);}root.Nodes.Add(cfg);tree.Nodes.Add(root);root.Expand();app.Expand();cfg.Expand();tree.EndUpdate();
    }

    TreeNode XmlGroup(string title,string xpath,string attr){TreeNode n=N(title,null);foreach(XmlElement x in model.SelectNodes(xpath))n.Nodes.Add(XmlNodeOf(x,attr));return n;}
    static TreeNode XmlNodeOf(XmlElement x,string attr){TreeNode n=N(A(x,attr,x.Name),new XmlAttributes(x));foreach(XmlNode c in x.ChildNodes){XmlElement e=c as XmlElement;if(e!=null)n.Nodes.Add(XmlNodeOf(e,"Name"));}return n;}
    static TreeNode N(string t,object o){return new TreeNode(t){Tag=o};}
    // Everything that Save writes, so that unsaved changes can be detected.
    string State()
    {
        table.EndEdit();XmlElement r=model.DocumentElement;XmlElement c=r.SelectSingleNode("Components") as XmlElement;if(c==null){c=model.CreateElement("Components");r.AppendChild(c);}c.RemoveAll();
        foreach(ComponentRow x in rows){XmlElement e=model.CreateElement("AdaptiveComponent");e.SetAttribute("Name",x.Name);e.SetAttribute("Kind",x.Kind);e.SetAttribute("Executable",x.Executable);e.SetAttribute("Language",x.Language);e.SetAttribute("ProvidedServices",x.ProvidedServices??"");e.SetAttribute("RequiredServices",x.RequiredServices??"");c.AppendChild(e);}
        return model.OuterXml+catalog.OuterXml;
    }
    bool Save()
    {
        try{string state=State();Directory.CreateDirectory(Path.GetDirectoryName(path));WriteFile(model,path);WriteFile(catalog,catalogPath);savedState=state;Write("Saved Adaptive components, modules, submodules and configuration parameters.");return true;}
        catch(Exception ex){MessageBox.Show(ex.Message,"Save Error",MessageBoxButtons.OK,MessageBoxIcon.Error);return false;}
    }
    // Writes to a second file first, so that a failed write cannot damage the project.
    static void WriteFile(XmlDocument d,string target){string temp=target+".tmp";d.Save(temp);File.Copy(temp,target,true);File.Delete(temp);}
    bool ConfirmClose()
    {
        if(State()==savedState)return true;
        DialogResult answer=MessageBox.Show("The Adaptive project has unsaved changes. Save them now?","Adaptive AUTOSAR Studio",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Warning);
        return answer==DialogResult.No||answer==DialogResult.Yes&&Save();
    }
    void AddComponent(){string n=Ask("Adaptive component name","NewAdaptiveComponent");if(n==null)return;rows.Add(new ComponentRow{Name=n,Kind="AdaptiveApplicationSwComponentType",Executable=First("/AdaptiveProject/Executable","Name","VehicleStateApp"),Language="C++17"});BuildTree();}
    void AddService(){string n=Ask("Service interface name","NewService");if(n==null)return;XmlElement x=model.CreateElement("ServiceInterface");x.SetAttribute("Name",n);x.SetAttribute("ServiceId",Next("/AdaptiveProject/ServiceInterface","ServiceId",0x1200));x.SetAttribute("MajorVersion","1");x.SetAttribute("MinorVersion","0");model.DocumentElement.AppendChild(x);BuildTree();}
    // Adds to the service interface selected in the tree, or to the one that contains the selection.
    void AddMember(string kind)
    {
        XmlElement service=null;for(TreeNode n=tree.SelectedNode;n!=null&&service==null;n=n.Parent){XmlAttributes a=n.Tag as XmlAttributes;if(a!=null&&a.Element.Name=="ServiceInterface")service=a.Element;}
        if(service==null){MessageBox.Show("Select a service interface in the tree first.","Add "+kind);return;}
        string name=Ask(kind+" name","New"+kind);if(name==null)return;XmlElement x=model.CreateElement(kind);x.SetAttribute("Name",name);
        if(kind=="Method"){x.SetAttribute("MethodId",NextMemberId(service,1));x.SetAttribute("RequestType","uint8_t");x.SetAttribute("ResponseType","bool");}
        else if(kind=="Event"){x.SetAttribute("EventId",NextMemberId(service,0x8001));x.SetAttribute("DataType","uint8_t");x.SetAttribute("EventGroupId","0x0001");x.SetAttribute("CycleMs","100");}
        else{service.AppendChild(x);x.SetAttribute("GetterId",NextMemberId(service,1));x.SetAttribute("SetterId",NextMemberId(service,1));x.SetAttribute("NotifierId",NextMemberId(service,0x8001));x.SetAttribute("DataType","uint8_t");}
        service.AppendChild(x);BuildTree();tree.SelectedNode=FindNode(tree.Nodes,x);
    }
    static TreeNode FindNode(TreeNodeCollection nodes,XmlElement x){foreach(TreeNode n in nodes){XmlAttributes a=n.Tag as XmlAttributes;if(a!=null&&a.Element==x)return n;TreeNode f=FindNode(n.Nodes,x);if(f!=null)return f;}return null;}
    static string NextMemberId(XmlElement service,int start)
    {
        HashSet<int> used=new HashSet<int>();foreach(XmlAttribute a in service.SelectNodes("*/@MethodId|*/@EventId|*/@GetterId|*/@SetterId|*/@NotifierId")){int v;string t=a.Value.Trim();if(int.TryParse(t.StartsWith("0x",StringComparison.OrdinalIgnoreCase)?t.Substring(2):t,System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture,out v))used.Add(v);}
        int id=start;while(used.Contains(id))id++;return "0x"+id.ToString("X4");
    }
    void AddInstance(){string n=Ask("Service instance name","NewServiceInstance");if(n==null)return;XmlElement x=model.CreateElement("ServiceInstance");x.SetAttribute("Interface",First("/AdaptiveProject/ServiceInterface","Name",""));x.SetAttribute("Instance",n);x.SetAttribute("InstanceId",Next("/AdaptiveProject/ServiceInstance","InstanceId",1));x.SetAttribute("Role","Provided");x.SetAttribute("UnicastAddress","127.0.0.1");x.SetAttribute("Port","30509");x.SetAttribute("Protocol","UDP");model.DocumentElement.AppendChild(x);BuildTree();}
    void AddExecutable(){string n=Ask("Executable name","NewExecutable");if(n==null)return;XmlElement x=model.CreateElement("Executable");x.SetAttribute("Name",n);x.SetAttribute("Binary",n.ToLowerInvariant());x.SetAttribute("Startup","Auto");x.SetAttribute("Restart","OnFailure");x.SetAttribute("TerminationTimeoutMs","5000");model.DocumentElement.AppendChild(x);BuildTree();}
    List<string> ValidateModel(bool show=true){List<string> e=new List<string>();if(rows.Count==0)e.Add("At least one Adaptive component is required.");if(model.SelectNodes("/AdaptiveProject/ServiceInterface").Count==0)e.Add("At least one service interface is required.");if(model.SelectNodes("/AdaptiveProject/Executable").Count==0)e.Add("At least one executable is required.");foreach(ComponentRow c in rows)if(model.SelectSingleNode("/AdaptiveProject/Executable[@Name='"+(c.Executable??"").Replace("'","")+"']")==null)e.Add(c.Name+" references unknown executable "+c.Executable);foreach(XmlElement p in catalog.SelectNodes("//Parameter")){string name=((XmlElement)p.ParentNode.ParentNode).GetAttribute("Name")+"/"+((XmlElement)p.ParentNode).GetAttribute("Name")+"/"+p.GetAttribute("Name"),v=p.GetAttribute("Value");if(p.GetAttribute("Required")=="true"&&string.IsNullOrWhiteSpace(v))e.Add(name+" is required.");long n,min,max;if((p.GetAttribute("Type")=="int"||p.GetAttribute("Type")=="int64")&&long.TryParse(v,out n)){if(long.TryParse(p.GetAttribute("Min"),out min)&&n<min)e.Add(name+" is below minimum "+min);if(long.TryParse(p.GetAttribute("Max"),out max)&&n>max)e.Add(name+" exceeds maximum "+max);}string allowed=p.GetAttribute("Allowed");if(!string.IsNullOrWhiteSpace(allowed)&&!allowed.Split('|').Contains(v))e.Add(name+" must be one of "+allowed);}string t=e.Count==0?"VALIDATION PASSED — components and "+catalog.SelectNodes("//Parameter").Count+" configuration parameters are valid.":"VALIDATION FAILED\r\n- "+string.Join("\r\n- ",e.ToArray());Write(t);if(show)MessageBox.Show(t,"Adaptive AUTOSAR Validation",MessageBoxButtons.OK,e.Count==0?MessageBoxIcon.Information:MessageBoxIcon.Error);return e;}

    void GenerateCpp()
    {
        if(ValidateModel(false).Count!=0){MessageBox.Show("Correct validation errors before generation.","Adaptive C++ Generation",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}if(!Save())return;string project=A(model.DocumentElement,"Name","AdaptiveProject"),dir=Path.Combine(AppContext.BaseDirectory,"Generated","AdaptivePlatform",Safe(project),"cpp");Directory.CreateDirectory(dir);string mode=generator.SelectedItem==null?"Complete C++17 Adaptive App":generator.SelectedItem.ToString();
        if(mode!="Manifests Only"){
            StringBuilder cfg=new StringBuilder("#pragma once\n// Generated Adaptive AUTOSAR configuration.\nnamespace adaptive_config {\n");foreach(XmlElement p in catalog.SelectNodes("//Parameter")){string n=Safe(((XmlElement)p.ParentNode.ParentNode).GetAttribute("Name")+"_"+((XmlElement)p.ParentNode).GetAttribute("Name")+"_"+p.GetAttribute("Name"));cfg.Append("inline constexpr const char* ").Append(n).Append(" = \"").Append(Cpp(p.GetAttribute("Value"))).Append("\";\n");}cfg.Append("}\n");File.WriteAllText(Path.Combine(dir,"AdaptiveConfig.hpp"),cfg.ToString(),new UTF8Encoding(false));
            if(mode=="Complete C++17 Adaptive App"||mode=="ara::com Skeleton Only")File.WriteAllText(Path.Combine(dir,"ServiceSkeleton.hpp"),ServiceHeader(model,true,false),new UTF8Encoding(false));
            if(mode=="Complete C++17 Adaptive App"||mode=="ara::com Proxy Only")File.WriteAllText(Path.Combine(dir,"ServiceProxy.hpp"),ServiceHeader(model,false,true),new UTF8Encoding(false));
            if(mode=="Complete C++17 Adaptive App")File.WriteAllText(Path.Combine(dir,"main.cpp"),MainCode(),new UTF8Encoding(false));
        }
        string md=Path.Combine(dir,"manifests");Directory.CreateDirectory(md);File.WriteAllText(Path.Combine(md,"adaptive_configuration.xml"),catalog.OuterXml,new UTF8Encoding(false));File.WriteAllText(Path.Combine(md,"adaptive_project.xml"),model.OuterXml,new UTF8Encoding(false));string target=mode=="Complete C++17 Adaptive App"?"add_executable("+Safe(project)+" main.cpp)":mode=="ara::com Skeleton Only"?"add_library("+Safe(project)+" INTERFACE)\ntarget_sources("+Safe(project)+" INTERFACE ServiceSkeleton.hpp)":mode=="ara::com Proxy Only"?"add_library("+Safe(project)+" INTERFACE)\ntarget_sources("+Safe(project)+" INTERFACE ServiceProxy.hpp)":"add_library("+Safe(project)+" INTERFACE)\ntarget_sources("+Safe(project)+" INTERFACE AdaptiveConfig.hpp)";File.WriteAllText(Path.Combine(dir,"CMakeLists.txt"),"cmake_minimum_required(VERSION 3.16)\nproject("+Safe(project)+" LANGUAGES CXX)\nset(CMAKE_CXX_STANDARD 17)\nset(CMAKE_CXX_STANDARD_REQUIRED ON)\n"+target+"\n# Link the licensed vendor Adaptive AUTOSAR ara::core/com/exec/log libraries here.\n",new UTF8Encoding(false));Write("Generated option '"+mode+"' to "+dir);MessageBox.Show("Adaptive C++ generation completed.\r\n\r\nOption: "+mode+"\r\nOutput: "+dir,"Adaptive C++ Generation",MessageBoxButtons.OK,MessageBoxIcon.Information);
    }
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
    static string Id(string x){return Safe(x);}
    static string Type(string x){return string.IsNullOrWhiteSpace(x)?"std::uint8_t":x;}
    string MainCode(){return "#include \"AdaptiveConfig.hpp\"\n#include \"ServiceSkeleton.hpp\"\n#include \"ServiceProxy.hpp\"\n#include <atomic>\n#include <chrono>\n#include <csignal>\n#include <thread>\n// Replace lifecycle adapters with the licensed ara::core, ara::exec and ara::log APIs.\nstatic std::atomic_bool running{true}; static void Stop(int){running=false;}\nint main(){std::signal(SIGTERM,Stop); /* Initialize, report Running, offer services. */ while(running) std::this_thread::sleep_for(std::chrono::milliseconds(100)); /* Stop offers, report Terminating, deinitialize. */ return 0;}\n";}
    static string Safe(string x){StringBuilder s=new StringBuilder();foreach(char c in x??"")s.Append(char.IsLetterOrDigit(c)||c=='_'?c:'_');if(s.Length==0)s.Append("Unnamed");if(char.IsDigit(s[0]))s.Insert(0,'_');return s.ToString();}
    static string Cpp(string x){return(x??"").Replace("\\","\\\\").Replace("\"","\\\"").Replace("\r"," ").Replace("\n"," ");}

    void BuildModules()
    {
        Add("Foundation","Core Types","ara::core","Result, Future/Promise, error domains and core data types");Add("Foundation","Operating System Interface","POSIX","Processes, threads, IPC, scheduling, memory and filesystem");Add("Foundation","Platform Initialization","ara::core::Initialize","Platform and application initialization/shutdown");
        Add("Communication","Communication Management","ara::com","Proxy/skeleton, discovery, methods, events and fields");Add("Communication","SOME/IP Binding","SOME/IP","Service, instance, method and event deployment");Add("Communication","SOME/IP Service Discovery","SOME/IP-SD","Offer/find, event groups, TTL and endpoints");Add("Communication","DDS Binding","DDS","Optional data-centric binding");Add("Communication","Raw Data Stream","ara::com raw","Stream channels");
        Add("Execution & State","Execution Management","ara::exec","Process lifecycle and execution reporting");Add("Execution & State","State Management","State Mgmt","Machine/function-group states");Add("Execution & State","Deterministic Client","ara::exec","Activation cycles and deterministic data access");
        Add("Diagnostics","Diagnostic Management","ara::diag","UDS, DTC, diagnostic data and conversations");Add("Diagnostics","DoIP Transport","DoIP","Diagnostics over IP");
        Add("Safety & Health","Platform Health Management","ara::phm","Alive, deadline and logical supervision");Add("Safety & Health","Time Synchronization","ara::tsync","Synchronized clocks and time bases");
        Add("Security","Cryptography","ara::crypto","Keys, certificates, hashes, signatures and encryption");Add("Security","Identity and Access Management","IAM","Identity, capabilities and authorization");Add("Security","Secure Communication","TLS/IPsec","Authenticated transport channels");
        Add("Storage","Persistency","ara::per","Key-value and file storage");Add("Storage","Configuration Management","Config","Application and machine datasets");
        Add("Update","Update and Configuration Management","ara::ucm","Package transfer, verification, activation and rollback");Add("Update","Vehicle UCM","Vehicle UCM","Vehicle-level update campaigns");
        Add("Network","Network Management","ara::nm","Network state, wakeup and shutdown");Add("Network","Firewall and Routing","Network","Routing, VLAN and endpoint policy");
        Add("Observability","Log and Trace","ara::log","Structured logging and remote collection");Add("Observability","Metrics and Tracing","Metrics","Latency, resource and health telemetry");
        Add("Deployment","Application Manifest","Manifest","Application dependencies and required services");Add("Deployment","Execution Manifest","Manifest","Executables, processes, startup and resources");Add("Deployment","Machine Manifest","Manifest","Machine, processor, network and function groups");Add("Deployment","Service Instance Manifest","Manifest","Provided/required service deployment");
    }
    void Add(string c,string n,string api,string d){modules.Add(new ModuleItem{Category=c,Name=n,Api=api,Description=d});}
    string First(string xp,string a,string f){XmlElement x=model.SelectSingleNode(xp) as XmlElement;return x==null?f:A(x,a,f);}
    string Next(string xp,string a,int start){HashSet<string>s=new HashSet<string>(model.SelectNodes(xp).Cast<XmlElement>().Select(x=>x.GetAttribute(a)),StringComparer.OrdinalIgnoreCase);for(int i=start;i<65535;i++){string q="0x"+i.ToString("X4");if(!s.Contains(q))return q;}return"0xFFFF";}
    static string A(XmlElement e,string a,string f){string v=e==null?"":e.GetAttribute(a);return string.IsNullOrWhiteSpace(v)?f:v;}
    void Write(string s){log.AppendText("["+DateTime.Now.ToString("HH:mm:ss")+"] "+s+Environment.NewLine);}
    static string Ask(string title,string value){using(Form f=new Form{Text=title,Width=420,Height=145,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog}){TextBox t=new TextBox{Left=16,Top=18,Width=370,Text=value};Button ok=new Button{Left=200,Top=58,Width=88,Text="OK",DialogResult=DialogResult.OK};Button no=new Button{Left=298,Top=58,Width=88,Text="Cancel",DialogResult=DialogResult.Cancel};f.Controls.Add(t);f.Controls.Add(ok);f.Controls.Add(no);f.AcceptButton=ok;f.CancelButton=no;return f.ShowDialog()==DialogResult.OK&&!string.IsNullOrWhiteSpace(t.Text)?t.Text.Trim():null;}}
}

class ComponentRow { public string Name{get;set;} public string Kind{get;set;} public string Executable{get;set;} public string Language{get;set;} public string ProvidedServices{get;set;} public string RequiredServices{get;set;} }
class ModuleItem { [Category("Identity")]public string Category{get;set;} [Category("Identity")]public string Name{get;set;} [Category("API")]public string Api{get;set;} [Category("Configuration")]public bool Enabled{get;set;}=true; [Category("Configuration")]public string Implementation{get;set;}="Vendor SDK"; [Category("Documentation")]public string Description{get;set;} }
// Shows the attributes of an XML element as editable properties.
class XmlAttributes : CustomTypeDescriptor
{
    public readonly XmlElement Element;public XmlAttributes(XmlElement x){Element=x;}
    public override PropertyDescriptorCollection GetProperties(){return new PropertyDescriptorCollection(Element.Attributes.Cast<XmlAttribute>().Select(a=>(PropertyDescriptor)new Item(a.Name,Element.Name)).ToArray());}
    public override PropertyDescriptorCollection GetProperties(Attribute[] filter){return GetProperties();}
    public override object GetPropertyOwner(PropertyDescriptor p){return this;}
    class Item : PropertyDescriptor
    {
        readonly string category;public Item(string name,string category):base(name,null){this.category=category;}
        public override string Category{get{return category;}}
        public override Type ComponentType{get{return typeof(XmlAttributes);}}
        public override Type PropertyType{get{return typeof(string);}}
        public override bool IsReadOnly{get{return false;}}
        public override bool CanResetValue(object o){return false;}
        public override void ResetValue(object o){}
        public override bool ShouldSerializeValue(object o){return false;}
        public override object GetValue(object o){return((XmlAttributes)o).Element.GetAttribute(Name);}
        public override void SetValue(object o,object v){((XmlAttributes)o).Element.SetAttribute(Name,(v as string)??"");}
    }
}
class CatalogInfo
{
    readonly XmlElement e;public CatalogInfo(XmlElement x){e=x;}
    [Category("Identity"),ReadOnly(true)]public string Name{get{return e.GetAttribute("Name");}}
    [Category("Identity"),ReadOnly(true)]public string ElementType{get{return e.Name;}}
    [Category("Module"),ReadOnly(true)]public string Api{get{return e.GetAttribute("Api");}}
    [Category("Module"),ReadOnly(true)]public string CategoryName{get{return e.GetAttribute("Category");}}
    [Category("Contents"),ReadOnly(true)]public int SubModules{get{return e.SelectNodes("SubModule").Count;}}
    [Category("Contents"),ReadOnly(true)]public int Parameters{get{return e.SelectNodes(".//Parameter").Count;}}
}
class CatalogParameter
{
    readonly XmlElement e;public CatalogParameter(XmlElement x){e=x;}
    [Category("Identity"),ReadOnly(true)]public string Name{get{return e.GetAttribute("Name");}}
    [Category("Value")]public string Value{get{return e.GetAttribute("Value");}set{e.SetAttribute("Value",value??"");}}
    [Category("Constraints"),ReadOnly(true)]public string Type{get{return e.GetAttribute("Type");}}
    [Category("Constraints"),ReadOnly(true)]public bool Required{get{return e.GetAttribute("Required")=="true";}}
    [Category("Constraints"),ReadOnly(true)]public string AllowedValues{get{return e.GetAttribute("Allowed");}}
    [Category("Constraints"),ReadOnly(true)]public string Minimum{get{return e.GetAttribute("Min");}}
    [Category("Constraints"),ReadOnly(true)]public string Maximum{get{return e.GetAttribute("Max");}}
    [Category("Documentation"),ReadOnly(true)]public string Description{get{return e.GetAttribute("Description");}}
}
