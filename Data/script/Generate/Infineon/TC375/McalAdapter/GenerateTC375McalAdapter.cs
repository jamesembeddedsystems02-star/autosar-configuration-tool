using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml;

class Script
{
    private class Entry { public string Module=""; public string Container=""; public string Name=""; public string Definition=""; public string Kind=""; public string Value=""; }
    private class ModuleInfo { public string Autosar=""; public string Classic=""; public string Peripheral=""; public string ClassName=""; public string Note=""; }

    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir=AppContext.BaseDirectory, targetDir=Path.Combine(baseDir,"Data","targets","infineon","tc375"), active=Path.Combine(targetDir,"ActiveTarget.ini");
            if(!File.Exists(active))throw new InvalidOperationException("No active TC375 target. Run Script -> Target -> Infineon -> TC375 -> Configure first.");
            var p=LoadIni(active); var selected=new HashSet<string>(Split(Get(p,"Modules","")),StringComparer.OrdinalIgnoreCase); if(selected.Count==0)throw new InvalidDataException("ActiveTarget.ini has no Modules= selection.");
            var infos=LoadModules(Path.Combine(targetDir,"mcal_modules.csv")).Where(x=>selected.Contains(x.Autosar)).ToList();
            string outSetting=Get(p,"OutputDirectory","Generated\\TC375"); string outDir=Path.IsPathRooted(outSetting)?outSetting:Path.Combine(baseDir,outSetting); string inc=Path.Combine(outDir,"include"),src=Path.Combine(outDir,"src"),arxml=Path.Combine(outDir,"arxml"),build=Path.Combine(outDir,"build"),report=Path.Combine(outDir,"report");
            CheckOutputDirectory(baseDir,outDir);
            Directory.CreateDirectory(inc);Directory.CreateDirectory(src);Directory.CreateDirectory(arxml);Directory.CreateDirectory(build);Directory.CreateDirectory(report);
            foreach(string d in new[]{inc,src,arxml,build,report})foreach(string f in Directory.GetFiles(d,"*",SearchOption.TopDirectoryOnly))File.Delete(f);
            var all=new Dictionary<string,List<Entry>>(StringComparer.OrdinalIgnoreCase); int total=0;
            foreach(var mi in infos){string f=Path.Combine((AppContext.GetData("EcucInstanceDirectory") as string ?? Path.Combine(baseDir, "Data", "instance")), mi.Autosar+"_Template.arxml");if(!File.Exists(f))continue;var entries=ReadEntries(f,mi.Autosar);all[mi.Autosar]=entries;total+=entries.Count;File.Copy(f,Path.Combine(arxml,mi.Autosar+"_Active.arxml"),true);WriteModule(inc,src,mi,entries);}
            WriteCommon(inc,src,infos,p);
            bool concreteCan = InstallIlldMcalDrivers(inc,src,targetDir,p,selected);
            WriteTasking(build,infos,p); WriteClassic(build,infos); WriteReport(report,infos,all,p); WriteReadme(outDir,infos,total,p,concreteCan);
            MessageBox.Show("TC375 MCAL generation completed.\r\n\r\nModules: "+infos.Count+"\r\nECUC values/references: "+total+"\r\nOutput: "+outDir+"\r\n\r\n"+(concreteCan?"Generated iLLD-backed TC375 Lite Kit Mcu/Port/Dio/Can drivers and periodic CAN Tx service.":"Generated ECUC adapter metadata. Select Can to emit the TC375 Lite Kit iLLD-backed CAN driver."),"TC375 Generator",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        catch(Exception ex){Console.WriteLine(ex);MessageBox.Show(ex.Message,"TC375 Generator Error",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }

    // The generator empties its output folder, so it must never point at a user project.
    private const string ReadmeTitle="# Generated AURIX TC375 configuration adapter";
    private static void CheckOutputDirectory(string baseDir,string outDir)
    {
        string root=Path.GetFullPath(Path.Combine(baseDir,"Generated"))+Path.DirectorySeparatorChar, full=Path.GetFullPath(outDir);
        if(!full.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("OutputDirectory in ActiveTarget.ini must be a subfolder of Generated: "+full);
        if(!Directory.Exists(full)||!Directory.EnumerateFileSystemEntries(full).Any())return;
        string readme=Path.Combine(full,"README.md");
        if(!File.Exists(readme)||!File.ReadAllText(readme).StartsWith(ReadmeTitle,StringComparison.Ordinal))throw new InvalidDataException("OutputDirectory contains files that this generator did not create: "+full);
    }

    private static List<Entry> ReadEntries(string file,string module)
    {
        var r=new List<Entry>();var d=new XmlDocument();d.Load(file);XmlNode m=d.SelectSingleNode("//*[local-name()='ECUC-MODULE-CONFIGURATION-VALUES']");if(m==null)return r; Walk(m,module,"",r);return r;
    }
    private static void Walk(XmlNode owner,string module,string path,List<Entry> r)
    {
        foreach(XmlNode pv in owner.SelectNodes("./*[local-name()='PARAMETER-VALUES']/*")){string dr=Child(pv,"DEFINITION-REF"),v=Child(pv,"VALUE");r.Add(new Entry{Module=module,Container=path,Name=Last(dr),Definition=dr,Kind=pv.LocalName.IndexOf("NUMERICAL",StringComparison.OrdinalIgnoreCase)>=0?"NUMERIC":"TEXT",Value=v});}
        foreach(XmlNode rv in owner.SelectNodes("./*[local-name()='REFERENCE-VALUES']/*")){string dr=Child(rv,"DEFINITION-REF"),v=Child(rv,"VALUE-REF");if(string.IsNullOrWhiteSpace(v)){XmlNode x=rv.SelectSingleNode(".//*[local-name()='VALUE-REF' or local-name()='TARGET-REF']");if(x!=null)v=x.InnerText;}r.Add(new Entry{Module=module,Container=path,Name=Last(dr),Definition=dr,Kind="REFERENCE",Value=v});}
        foreach(XmlNode c in owner.SelectNodes("./*[local-name()='CONTAINERS' or local-name()='SUB-CONTAINERS']/*[local-name()='ECUC-CONTAINER-VALUE']")){string n=Child(c,"SHORT-NAME");string cp=string.IsNullOrWhiteSpace(path)?n:path+"/"+n;Walk(c,module,cp,r);}
    }
    private static void WriteModule(string inc,string src,ModuleInfo mi,List<Entry> entries)
    {
        string u=Macro(mi.Autosar),h=mi.Autosar+"_TC375_Cfg.h";var sh=new StringBuilder();sh.AppendLine("/* Auto-generated TC375 ECUC bridge. Not an Infineon MC-ISAR replacement. */");sh.AppendLine("#ifndef "+u+"_TC375_CFG_H");sh.AppendLine("#define "+u+"_TC375_CFG_H");sh.AppendLine("#include \"Tc375_McalAdapter.h\"");sh.AppendLine("#define "+u+"_TC375_PERIPHERAL \""+Esc(mi.Peripheral)+"\"");sh.AppendLine("#define "+u+"_TC375_ECUC_ENTRY_COUNT "+entries.Count+"U");sh.AppendLine("extern const Tc375_EcucEntry Tc375_"+CId(mi.Autosar)+"Entries["+(entries.Count==0?1:entries.Count)+"];\n#endif");File.WriteAllText(Path.Combine(inc,h),sh.ToString(),new UTF8Encoding(false));
        var sc=new StringBuilder();sc.AppendLine("#include \""+h+"\"");sc.AppendLine("const Tc375_EcucEntry Tc375_"+CId(mi.Autosar)+"Entries["+(entries.Count==0?1:entries.Count)+"] =");sc.AppendLine("{");if(entries.Count==0)sc.AppendLine("    { \"\", \"\", \"\", \"\", \"\" }");else foreach(var e in entries)sc.AppendLine("    { \""+Esc(e.Container)+"\", \""+Esc(e.Name)+"\", \""+Esc(e.Definition)+"\", \""+Esc(e.Kind)+"\", \""+Esc(e.Value)+"\" },");sc.AppendLine("};");File.WriteAllText(Path.Combine(src,mi.Autosar+"_TC375_Cfg.c"),sc.ToString(),new UTF8Encoding(false));
    }
    private static void WriteCommon(string inc,string src,List<ModuleInfo> infos,Dictionary<string,string> p)
    {
        var h=new StringBuilder();h.AppendLine("/* Auto-generated target metadata and vendor-neutral ECUC bridge types. */");h.AppendLine("#ifndef TC375_MCAL_ADAPTER_H\n#define TC375_MCAL_ADAPTER_H\n#include <stdint.h>");h.AppendLine("#define TC375_DEVICE_NAME \""+Esc(Get(p,"Device","TC375"))+"\"");h.AppendLine("#define TC375_DERIVATIVE \""+Esc(Get(p,"Derivative","TC375"))+"\"");h.AppendLine("#define TC375_CPU_CORES 3U\n#define TC375_NOMINAL_CPU_MHZ 300U");h.AppendLine("typedef struct { const char *containerPath; const char *name; const char *definitionRef; const char *kind; const char *value; } Tc375_EcucEntry;");h.AppendLine("typedef struct { const char *autosarModule; const char *classicToken; const char *peripheral; const Tc375_EcucEntry *entries; uint32_t entryCount; } Tc375_ModuleDescriptor;");h.AppendLine("extern const Tc375_ModuleDescriptor Tc375_ModuleTable[];\nextern const uint32_t Tc375_ModuleTableCount;\n#endif");File.WriteAllText(Path.Combine(inc,"Tc375_McalAdapter.h"),h.ToString(),new UTF8Encoding(false));
        var c=new StringBuilder();c.AppendLine("#include \"Tc375_McalAdapter.h\"");foreach(var mi in infos)c.AppendLine("#include \""+mi.Autosar+"_TC375_Cfg.h\"");c.AppendLine("const Tc375_ModuleDescriptor Tc375_ModuleTable[] = {");foreach(var mi in infos)c.AppendLine("    { \""+Esc(mi.Autosar)+"\", \""+Esc(mi.Classic)+"\", \""+Esc(mi.Peripheral)+"\", Tc375_"+CId(mi.Autosar)+"Entries, "+Macro(mi.Autosar)+"_TC375_ECUC_ENTRY_COUNT },");c.AppendLine("};\nconst uint32_t Tc375_ModuleTableCount=(uint32_t)(sizeof(Tc375_ModuleTable)/sizeof(Tc375_ModuleTable[0]));");File.WriteAllText(Path.Combine(src,"Tc375_McalAdapter.c"),c.ToString(),new UTF8Encoding(false));
        var t=new StringBuilder();t.AppendLine("#ifndef TC375_TARGET_CFG_H\n#define TC375_TARGET_CFG_H");t.AppendLine("#define TC375_CFG_AURIX 1\n#define TC375_CFG_TC3XX 1\n#define TC375_CFG_TC375 1\n#define TC375_CFG_TRICORE 1");foreach(var mi in infos)t.AppendLine("#define TC375_USE_"+Macro(mi.Autosar)+" 1");t.AppendLine("#endif");File.WriteAllText(Path.Combine(inc,"Tc375_Target_Cfg.h"),t.ToString(),new UTF8Encoding(false));
    }
    private static bool InstallIlldMcalDrivers(string inc,string src,string targetDir,Dictionary<string,string> p,HashSet<string> selected)
    {
        if(!selected.Contains("Can")) return false;

        string templateRoot=Path.Combine(targetDir,"illd_mcal");
        if(!Directory.Exists(templateRoot)) throw new DirectoryNotFoundException("TC375 iLLD MCAL template pack missing: "+templateRoot);

        uint canId=ParseUInt(Get(p,"CanTxId","0x123U"));
        uint baud=ParseUInt(Get(p,"CanBaudrate","500000"));
        uint period=ParseUInt(Get(p,"CanTxPeriodMs","500"));
        uint dlc=ParseUInt(Get(p,"CanTxDlc","8"));
        uint controller=ParseUInt(Get(p,"CanController","0"));
        uint node=ParseUInt(Get(p,"CanNode","0"));

        if(canId>0x7FFU) throw new InvalidDataException("CanTxId must be a standard 11-bit CAN ID (0x000..0x7FF).");
        if(baud<10000U || baud>1000000U) throw new InvalidDataException("CanBaudrate must be between 10000 and 1000000 bit/s.");
        if(period<1U || period>60000U) throw new InvalidDataException("CanTxPeriodMs must be between 1 and 60000 ms.");
        if(dlc<1U || dlc>8U) throw new InvalidDataException("CanTxDlc must be 1..8 for classical CAN.");
        if(controller!=0U || node!=0U) throw new InvalidDataException("The TC375 Lite Kit profile currently supports CAN0 Node 0 only.");

        var tokens=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {
            {"@CAN_CONTROLLER@",controller.ToString(CultureInfo.InvariantCulture)},
            {"@CAN_NODE@",node.ToString(CultureInfo.InvariantCulture)},
            {"@CAN_BAUDRATE@",baud.ToString(CultureInfo.InvariantCulture)},
            {"@CAN_TX_ID@","0x"+canId.ToString("X",CultureInfo.InvariantCulture)},
            {"@CAN_TX_PERIOD_MS@",period.ToString(CultureInfo.InvariantCulture)},
            {"@CAN_TX_DLC@",dlc.ToString(CultureInfo.InvariantCulture)},
            {"@CAN_TX_PIN@",Get(p,"CanTxPin","IfxCan_TXD00_P20_8_OUT")},
            {"@CAN_RX_PIN@",Get(p,"CanRxPin","IfxCan_RXD00B_P20_7_IN")},
            {"@CAN_STB_PORT@",Get(p,"CanStbPort","MODULE_P20")},
            {"@CAN_STB_PIN@",ParseUInt(Get(p,"CanStbPin","6")).ToString(CultureInfo.InvariantCulture)}
        };

        CopyRendered(Path.Combine(templateRoot,"include"),inc,tokens);
        CopyRendered(Path.Combine(templateRoot,"src"),src,tokens);

        File.WriteAllText(Path.Combine(inc,"TC375_LiteKit_Can_Profile.h"),
            "#ifndef TC375_LITEKIT_CAN_PROFILE_H\r\n#define TC375_LITEKIT_CAN_PROFILE_H\r\n"+
            "#define TC375_LITEKIT_PERIODIC_CAN_ID 0x"+canId.ToString("X",CultureInfo.InvariantCulture)+"U\r\n"+
            "#define TC375_LITEKIT_PERIODIC_CAN_PERIOD_MS "+period.ToString(CultureInfo.InvariantCulture)+"U\r\n"+
            "#define TC375_LITEKIT_CAN_BAUDRATE "+baud.ToString(CultureInfo.InvariantCulture)+"U\r\n"+
            "#endif\r\n",new UTF8Encoding(false));
        return true;
    }

    private static void CopyRendered(string source,string destination,Dictionary<string,string> tokens)
    {
        if(!Directory.Exists(source)) throw new DirectoryNotFoundException(source);
        foreach(string file in Directory.GetFiles(source,"*",SearchOption.TopDirectoryOnly))
        {
            string name=Path.GetFileName(file);
            if(name.EndsWith(".tpl",StringComparison.OrdinalIgnoreCase)) name=name.Substring(0,name.Length-4);
            string text=File.ReadAllText(file);
            foreach(var kv in tokens) text=text.Replace(kv.Key,kv.Value);
            File.WriteAllText(Path.Combine(destination,name),text,new UTF8Encoding(false));
        }
    }

    private static uint ParseUInt(string text)
    {
        string s=(text??"").Trim();
        while(s.EndsWith("U",StringComparison.OrdinalIgnoreCase) || s.EndsWith("L",StringComparison.OrdinalIgnoreCase)) s=s.Substring(0,s.Length-1).Trim();
        if(s.StartsWith("0x",StringComparison.OrdinalIgnoreCase)) return UInt32.Parse(s.Substring(2),NumberStyles.HexNumber,CultureInfo.InvariantCulture);
        return UInt32.Parse(s,NumberStyles.Integer,CultureInfo.InvariantCulture);
    }

    private static void WriteTasking(string build,List<ModuleInfo> infos,Dictionary<string,string> p){var s=new StringBuilder();s.AppendLine("# Generated TC375 TASKING/AURIX Development Studio integration variables");s.AppendLine("TC375_ILLD_ROOT ?= "+Get(p,"IlldRoot","External/Infineon/iLLD").Replace('\\','/'));s.AppendLine("TC375_MCAL_ROOT ?= "+Get(p,"VendorMcalRoot","External/Infineon/MC-ISAR").Replace('\\','/'));s.AppendLine("TC375_GENERATED_INC := $(CURDIR)/../include");s.AppendLine("TC375_GENERATED_SRC := $(CURDIR)/../src");s.AppendLine("TC375_AUTOSAR_MODULES := "+string.Join(" ",infos.Select(x=>x.Autosar).ToArray()));s.AppendLine();s.AppendLine("# Add the exact iLLD/MC-ISAR include/source paths from your installed Infineon package here.\n# The configurator deliberately does not guess proprietary library locations or source file lists.");File.WriteAllText(Path.Combine(build,"Tasking_AurixStudio.mk"),s.ToString(),new UTF8Encoding(false));}
    private static void WriteClassic(string build,List<ModuleInfo> infos){var tok=infos.Select(x=>x.Classic).Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();if(!tok.Contains("KERNEL",StringComparer.OrdinalIgnoreCase))tok.Insert(0,"KERNEL");var s=new StringBuilder();s.AppendLine("# TC375 Classic Platform module selection overlay");s.AppendLine("MOD_USE += "+string.Join(" ",tok.ToArray()));foreach(string x in tok)s.AppendLine("USE_"+x+" = y");s.AppendLine("CFG_AURIX = y\nCFG_TC3XX = y\nCFG_TC375 = y");File.WriteAllText(Path.Combine(build,"tc375_build_config.generated.mk"),s.ToString(),new UTF8Encoding(false));}
    private static void WriteReport(string report,List<ModuleInfo> infos,Dictionary<string,List<Entry>> all,Dictionary<string,string> p){var rows=new List<string>();rows.Add("AutosarModule,ClassicToken,Peripheral,EntryCount,Status");foreach(var mi in infos){List<Entry> e;all.TryGetValue(mi.Autosar,out e);rows.Add(Csv(mi.Autosar,mi.Classic,mi.Peripheral,(e==null?0:e.Count).ToString(),e==null?"NO_ACTIVE_ARXML":"GENERATED"));}File.WriteAllLines(Path.Combine(report,"TC375Generation.csv"),rows.ToArray(),new UTF8Encoding(false));File.WriteAllText(Path.Combine(report,"ActiveTargetSnapshot.ini"),string.Join(Environment.NewLine,p.Select(k=>k.Key+"="+k.Value).ToArray()),new UTF8Encoding(false));}
    private static void WriteReadme(string outDir,List<ModuleInfo> infos,int total,Dictionary<string,string> p,bool concreteCan){var s=new StringBuilder();s.AppendLine(ReadmeTitle);s.AppendLine();s.AppendLine("Derivative: `"+Get(p,"Derivative","TC375")+"`");s.AppendLine("Compiler profile: `"+Get(p,"Compiler","")+"`");s.AppendLine("Modules: "+infos.Count+"; ECUC values/references captured: "+total+".");s.AppendLine();s.AppendLine("This output captures the configured AUTOSAR ECUC data and TC375 peripheral mapping. When the Can module is selected, the generator also emits a focused iLLD-backed MCAL subset for the TC375 Lite Kit (Mcu/Port/Dio/Can) plus a non-blocking periodic CAN transmit service. It is not a complete Infineon MC-ISAR replacement; production projects still require your safety, DET/DEM, wakeup, bus-off, multi-controller and vendor qualification requirements.");s.AppendLine();s.AppendLine("Peripheral intent:");foreach(var m in infos)s.AppendLine("- "+m.Autosar+" -> "+m.Peripheral+" ("+m.Note+")");File.WriteAllText(Path.Combine(outDir,"README.md"),s.ToString(),new UTF8Encoding(false));}
    private static List<ModuleInfo> LoadModules(string path){var l=new List<ModuleInfo>();bool first=true;foreach(string raw in File.ReadAllLines(path)){if(first){first=false;continue;}string[] p=ParseCsv(raw);if(p.Length>=5)l.Add(new ModuleInfo{Autosar=p[0],Classic=p[1],Peripheral=p[2],ClassName=p[3],Note=p[4]});}return l;}
    private static string[] ParseCsv(string line){var r=new List<string>();var s=new StringBuilder();bool q=false;for(int i=0;i<line.Length;i++){char c=line[i];if(c=='"'){if(q&&i+1<line.Length&&line[i+1]=='"'){s.Append('"');i++;}else q=!q;}else if(c==','&&!q){r.Add(s.ToString());s.Length=0;}else s.Append(c);}r.Add(s.ToString());return r.ToArray();}
    private static Dictionary<string,string> LoadIni(string path){var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(string raw in File.ReadAllLines(path)){string x=raw.Trim();if(x.Length==0||x.StartsWith("#")||x.StartsWith(";"))continue;int i=x.IndexOf('=');if(i>0)d[x.Substring(0,i).Trim()]=x.Substring(i+1).Trim();}return d;}
    private static string Get(Dictionary<string,string>d,string k,string f){string v;return d.TryGetValue(k,out v)?v:f;} private static IEnumerable<string> Split(string s){return(s??"").Split(new[]{',',';',' '},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim());}
    private static string Child(XmlNode p,string n){foreach(XmlNode x in p.ChildNodes)if(x.LocalName==n)return(x.InnerText??"").Trim();return"";} private static string Last(string s){if(string.IsNullOrWhiteSpace(s))return"";int i=s.LastIndexOf('/');return i>=0?s.Substring(i+1):s;}
    private static string CId(string s){string r=Regex.Replace(s??"","[^A-Za-z0-9_]","_");if(r.Length==0)r="Module";if(char.IsDigit(r[0]))r="_"+r;return r;} private static string Macro(string s){return CId(s).ToUpperInvariant();} private static string Esc(string s){return(s??"").Replace("\\","\\\\").Replace("\"","\\\"").Replace("\r"," ").Replace("\n"," ");}
    private static string Csv(params string[] f){return string.Join(",",f.Select(x=>"\""+(x??"").Replace("\"","\"\"")+"\"").ToArray());}
}
