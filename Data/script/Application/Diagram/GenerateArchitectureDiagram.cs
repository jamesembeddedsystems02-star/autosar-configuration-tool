using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Xml;
using System.Windows.Forms;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string root=AppContext.BaseDirectory,modelPath=Path.Combine(root,"Data","application","ActiveApplication.xml");if(!File.Exists(modelPath))throw new FileNotFoundException("Application model not found.",modelPath);XmlDocument d=new XmlDocument();d.Load(modelPath);string project=Id(d.DocumentElement.GetAttribute("Name")),outDir=Path.Combine(root,"Generated","Application",project,"diagram");Directory.CreateDirectory(outDir);string path=Path.Combine(outDir,"ApplicationArchitecture.html");File.WriteAllText(path,Build(d),new UTF8Encoding(false));try{Process.Start(new ProcessStartInfo{FileName=path,UseShellExecute=true});}catch{}MessageBox.Show("Architecture diagram generated:\r\n"+path,"Application Architecture Diagram",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }catch(Exception ex){MessageBox.Show(ex.Message,"Architecture Diagram Error",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
    private static string Build(XmlDocument d)
    {
        var comps=d.SelectNodes("/ApplicationProject/Compositions/Composition");string comp=comps.Count>0?((XmlElement)comps[0]).GetAttribute("Name"):"Application";var protos=d.SelectNodes("/ApplicationProject/Prototypes/Prototype[@Composition='"+X(comp)+"']");int w=Math.Max(1000,protos.Count*300+80),h=620;var pos=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);var svg=new StringBuilder();svg.AppendLine("<svg width='"+w+"' height='"+h+"' viewBox='0 0 "+w+" "+h+"' xmlns='http://www.w3.org/2000/svg'>");svg.AppendLine("<defs><marker id='arrow' markerWidth='10' markerHeight='7' refX='9' refY='3.5' orient='auto'><polygon points='0 0,10 3.5,0 7'/></marker></defs><text x='30' y='38' font-size='24' font-family='Segoe UI'>"+H(d.DocumentElement.GetAttribute("Name"))+" — "+H(comp)+"</text>");
        int i=0;foreach(XmlElement p in protos){int x=40+i*300;pos[p.GetAttribute("InstanceName")]=x;string swc=p.GetAttribute("SwcType");string map=Map(d,p.GetAttribute("InstanceName"));svg.AppendLine("<rect x='"+x+"' y='110' width='240' height='300' rx='12' fill='white' stroke='black'/>");svg.AppendLine("<text x='"+(x+12)+"' y='140' font-size='18' font-family='Segoe UI' font-weight='bold'>"+H(p.GetAttribute("InstanceName"))+"</text><text x='"+(x+12)+"' y='164' font-size='14' font-family='Segoe UI'>Type: "+H(swc)+"</text><text x='"+(x+12)+"' y='188' font-size='12' font-family='Segoe UI'>"+H(map)+"</text>");int py=220;foreach(XmlElement pt in d.SelectNodes("/ApplicationProject/Ports/Port[@Swc='"+X(swc)+"']")){svg.AppendLine("<text x='"+(x+15)+"' y='"+py+"' font-size='13' font-family='Consolas'>["+H(pt.GetAttribute("Direction"))+"] "+H(pt.GetAttribute("Name"))+" : "+H(pt.GetAttribute("Interface"))+"</text>");py+=22;if(py>390)break;}i++;}
        foreach(XmlElement c in d.SelectNodes("/ApplicationProject/Connectors/Connector[@Composition='"+X(comp)+"']")){int px,rx;if(!pos.TryGetValue(c.GetAttribute("ProviderInstance"),out px)||!pos.TryGetValue(c.GetAttribute("RequesterInstance"),out rx))continue;int x1=px+120,x2=rx+120,y1=430,y2=430;svg.AppendLine("<line x1='"+x1+"' y1='"+y1+"' x2='"+x2+"' y2='"+y2+"' stroke='black' stroke-width='2' marker-end='url(#arrow)'/><text x='"+((x1+x2)/2-60)+"' y='455' font-size='12' font-family='Segoe UI'>"+H(c.GetAttribute("Name"))+"</text>");}
        svg.AppendLine("</svg>");return"<!doctype html><html><head><meta charset='utf-8'><title>AUTOSAR Application Architecture</title><style>body{font-family:Segoe UI,Arial;margin:20px;background:#f6f6f6}main{background:white;padding:16px;overflow:auto}table{border-collapse:collapse;margin-top:20px}td,th{border:1px solid #aaa;padding:6px 10px}</style></head><body><h1>AUTOSAR Application Architecture</h1><p>Generated from ActiveApplication.xml. P = provided, R = required, PR = provided/required.</p><main>"+svg.ToString()+"</main>"+MappingTable(d)+"</body></html>";
    }
    private static string MappingTable(XmlDocument d){var s=new StringBuilder("<h2>ECU / Core / OS Task Mapping</h2><table><tr><th>Instance</th><th>SWC</th><th>ECU</th><th>Core</th><th>OS Task</th><th>Priority</th></tr>");foreach(XmlElement x in d.SelectNodes("/ApplicationProject/Mappings/Mapping"))s.Append("<tr><td>"+H(x.GetAttribute("InstanceName"))+"</td><td>"+H(x.GetAttribute("SwcType"))+"</td><td>"+H(x.GetAttribute("Ecu"))+"</td><td>"+H(x.GetAttribute("Core"))+"</td><td>"+H(x.GetAttribute("OsTask"))+"</td><td>"+H(x.GetAttribute("Priority"))+"</td></tr>");s.Append("</table>");return s.ToString();}
    private static string Map(XmlDocument d,string inst){foreach(XmlElement x in d.SelectNodes("/ApplicationProject/Mappings/Mapping"))if(x.GetAttribute("InstanceName").Equals(inst,StringComparison.OrdinalIgnoreCase))return x.GetAttribute("Ecu")+" / Core "+x.GetAttribute("Core")+" / "+x.GetAttribute("OsTask");return"Unmapped";}
    private static string H(string s){return WebUtility.HtmlEncode(s??"");}private static string X(string s){return(s??"").Replace("'","");}private static string Id(string s){var b=new StringBuilder();foreach(char c in s??"")if(char.IsLetterOrDigit(c)||c=='_')b.Append(c);else b.Append('_');return b.Length==0?"Application":b.ToString();}
}
