using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Windows.Forms;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string root=AppContext.BaseDirectory, modelPath=Path.Combine(root,"Data","application","ActiveApplication.xml");
            if(!File.Exists(modelPath))throw new FileNotFoundException("Application model not found. Run Application -> Designer first.",modelPath);
            XmlDocument m=new XmlDocument();m.Load(modelPath);string project=Id(Attr(m.DocumentElement,"Name","Application"));
            string outDir=Path.Combine(root,"Generated","Application",project,"code"),inc=Path.Combine(outDir,"include"),src=Path.Combine(outDir,"src"),sim=Path.Combine(outDir,"simulation"),rep=Path.Combine(outDir,"report");
            Directory.CreateDirectory(inc);Directory.CreateDirectory(src);Directory.CreateDirectory(sim);Directory.CreateDirectory(rep);
            WriteRteTypes(m,inc);WriteApplicationCfg(m,inc);WriteMapping(m,inc,rep);WriteComMap(m,rep);
            foreach(XmlElement sw in m.SelectNodes("/ApplicationProject/Components/Swc"))WriteSwc(m,sw.GetAttribute("Name"),inc,src,sim);
            WriteTaskDispatch(m,inc,src);WriteCMake(m,outDir);WriteReport(m,rep);WriteReadme(m,outDir);
            MessageBox.Show("AUTOSAR application C/RTE contract generation completed.\r\n\r\n"+outDir+"\r\n\r\nIncludes SWC runnable skeletons, RTE contract headers, ECU/OS mapping, COM mapping and simulation stubs.","Application Code Generation",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }catch(Exception ex){Console.WriteLine("Application code generation failed: "+ex);MessageBox.Show(ex.Message,"Application Code Generation Error",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }

    private static void WriteRteTypes(XmlDocument m,string inc)
    {
        var s=new StringBuilder();s.AppendLine("/* Auto-generated AUTOSAR application contract types. */");s.AppendLine("#ifndef RTE_TYPE_H\n#define RTE_TYPE_H\n#include <stdint.h>\n#include <stdbool.h>");
        s.AppendLine("typedef bool boolean;\ntypedef uint8_t uint8;\ntypedef int8_t sint8;\ntypedef uint16_t uint16;\ntypedef int16_t sint16;\ntypedef uint32_t uint32;\ntypedef int32_t sint32;\ntypedef uint64_t uint64;\ntypedef int64_t sint64;\ntypedef float float32;\ntypedef double float64;\ntypedef uint8 Std_ReturnType;\n#ifndef E_OK\n#define E_OK ((Std_ReturnType)0U)\n#endif\n#ifndef E_NOT_OK\n#define E_NOT_OK ((Std_ReturnType)1U)\n#endif");
        foreach(XmlElement d in m.SelectNodes("/ApplicationProject/DataTypes/DataType")){string n=Id(d.GetAttribute("Name")),c=BaseC(d.GetAttribute("CType"));if(!string.IsNullOrWhiteSpace(n)&&!n.Equals(c,StringComparison.OrdinalIgnoreCase))s.AppendLine("typedef "+c+" "+n+";");}
        s.AppendLine("#endif");File.WriteAllText(Path.Combine(inc,"Rte_Type.h"),s.ToString(),new UTF8Encoding(false));
    }

    private static void WriteApplicationCfg(XmlDocument m,string inc)
    {
        string p=Macro(Attr(m.DocumentElement,"Name","Application"));var s=new StringBuilder();s.AppendLine("#ifndef APPLICATION_CFG_H\n#define APPLICATION_CFG_H");s.AppendLine("#define APP_PROJECT_NAME \""+Esc(Attr(m.DocumentElement,"Name","Application"))+"\"");s.AppendLine("#define APP_AUTOSAR_RELEASE \""+Esc(Attr(m.DocumentElement,"AutosarRelease","R24-11"))+"\"");s.AppendLine("#define APP_TARGET \""+Esc(Attr(m.DocumentElement,"Target","Generic_AUTOSAR_Classic"))+"\"");s.AppendLine("#define APP_SWC_COUNT "+m.SelectNodes("/ApplicationProject/Components/Swc").Count+"U");s.AppendLine("#define APP_RUNNABLE_COUNT "+m.SelectNodes("/ApplicationProject/Runnables/Runnable").Count+"U");s.AppendLine("#define APP_MAPPING_COUNT "+m.SelectNodes("/ApplicationProject/Mappings/Mapping").Count+"U");s.AppendLine("#define "+p+"_APPLICATION 1\n#endif");File.WriteAllText(Path.Combine(inc,"Application_Cfg.h"),s.ToString(),new UTF8Encoding(false));
    }

    private static void WriteSwc(XmlDocument m,string swc,string inc,string src,string sim)
    {
        if(string.IsNullOrWhiteSpace(swc))return;string id=Id(swc),guard=Macro(swc)+"_RTE_H";var h=new StringBuilder();h.AppendLine("/* Generated RTE contract for "+swc+". */");h.AppendLine("#ifndef "+guard+"\n#define "+guard+"\n#include \"Rte_Type.h\"");
        var api=new List<string>();
        foreach(XmlElement p in m.SelectNodes("/ApplicationProject/Ports/Port[@Swc='"+X(swc)+"']"))
        {
            string pn=p.GetAttribute("Name"),dir=p.GetAttribute("Direction").ToUpperInvariant(),inf=p.GetAttribute("Interface"),kind=InterfaceKind(m,inf);
            if(kind=="ClientServer")
            {
                var ops=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(XmlElement e in m.SelectNodes("/ApplicationProject/Elements/Element[@Interface='"+X(inf)+"']")){string op=e.GetAttribute("Operation");if(!string.IsNullOrWhiteSpace(op))ops.Add(op);}
                if(dir=="R"||dir=="PR")foreach(string op in ops){string proto="Std_ReturnType Rte_Call_"+Id(pn)+"_"+Id(op)+"("+OperationArgs(m,inf,op)+");";h.AppendLine(proto);api.Add(proto.TrimEnd(';'));}
            }
            else
            {
                foreach(XmlElement e in m.SelectNodes("/ApplicationProject/Elements/Element[@Interface='"+X(inf)+"']")){string en=e.GetAttribute("Name"),t=TypeName(e.GetAttribute("Type"));if(dir=="R"||dir=="PR"){string proto="Std_ReturnType Rte_Read_"+Id(pn)+"_"+Id(en)+"("+t+" *data);";h.AppendLine(proto);api.Add(proto.TrimEnd(';'));}if(dir=="P"||dir=="PR"){string proto="Std_ReturnType Rte_Write_"+Id(pn)+"_"+Id(en)+"("+t+" data);";h.AppendLine(proto);api.Add(proto.TrimEnd(';'));}}
            }
        }
        h.AppendLine("#endif");File.WriteAllText(Path.Combine(inc,id+"_Rte.h"),h.ToString(),new UTF8Encoding(false));

        var ah=new StringBuilder();ah.AppendLine("#ifndef "+Macro(swc)+"_H\n#define "+Macro(swc)+"_H\n#include \""+id+"_Rte.h\"");foreach(XmlElement r in m.SelectNodes("/ApplicationProject/Runnables/Runnable[@Swc='"+X(swc)+"']"))ah.AppendLine(RunnablePrototype(m,swc,r)+";");ah.AppendLine("#endif");File.WriteAllText(Path.Combine(inc,id+".h"),ah.ToString(),new UTF8Encoding(false));

        string srcPath=Path.Combine(src,id+".c");var preserved=LoadUserBlocks(srcPath);var c=new StringBuilder();c.AppendLine("/* Generated SWC implementation skeleton. USER CODE blocks are preserved on regeneration. */");c.AppendLine("#include \""+id+".h\"");
        foreach(XmlElement r in m.SelectNodes("/ApplicationProject/Runnables/Runnable[@Swc='"+X(swc)+"']"))
        {
            string rn=r.GetAttribute("Name"),sym=Id(Symbol(r));bool server=IsServerRunnable(m,swc,rn);c.AppendLine();c.AppendLine(RunnablePrototype(m,swc,r)+"\n{");
            var accesses=m.SelectNodes("/ApplicationProject/Accesses/Access[@Swc='"+X(swc)+"' and @Runnable='"+X(rn)+"']");var vars=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(XmlElement a in accesses){string port=a.GetAttribute("Port"),elem=a.GetAttribute("Element"),k=a.GetAttribute("Kind").ToUpperInvariant(),inf=PortInterface(m,swc,port),t=ElementType(m,inf,elem),v=Id(elem)+"_value";if(vars.Add(v))c.AppendLine("    "+t+" "+v+" = ("+t+")0;");if(k=="READ"||k=="READWRITE")c.AppendLine("    (void)Rte_Read_"+Id(port)+"_"+Id(elem)+"(&"+v+");");}
            c.AppendLine("    /* USER CODE BEGIN "+sym+" */");string old;if(preserved.TryGetValue(sym,out old)){preserved.Remove(sym);foreach(string line in old.Split('\n'))c.AppendLine(line);}else c.AppendLine("    /* TODO: implement "+rn+". */");c.AppendLine("    /* USER CODE END "+sym+" */");
            foreach(XmlElement a in accesses){string k=a.GetAttribute("Kind").ToUpperInvariant();if(k=="WRITE"||k=="READWRITE"){string elem=a.GetAttribute("Element"),v=Id(elem)+"_value";c.AppendLine("    (void)Rte_Write_"+Id(a.GetAttribute("Port"))+"_"+Id(elem)+"("+v+");");}}
            if(server)c.AppendLine("    return E_OK;");c.AppendLine("}");
        }
        foreach(var orphan in preserved)
        {
            c.AppendLine();c.AppendLine("/* Runnable "+orphan.Key+" is no longer in the model. Its code is kept here until you move or delete it. */\n#if 0");
            c.AppendLine("    /* USER CODE BEGIN "+orphan.Key+" */");foreach(string line in orphan.Value.Split('\n'))c.AppendLine(line);c.AppendLine("    /* USER CODE END "+orphan.Key+" */\n#endif");
        }
        File.WriteAllText(srcPath,c.ToString(),new UTF8Encoding(false));

        var stub=new StringBuilder();stub.AppendLine("/* Simulation/link stubs for generated RTE contracts. Do not compile with a real AUTOSAR RTE. */");stub.AppendLine("#include \""+id+"_Rte.h\"");foreach(string proto in api){string signature=proto;stub.AppendLine(signature+"\n{");if(signature.Contains("Rte_Read_")){string ptr=LastArgName(signature);if(!string.IsNullOrWhiteSpace(ptr))stub.AppendLine("    if ("+ptr+" != 0) { *"+ptr+" = 0; }");}stub.AppendLine("    return E_OK;\n}");}File.WriteAllText(Path.Combine(sim,id+"_Rte_Stub.c"),stub.ToString(),new UTF8Encoding(false));
    }

    private sealed class TaskCall { public string Symbol=""; public long PeriodUs; }

    private static void WriteTaskDispatch(XmlDocument m,string inc,string src)
    {
        var tasks=new Dictionary<string,List<TaskCall>>(StringComparer.OrdinalIgnoreCase);
        var initCalls=new List<string>(); var other=new List<string>(); var swcHeaders=new List<string>();
        foreach(XmlElement map in m.SelectNodes("/ApplicationProject/Mappings/Mapping"))
        {
            string swc=map.GetAttribute("SwcType"),task=map.GetAttribute("OsTask");if(string.IsNullOrWhiteSpace(swc))continue;
            if(!swcHeaders.Contains(Id(swc),StringComparer.OrdinalIgnoreCase))swcHeaders.Add(Id(swc));
            List<TaskCall> calls=null;
            if(!string.IsNullOrWhiteSpace(task)&&!tasks.TryGetValue(task,out calls)){calls=new List<TaskCall>();tasks[task]=calls;}
            foreach(XmlElement ev in m.SelectNodes("/ApplicationProject/Events/Event[@Swc='"+X(swc)+"']"))
            {
                string run=ev.GetAttribute("Runnable"),type=ev.GetAttribute("Type");
                XmlElement r=m.SelectSingleNode("/ApplicationProject/Runnables/Runnable[@Swc='"+X(swc)+"' and @Name='"+X(run)+"']") as XmlElement;if(r==null)continue;
                string symbol=Id(Symbol(r));
                if(type=="Init"){if(!initCalls.Contains(symbol))initCalls.Add(symbol);}
                else if(type=="Timing"||type=="Background")
                {
                    if(calls==null)continue;
                    long period=type=="Timing"?PeriodUs(ev,swc,run):0;
                    if(!calls.Any(x=>x.Symbol==symbol&&x.PeriodUs==period))calls.Add(new TaskCall{Symbol=symbol,PeriodUs=period});
                }
                else if(!other.Contains(symbol+" ("+type+")"))other.Add(symbol+" ("+type+")");
            }
        }

        var h=new StringBuilder();h.AppendLine("#ifndef APPLICATION_TASK_DISPATCH_H\n#define APPLICATION_TASK_DISPATCH_H\n\n/* Call once at startup, before the tasks run. */\nvoid App_InitRunnables(void);");
        var c=new StringBuilder();c.AppendLine("/* OS task-to-runnable integration skeleton generated from application mappings. */\n#include \"Application_TaskDispatch.h\"\n#include \"Rte_Type.h\"");
        foreach(string s in swcHeaders)c.AppendLine("#include \""+s+".h\"");
        if(other.Count>0)c.AppendLine("\n/* Activated by the RTE, not dispatched here: "+string.Join(", ",other.ToArray())+" */");
        c.AppendLine("\nvoid App_InitRunnables(void)\n{");foreach(string s in initCalls)c.AppendLine("    "+s+"();");c.AppendLine("}");
        foreach(var kv in tasks)
        {
            string task=Id(kv.Key);long baseUs=0,cycle=1;
            foreach(var call in kv.Value)baseUs=Gcd(baseUs,call.PeriodUs);
            foreach(var call in kv.Value)if(call.PeriodUs>0){long n=call.PeriodUs/baseUs;cycle=cycle/Gcd(cycle,n)*n;if(cycle>uint.MaxValue)throw new InvalidDataException("The runnable periods in task "+kv.Key+" have no usable common cycle.");}
            h.AppendLine();
            if(baseUs>0){h.AppendLine("/* Activate this task with exactly this period. */");h.AppendLine("#define APPTASK_"+Macro(kv.Key)+"_PERIOD_US "+baseUs.ToString(CultureInfo.InvariantCulture)+"UL");}
            h.AppendLine("void AppTask_"+task+"(void);");
            c.AppendLine("\nvoid AppTask_"+task+"(void)\n{");
            if(kv.Value.Count==0)c.AppendLine("    /* No timing/background runnable mapped. */");
            if(cycle>1)c.AppendLine("    static uint32 activation = 0U;\n");
            foreach(var call in kv.Value)
            {
                long n=call.PeriodUs>0?call.PeriodUs/baseUs:1;
                if(n==1)c.AppendLine("    "+call.Symbol+"();");
                else c.AppendLine("    if ((activation % "+n+"U) == 0U) /* every "+(call.PeriodUs/1000.0).ToString("0.###",CultureInfo.InvariantCulture)+" ms */\n    {\n        "+call.Symbol+"();\n    }");
            }
            if(cycle>1)c.AppendLine("\n    activation = (activation + 1U) % "+cycle+"U;");
            c.AppendLine("}");
        }
        h.AppendLine("\n#endif");
        File.WriteAllText(Path.Combine(inc,"Application_TaskDispatch.h"),h.ToString(),new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(src,"Application_TaskDispatch.c"),c.ToString(),new UTF8Encoding(false));
    }

    private static long PeriodUs(XmlElement ev,string swc,string run)
    {
        double ms;long us=0;
        if(double.TryParse(ev.GetAttribute("PeriodMs"),NumberStyles.Float,CultureInfo.InvariantCulture,out ms)&&ms>0&&ms<=86400000)us=(long)Math.Round(ms*1000.0);
        if(us<=0)throw new InvalidDataException("Timing event of "+swc+"/"+run+" needs a valid PeriodMs.");
        return us;
    }
    private static long Gcd(long a,long b){while(b!=0){long t=a%b;a=b;b=t;}return a;}

    private static void WriteMapping(XmlDocument m,string inc,string rep)
    {
        var h=new StringBuilder();h.AppendLine("#ifndef APPLICATION_ECU_MAPPING_H\n#define APPLICATION_ECU_MAPPING_H");foreach(XmlElement x in m.SelectNodes("/ApplicationProject/Mappings/Mapping")){string k=Macro(x.GetAttribute("InstanceName"));h.AppendLine("#define APP_"+k+"_ECU \""+Esc(x.GetAttribute("Ecu"))+"\"");h.AppendLine("#define APP_"+k+"_CORE "+IntOr(x.GetAttribute("Core"),0)+"U");h.AppendLine("#define APP_"+k+"_OS_TASK \""+Esc(x.GetAttribute("OsTask"))+"\"");h.AppendLine("#define APP_"+k+"_PRIORITY "+IntOr(x.GetAttribute("Priority"),0)+"U");}h.AppendLine("#endif");File.WriteAllText(Path.Combine(inc,"Application_EcuMapping.h"),h.ToString(),new UTF8Encoding(false));
        var rows=new List<string>{"Composition,InstanceName,SwcType,Ecu,Core,OsTask,Priority"};foreach(XmlElement x in m.SelectNodes("/ApplicationProject/Mappings/Mapping"))rows.Add(Csv(x.GetAttribute("Composition"),x.GetAttribute("InstanceName"),x.GetAttribute("SwcType"),x.GetAttribute("Ecu"),x.GetAttribute("Core"),x.GetAttribute("OsTask"),x.GetAttribute("Priority")));File.WriteAllLines(Path.Combine(rep,"Application_EcuOsMapping.csv"),rows.ToArray(),new UTF8Encoding(false));
    }
    private static void WriteComMap(XmlDocument m,string rep){var rows=new List<string>{"Swc,Port,Element,ComSignal,ComIPdu,Direction"};foreach(XmlElement x in m.SelectNodes("/ApplicationProject/ComMappings/ComMapping"))rows.Add(Csv(x.GetAttribute("Swc"),x.GetAttribute("Port"),x.GetAttribute("Element"),x.GetAttribute("ComSignal"),x.GetAttribute("ComIPdu"),x.GetAttribute("Direction")));File.WriteAllLines(Path.Combine(rep,"Application_ComMapping.csv"),rows.ToArray(),new UTF8Encoding(false));}
    private static void WriteReport(XmlDocument m,string rep){var rows=new List<string>{"Swc,Runnable,Symbol,EventType,PeriodMs,Ecu,Core,OsTask"};foreach(XmlElement r in m.SelectNodes("/ApplicationProject/Runnables/Runnable")){string swc=r.GetAttribute("Swc"),rn=r.GetAttribute("Name"),evt="",per="";XmlElement e=m.SelectSingleNode("/ApplicationProject/Events/Event[@Swc='"+X(swc)+"' and @Runnable='"+X(rn)+"']") as XmlElement;if(e!=null){evt=e.GetAttribute("Type");per=e.GetAttribute("PeriodMs");}XmlElement map=m.SelectSingleNode("/ApplicationProject/Mappings/Mapping[@SwcType='"+X(swc)+"']") as XmlElement;rows.Add(Csv(swc,rn,Symbol(r),evt,per,map==null?"":map.GetAttribute("Ecu"),map==null?"":map.GetAttribute("Core"),map==null?"":map.GetAttribute("OsTask")));}File.WriteAllLines(Path.Combine(rep,"Application_RunnableMap.csv"),rows.ToArray(),new UTF8Encoding(false));}
    private static void WriteCMake(XmlDocument m,string outDir){var s=new StringBuilder();s.AppendLine("cmake_minimum_required(VERSION 3.16)\nproject(GeneratedAutosarApplication C)\nset(CMAKE_C_STANDARD 99)\ninclude_directories(include)\nfile(GLOB APP_SRC src/*.c)\nadd_library(autosar_application STATIC ${APP_SRC})\n# Simulation only: file(GLOB RTE_STUBS simulation/*.c) and add them to a separate test target.");File.WriteAllText(Path.Combine(outDir,"CMakeLists.txt"),s.ToString(),new UTF8Encoding(false));}
    private static void WriteReadme(XmlDocument m,string outDir){var s=new StringBuilder();s.AppendLine("# Generated AUTOSAR application code skeleton");s.AppendLine();s.AppendLine("Project: `"+Attr(m.DocumentElement,"Name","Application")+"`");s.AppendLine("Target: `"+Attr(m.DocumentElement,"Target","")+"`");s.AppendLine();s.AppendLine("- `include/*_Rte.h`: RTE contract prototypes inferred from ports/interfaces.");s.AppendLine("- `src/*.c`: runnable implementation skeletons and OS task dispatch skeleton.");s.AppendLine("- `simulation/*_Rte_Stub.c`: optional host-test stubs; never combine with a real generated RTE.");s.AppendLine("- `report/Application_EcuOsMapping.csv`: SWC instance to ECU/core/task mapping.");s.AppendLine("- `report/Application_ComMapping.csv`: application data to COM signal mapping.");s.AppendLine();s.AppendLine("This is an application/RTE contract generator, not a production replacement for a qualified vendor RTE generator. Import the generated application ARXML into the target AUTOSAR toolchain and regenerate the production RTE/OS integration there.");File.WriteAllText(Path.Combine(outDir,"README.md"),s.ToString(),new UTF8Encoding(false));}

    private static string RunnablePrototype(XmlDocument m,string swc,XmlElement r){string rn=r.GetAttribute("Name"),sym=Id(Symbol(r));XmlElement ev=m.SelectSingleNode("/ApplicationProject/Events/Event[@Swc='"+X(swc)+"' and @Runnable='"+X(rn)+"' and @Type='OperationInvoked']") as XmlElement;if(ev==null)return "void "+sym+"(void)";string inf=PortInterface(m,swc,ev.GetAttribute("Port")),op=ev.GetAttribute("ElementOrOperation");return "Std_ReturnType "+sym+"("+OperationArgs(m,inf,op)+")";}
    private static bool IsServerRunnable(XmlDocument m,string swc,string rn){return m.SelectSingleNode("/ApplicationProject/Events/Event[@Swc='"+X(swc)+"' and @Runnable='"+X(rn)+"' and @Type='OperationInvoked']")!=null;}
    private static Dictionary<string,string> LoadUserBlocks(string path){var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);if(!File.Exists(path))return d;string t=File.ReadAllText(path).Replace("\r\n","\n");MatchCollection ms=Regex.Matches(t,@"/\* USER CODE BEGIN ([A-Za-z_][A-Za-z0-9_]*) \*/[ \t]*\n(?<body>.*?)\n?[ \t]*/\* USER CODE END \1 \*/",RegexOptions.Singleline);foreach(Match m in ms){string body=m.Groups["body"].Value;if(!string.IsNullOrWhiteSpace(body)&&!Regex.IsMatch(body,@"\A\s*/\* TODO: implement [^\n]*\*/\s*\z"))d[m.Groups[1].Value]=body;}return d;}
    private static string OperationArgs(XmlDocument m,string inf,string op){var a=new List<string>();foreach(XmlElement e in m.SelectNodes("/ApplicationProject/Elements/Element[@Interface='"+X(inf)+"' and @Operation='"+X(op)+"']")){string t=TypeName(e.GetAttribute("Type")),n=Id(e.GetAttribute("Name")),d=e.GetAttribute("Direction").ToUpperInvariant();a.Add((d=="OUT"||d=="INOUT")?t+" *"+n:t+" "+n);}return a.Count==0?"void":string.Join(", ",a.ToArray());}
    private static string LastArgName(string signature){int a=signature.LastIndexOf('*');if(a<0)return"";string x=signature.Substring(a+1);int e=x.IndexOf(')');if(e>=0)x=x.Substring(0,e);return Id(x.Trim());}
    private static string InterfaceKind(XmlDocument m,string inf){XmlElement x=m.SelectSingleNode("/ApplicationProject/Interfaces/Interface[@Name='"+X(inf)+"']") as XmlElement;return x==null?"SenderReceiver":x.GetAttribute("Kind");}
    private static string PortInterface(XmlDocument m,string swc,string port){XmlElement x=m.SelectSingleNode("/ApplicationProject/Ports/Port[@Swc='"+X(swc)+"' and @Name='"+X(port)+"']") as XmlElement;return x==null?"":x.GetAttribute("Interface");}
    private static string ElementType(XmlDocument m,string inf,string elem){XmlElement x=m.SelectSingleNode("/ApplicationProject/Elements/Element[@Interface='"+X(inf)+"' and @Name='"+X(elem)+"']") as XmlElement;return TypeName(x==null?"uint8":x.GetAttribute("Type"));}
    private static string TypeName(string x){return Id(string.IsNullOrWhiteSpace(x)?"uint8":x);}
    private static string Symbol(XmlElement r){string s=r.GetAttribute("Symbol");return string.IsNullOrWhiteSpace(s)?r.GetAttribute("Name"):s;}
    private static string BaseC(string s){string x=(s??"").ToLowerInvariant();foreach(string b in new[]{"boolean","uint8","sint8","uint16","sint16","uint32","sint32","uint64","sint64","float32","float64"})if(x==b)return b;return"uint8";}
    private static string Attr(XmlElement e,string n,string f){string v=e==null?"":e.GetAttribute(n);return string.IsNullOrWhiteSpace(v)?f:v;}
    private static string Id(string s){string r=Regex.Replace(s??"","[^A-Za-z0-9_]","_");if(r.Length==0)r="Unnamed";if(char.IsDigit(r[0]))r="_"+r;return r;}
    private static string Macro(string s){return Id(s).ToUpperInvariant();}
    private static string X(string s){return(s??"").Replace("'","");}
    private static string Esc(string s){return(s??"").Replace("\\","\\\\").Replace("\"","\\\"").Replace("\r"," ").Replace("\n"," ");}
    private static int IntOr(string s,int f){int v;return int.TryParse(s,out v)?v:f;}
    private static string Csv(params string[] f){return string.Join(",",f.Select(x=>"\""+(x??"").Replace("\"","\"\"")+"\"").ToArray());}
}
