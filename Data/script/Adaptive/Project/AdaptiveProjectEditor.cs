using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.IO;
using System.Xml;
using System.Windows.Forms;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        string path=Path.Combine(AppContext.BaseDirectory,"Data","adaptive","AdaptiveProject.xml");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        XmlDocument d=new XmlDocument(); if(File.Exists(path))d.Load(path); else { d.AppendChild(d.CreateXmlDeclaration("1.0","utf-8",null)); d.AppendChild(d.CreateElement("AdaptiveProject")); }
        XmlElement r=d.DocumentElement;
        using(Form f=new Form())
        {
            f.Text="Adaptive AUTOSAR Project Editor"; f.Width=690; f.Height=520; f.StartPosition=FormStartPosition.CenterScreen; f.FormBorderStyle=FormBorderStyle.FixedDialog; f.MaximizeBox=false;
            string[] labels={"Project name","AUTOSAR release","C++ namespace","POSIX target","Machine","Network interface","Service interface","SOME/IP service ID","Instance name","SOME/IP instance ID","Unicast address","UDP/TCP port","Executable","Binary"};
            string[] defs={A(r,"Name","VehicleAdaptiveDemo"),A(r,"AutosarRelease","R24-11"),A(r,"Namespace","globalscalar::vehicle"),A(r,"Target","Linux_x86_64"),A(r,"Machine","VehicleHpc"),A(r,"NetworkInterface","eth0"),X(r,"ServiceInterface","Name","VehicleState"),X(r,"ServiceInterface","ServiceId","0x1234"),X(r,"ServiceInstance","Instance","VehicleStateProvider"),X(r,"ServiceInstance","InstanceId","0x0001"),X(r,"ServiceInstance","UnicastAddress","127.0.0.1"),X(r,"ServiceInstance","Port","30509"),X(r,"Executable","Name","VehicleStateApp"),X(r,"Executable","Binary","vehicle_state_app")};
            TextBox[] t=new TextBox[labels.Length];
            for(int i=0;i<labels.Length;i++){int col=i/7,row=i%7;f.Controls.Add(new Label{Left=18+col*330,Top=20+row*50,Width=135,Text=labels[i]+":"});t[i]=new TextBox{Left=155+col*330,Top=16+row*50,Width=165,Text=defs[i]};f.Controls.Add(t[i]);}
            Label note=new Label{Left=18,Top=380,Width=630,Height=36,Text="This creates the Adaptive platform model. Use Adaptive → Model → Add Service Element to add methods, events, and fields."};f.Controls.Add(note);
            Button save=new Button{Left=450,Top=425,Width=95,Text="Save"},cancel=new Button{Left=555,Top=425,Width=95,Text="Cancel"};f.Controls.Add(save);f.Controls.Add(cancel);cancel.Click+=(s,e)=>f.Close();
            save.Click+=(s,e)=>{try{for(int i=0;i<t.Length;i++)if(string.IsNullOrWhiteSpace(t[i].Text))throw new Exception(labels[i]+" is required."); r.SetAttribute("Name",t[0].Text.Trim());r.SetAttribute("AutosarRelease",t[1].Text.Trim());r.SetAttribute("Namespace",t[2].Text.Trim());r.SetAttribute("Target",t[3].Text.Trim());r.SetAttribute("Machine",t[4].Text.Trim());r.SetAttribute("NetworkInterface",t[5].Text.Trim());XmlElement si=One(d,r,"ServiceInterface");si.SetAttribute("Name",t[6].Text.Trim());si.SetAttribute("ServiceId",t[7].Text.Trim());SetIfMissing(si,"MajorVersion","1");SetIfMissing(si,"MinorVersion","0");XmlElement inst=One(d,r,"ServiceInstance");inst.SetAttribute("Interface",t[6].Text.Trim());inst.SetAttribute("Instance",t[8].Text.Trim());inst.SetAttribute("InstanceId",t[9].Text.Trim());inst.SetAttribute("UnicastAddress",t[10].Text.Trim());inst.SetAttribute("Port",t[11].Text.Trim());SetIfMissing(inst,"Role","Provided");SetIfMissing(inst,"Protocol","UDP");XmlElement exe=One(d,r,"Executable");exe.SetAttribute("Name",t[12].Text.Trim());exe.SetAttribute("Binary",t[13].Text.Trim());SetIfMissing(exe,"Startup","Auto");SetIfMissing(exe,"Restart","OnFailure");SetIfMissing(exe,"TerminationTimeoutMs","5000");if(exe.SelectSingleNode("Process")==null){XmlElement p=d.CreateElement("Process");p.SetAttribute("Name",t[12].Text.Trim()+"Process");p.SetAttribute("FunctionGroup","MachineFG");p.SetAttribute("State","Running");exe.AppendChild(p);}Backup(path);d.Save(path);MessageBox.Show("Adaptive project saved.\r\n\r\n"+path,"Adaptive AUTOSAR",MessageBoxButtons.OK,MessageBoxIcon.Information);f.Close();}catch(Exception ex){MessageBox.Show(ex.Message,"Validation",MessageBoxButtons.OK,MessageBoxIcon.Warning);}};
            f.ShowDialog();
        }
    }
    static XmlElement One(XmlDocument d,XmlElement r,string n){XmlElement x=r.SelectSingleNode(n) as XmlElement;if(x==null){x=d.CreateElement(n);r.AppendChild(x);}return x;}
    static string A(XmlElement e,string n,string v){string x=e.GetAttribute(n);return string.IsNullOrWhiteSpace(x)?v:x;}
    static string X(XmlElement r,string e,string a,string v){XmlElement x=r.SelectSingleNode(e) as XmlElement;return x==null?v:A(x,a,v);}
    static void SetIfMissing(XmlElement e,string n,string v){if(string.IsNullOrWhiteSpace(e.GetAttribute(n)))e.SetAttribute(n,v);}
    static void Backup(string p){if(!File.Exists(p))return;string q=Path.Combine(Path.GetDirectoryName(p),"backup","AdaptiveProject_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".xml");Directory.CreateDirectory(Path.GetDirectoryName(q));File.Copy(p,q,true);}
}
