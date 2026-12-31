using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir=AppContext.BaseDirectory; string target=Path.Combine(baseDir,"Data","targets","infineon","tc375"); string baseline=Path.Combine(target,"generic_baseline");
            if(!Directory.Exists(baseline)) throw new DirectoryNotFoundException("TC375 generic baseline not found.");
            if(MessageBox.Show("Restore the original generic AUTOSAR module templates for all TC375 target modules?\r\n\r\nThis replaces the activated TC375 starter ARXML in Data\\instance and Data\\template. Restart the configurator afterwards.","Restore Generic MCAL",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            int n=0; foreach(string f in Directory.GetFiles(baseline,"*.arxml")) { string name=Path.GetFileName(f); int p=name.IndexOf('_'); if(p<=0)continue; string kind=name.Substring(0,p); string dstName=name.Substring(p+1); if(kind!="instance"&&kind!="template")continue; string dst=Path.Combine((kind=="instance" ? AppContext.GetData("EcucInstanceDirectory") as string : null) ?? Path.Combine(baseDir,"Data",kind),dstName); File.Copy(f,dst,true); n++; }
            MessageBox.Show("Restored "+n+" generic ARXML files. Restart the configurator.","TC375 Restore",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        catch(Exception ex){Console.WriteLine(ex);MessageBox.Show(ex.Message,"TC375 Restore Error",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
}
