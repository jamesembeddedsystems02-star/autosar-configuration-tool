using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Windows.Forms;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            using(Form f=new Form())
            {
                f.Text="New AUTOSAR Application Project";f.Width=520;f.Height=290;f.StartPosition=FormStartPosition.CenterScreen;f.MinimizeBox=false;f.MaximizeBox=false;
                string[] labels={"Project name","AUTOSAR release","Package root","Target"};string[] defs={"NewApplication","R24-11","/Application","Infineon_AURIX_TC375"};TextBox[] t=new TextBox[4];for(int i=0;i<4;i++){f.Controls.Add(new Label{Left=20,Top=25+i*45,Width=130,Text=labels[i]+":"});t[i]=new TextBox{Left=155,Top=21+i*45,Width=320,Text=defs[i]};f.Controls.Add(t[i]);}
                Button ok=new Button{Left=280,Top=205,Width=90,Text="Create"},cancel=new Button{Left=385,Top=205,Width=90,Text="Cancel"};f.Controls.Add(ok);f.Controls.Add(cancel);cancel.Click+=(s,e)=>{f.DialogResult=DialogResult.Cancel;f.Close();};ok.Click+=(s,e)=>{if(string.IsNullOrWhiteSpace(t[0].Text)){MessageBox.Show("Project name is required.");return;}f.DialogResult=DialogResult.OK;f.Close();};if(f.ShowDialog()!=DialogResult.OK)return;
                string root=AppContext.BaseDirectory,dir=Path.Combine(root,"Data","application"),path=Path.Combine(dir,"ActiveApplication.xml");Directory.CreateDirectory(dir);if(File.Exists(path)){string b=Path.Combine(dir,"backup","ActiveApplication_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".xml");Directory.CreateDirectory(Path.GetDirectoryName(b));File.Copy(path,b,true);}
                XmlDocument d=new XmlDocument();d.AppendChild(d.CreateXmlDeclaration("1.0","utf-8",null));XmlElement r=d.CreateElement("ApplicationProject");d.AppendChild(r);r.SetAttribute("Name",t[0].Text.Trim());r.SetAttribute("AutosarRelease",t[1].Text.Trim());r.SetAttribute("PackageRoot",t[2].Text.Trim());r.SetAttribute("Target",t[3].Text.Trim());foreach(string s in new[]{"DataTypes","Interfaces","Elements","Components","Ports","Runnables","Events","Accesses","Compositions","Prototypes","Connectors","Mappings","ComMappings"})r.AppendChild(d.CreateElement(s));d.Save(path);MessageBox.Show("New application project created.\r\n\r\nOpen Application -> Designer -> ApplicationDesigner to add software components and interfaces.","New AUTOSAR Application",MessageBoxButtons.OK,MessageBoxIcon.Information);
            }
        }catch(Exception ex){MessageBox.Show(ex.Message,"New Application Error",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
}
