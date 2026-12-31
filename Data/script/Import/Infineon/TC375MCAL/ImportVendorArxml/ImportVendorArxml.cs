using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir=AppContext.BaseDirectory;
            string targetDir=Path.Combine(baseDir,"Data","targets","infineon","tc375");
            string imports=Path.Combine(targetDir,"arxml","vendor_imports"); Directory.CreateDirectory(imports);
            using(var dlg=new OpenFileDialog())
            {
                dlg.Title="Select Infineon/TC375 MCAL ARXML files"; dlg.Filter="AUTOSAR XML (*.arxml;*.xml)|*.arxml;*.xml|All files (*.*)|*.*"; dlg.Multiselect=true;
                if(dlg.ShowDialog()!=DialogResult.OK)return;
                string stamp=DateTime.Now.ToString("yyyyMMdd_HHmmss",CultureInfo.InvariantCulture); string dest=Path.Combine(imports,stamp); Directory.CreateDirectory(dest);
                var rows=new List<string>(); rows.Add("File,Status,Schema,ModuleDefs,ModuleConfigs,StandardCompatibleConfigs,Notes"); int good=0,bad=0,defs=0,cfgs=0,compat=0;
                foreach(string src in dlg.FileNames)
                {
                    try
                    {
                        var doc=new XmlDocument(); doc.PreserveWhitespace=true; doc.Load(src);
                        XmlElement root=doc.DocumentElement; if(root==null||root.LocalName!="AUTOSAR")throw new InvalidDataException("Root element is not AUTOSAR.");
                        string schema=root.NamespaceURI??""; int localDefs=doc.SelectNodes("//*[local-name()='ECUC-MODULE-DEF']").Count; int localCfg=doc.SelectNodes("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']").Count; int localCompat=0;
                        foreach(XmlNode n in doc.SelectNodes("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']")){string dr=Child(n,"DEFINITION-REF"); if(dr.StartsWith("/AUTOSAR/EcucDefs/",StringComparison.OrdinalIgnoreCase))localCompat++;}
                        string dst=UniquePath(Path.Combine(dest,Path.GetFileName(src))); File.Copy(src,dst,true); good++; defs+=localDefs; cfgs+=localCfg; compat+=localCompat;
                        rows.Add(Csv(Path.GetFileName(src),"STAGED",schema,localDefs.ToString(),localCfg.ToString(),localCompat.ToString(),localCompat==localCfg?"Standard definition refs detected":"Vendor-specific refs retained for review"));
                    }
                    catch(Exception ex){bad++;rows.Add(Csv(Path.GetFileName(src),"ERROR","","0","0","0",ex.Message));}
                }
                string report=Path.Combine(dest,"VendorArxmlInventory.csv"); File.WriteAllLines(report,rows.ToArray(),new UTF8Encoding(false));
                var readme=new StringBuilder(); readme.AppendLine("TC375 vendor ARXML import");readme.AppendLine("========================");readme.AppendLine("Imported: "+good);readme.AppendLine("Errors: "+bad);readme.AppendLine("ECUC module definitions: "+defs);readme.AppendLine("ECUC module configurations: "+cfgs);readme.AppendLine("Configurations using /AUTOSAR/EcucDefs/: "+compat);readme.AppendLine();readme.AppendLine("Files are staged only. They are NOT automatically merged into Data/bswmd or Data/instance because Infineon MC-ISAR definitions can be vendor-specific and release-specific. Review the inventory first, then use the generic ARXML importer for standard-compatible ECUC configurations or add a matching vendor BSWMD adapter.");File.WriteAllText(Path.Combine(dest,"README.txt"),readme.ToString(),new UTF8Encoding(false));
                MessageBox.Show("Vendor ARXML staging completed.\r\n\r\nFiles: "+good+"\r\nErrors: "+bad+"\r\nModule definitions: "+defs+"\r\nModule configurations: "+cfgs+"\r\n\r\nStaged under Data\\targets\\infineon\\tc375\\arxml\\vendor_imports\\"+stamp+"\r\n\r\nThe files were not forced into the active BSWMD model, preventing release/vendor reference mismatches.","TC375 MCAL ARXML Import",MessageBoxButtons.OK,bad==0?MessageBoxIcon.Information:MessageBoxIcon.Warning);
            }
        }
        catch(Exception ex){Console.WriteLine(ex);MessageBox.Show(ex.Message,"TC375 MCAL ARXML Import Error",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
    private static string Child(XmlNode p,string name){foreach(XmlNode n in p.ChildNodes)if(n.LocalName==name)return(n.InnerText??"").Trim();return"";}
    private static string UniquePath(string p){if(!File.Exists(p))return p;string d=Path.GetDirectoryName(p),n=Path.GetFileNameWithoutExtension(p),e=Path.GetExtension(p);int i=2;while(File.Exists(Path.Combine(d,n+"_"+i+e)))i++;return Path.Combine(d,n+"_"+i+e);}
    private static string Csv(params string[] f){return string.Join(",",f.Select(x=>"\""+(x??"").Replace("\"","\"\"")+"\"").ToArray());}
}
