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
            string exampleDir=Path.Combine(baseDir,"Data","examples","tc375_uds_mcmcan");
            string cfgPath=Path.Combine(exampleDir,"UdsProjectConfig.ini");
            string templateDir=Path.Combine(exampleDir,"project_template");
            if(!File.Exists(cfgPath)||!Directory.Exists(templateDir))throw new Exception("TC375 UDS example pack is incomplete.");
            var cfg=LoadIni(cfgPath);
            Validate(cfg);
            string projectName=SafeName(Get(cfg,"ProjectName","TC375_UDS_MCMCAN"));
            string outDir=Path.Combine(baseDir,"Generated",projectName);
            if(Directory.Exists(outDir))Directory.Delete(outDir,true);
            Directory.CreateDirectory(outDir);
            CopyDirectory(templateDir,outDir);

            var tokens=BuildTokens(cfg);
            var dids=ReadCsv(Path.Combine(exampleDir,"dids.csv"),8); var dtcs=ReadCsv(Path.Combine(exampleDir,"dtcs.csv"),4);
            AddDidTokens(dids,tokens); AddDtcTokens(dtcs,tokens);
            ReplaceTokens(outDir,tokens);

            string configDir=Path.Combine(outDir,"config"); Directory.CreateDirectory(configDir);
            File.Copy(cfgPath,Path.Combine(configDir,"UdsProjectConfig.ini"),true);
            foreach(string name in new[]{"uds_services.csv","dids.csv","dtcs.csv"})
            {
                string src=Path.Combine(exampleDir,name); if(File.Exists(src))File.Copy(src,Path.Combine(configDir,name),true);
            }
            WriteReadme(outDir,cfg);
            WriteGenerationReport(outDir,cfg,dids,dtcs);

            MessageBox.Show("TC375 UDS/MCMCAN example generated successfully.\r\n\r\nOutput:\r\n"+outDir+"\r\n\r\nHost smoke test: build CMakeLists.txt with a desktop C compiler.\r\nTarget: add build\\Tasking_AurixStudio.mk sources to your working TC375 MCMCAN/iLLD project and merge the startup/1ms hooks.","TC375 UDS code generation",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        catch(Exception ex){MessageBox.Show(ex.ToString(),"TC375 UDS code generation",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }

    private static void Validate(Dictionary<string,string>c)
    {
        uint phys=ParseUInt(Get(c,"PhysicalRequestId","0x7E0")); uint func=ParseUInt(Get(c,"FunctionalRequestId","0x7DF")); uint resp=ParseUInt(Get(c,"ResponseId","0x7E8"));
        if(phys>0x7FFu||func>0x7FFu||resp>0x7FFu)throw new Exception("This example requires standard 11-bit diagnostic CAN IDs.");
        if(phys==func||phys==resp||func==resp)throw new Exception("Physical, functional and response CAN IDs must be unique.");
        if(GetInt(c,"CanDlc",8)!=8)throw new Exception("This example is Classical CAN ISO-TP and requires CanDlc=8.");
        if(GetInt(c,"CanNode",0)!=0||GetInt(c,"CanControllerId",0)!=0)throw new Exception("This example supports CAN0 node 0 only. Set CanNode=0 and CanControllerId=0.");
        int max=GetInt(c,"MaxDiagnosticPayload",1024);if(max<64||max>4095)throw new Exception("MaxDiagnosticPayload must be 64..4095.");
    }

    private static Dictionary<string,string> BuildTokens(Dictionary<string,string> c)
    {
        uint phys=ParseUInt(Get(c,"PhysicalRequestId","0x7E0")); uint func=ParseUInt(Get(c,"FunctionalRequestId","0x7DF")); uint resp=ParseUInt(Get(c,"ResponseId","0x7E8")); uint mask=ParseUInt(Get(c,"CanIdMask","0x7FF")); uint padding=ParseUInt(Get(c,"PaddingByte","0x55"));
        double stSec=GetInt(c,"CanTpSTminMs",5)/1000.0;
        var t=new Dictionary<string,string>();
        t["@@PROJECT_NAME@@"]=Get(c,"ProjectName","TC375_UDS_MCMCAN"); t["@@DEVICE@@"]=Get(c,"Device","SAK-TC375TP-96F300W-AA");
        t["@@CAN_CONTROLLER_ID@@"]=Get(c,"CanControllerId","0"); t["@@CAN_NODE@@"]=Get(c,"CanNode","0"); t["@@CAN_NOMINAL_BAUDRATE@@"]=Get(c,"CanNominalBaudRate","500000"); t["@@CAN_DATA_BAUDRATE@@"]=Get(c,"CanDataBaudRate","2000000"); t["@@CAN_DLC@@"]=Get(c,"CanDlc","8");
        t["@@PHYSICAL_REQUEST_ID@@"]="0x"+phys.ToString("X",CultureInfo.InvariantCulture); t["@@FUNCTIONAL_REQUEST_ID@@"]="0x"+func.ToString("X",CultureInfo.InvariantCulture); t["@@RESPONSE_ID@@"]="0x"+resp.ToString("X",CultureInfo.InvariantCulture); t["@@CAN_ID_MASK@@"]="0x"+mask.ToString("X",CultureInfo.InvariantCulture);
        t["@@PHYSICAL_REQUEST_ID_DEC@@"]=phys.ToString(CultureInfo.InvariantCulture); t["@@FUNCTIONAL_REQUEST_ID_DEC@@"]=func.ToString(CultureInfo.InvariantCulture); t["@@RESPONSE_ID_DEC@@"]=resp.ToString(CultureInfo.InvariantCulture);
        t["@@CANTP_BLOCK_SIZE@@"]=Get(c,"CanTpBlockSize","8"); t["@@CANTP_STMIN_MS@@"]=Get(c,"CanTpSTminMs","5"); t["@@CANTP_STMIN_SEC@@"]=stSec.ToString("0.000",CultureInfo.InvariantCulture);
        t["@@CANTP_N_AS_MS@@"]=Get(c,"CanTpNAsMs","1000"); t["@@CANTP_N_BS_MS@@"]=Get(c,"CanTpNBsMs","1000"); t["@@CANTP_N_CS_MS@@"]=Get(c,"CanTpNCsMs","1000"); t["@@CANTP_N_AR_MS@@"]=Get(c,"CanTpNArMs","1000"); t["@@CANTP_N_BR_MS@@"]=Get(c,"CanTpNBrMs","1000"); t["@@CANTP_N_CR_MS@@"]=Get(c,"CanTpNCrMs","1000");
        t["@@CANTP_MAIN_MS@@"]=Get(c,"CanTpMainFunctionMs","1"); t["@@DCM_MAIN_MS@@"]=Get(c,"DcmMainFunctionMs","1"); t["@@DCM_P2_MS@@"]=Get(c,"DcmP2ServerMaxMs","50"); t["@@DCM_P2STAR_MS@@"]=Get(c,"DcmP2StarServerMaxMs","5000"); t["@@DCM_S3_MS@@"]=Get(c,"DcmS3ServerMs","5000"); t["@@MAX_PAYLOAD@@"]=Get(c,"MaxDiagnosticPayload","1024");
        t["@@PADDING_ENABLED@@"]=Get(c,"PaddingEnabled","true").Equals("true",StringComparison.OrdinalIgnoreCase)?"1":"0"; t["@@PADDING_BYTE@@"]="0x"+padding.ToString("X2",CultureInfo.InvariantCulture); t["@@PADDING_BYTE_DEC@@"]=padding.ToString(CultureInfo.InvariantCulture);
        t["@@SECURITY_XOR_KEY@@"]=Get(c,"DemoSecurityXorKey","0xA55A5AA5"); t["@@RX_PORT@@"]=Get(c,"RxPort","P20.7"); t["@@TX_PORT@@"]=Get(c,"TxPort","P20.8"); t["@@RX_ILLD_SYMBOL@@"]=Get(c,"RxIlldSymbol","IfxCan_RXD00B_P20_7_IN"); t["@@TX_ILLD_SYMBOL@@"]=Get(c,"TxIlldSymbol","IfxCan_TXD00_P20_8_OUT");
        return t;
    }

    private static List<string[]> ReadCsv(string path,int minColumns)
    {
        var rows=new List<string[]>(); string[] lines=File.ReadAllLines(path);
        for(int i=1;i<lines.Length;i++)
        {
            if(lines[i].Trim().Length==0)continue;
            string[] f=lines[i].Split(',').Select(x=>x.Trim()).ToArray();
            if(f.Length<minColumns)throw new Exception(Path.GetFileName(path)+" line "+(i+1)+": expected at least "+minColumns+" columns.");
            rows.Add(f);
        }
        if(rows.Count==0)throw new Exception(Path.GetFileName(path)+" has no entries.");
        return rows;
    }

    // Columns: DID,Name,Length,Read,Write,Session,Security,InitialValue
    private static void AddDidTokens(List<string[]> rows,Dictionary<string,string> tokens)
    {
        var storage=new List<string>(); var table=new List<string>(); var seen=new HashSet<uint>();
        foreach(string[] f in rows)
        {
            string at="dids.csv, DID "+f[0]+": "; uint did=ParseUInt(f[0]); int length;
            if(did>0xFFFFu)throw new Exception(at+"must be a 16-bit value.");
            if(!seen.Add(did))throw new Exception(at+"is listed twice.");
            if(!int.TryParse(f[2],out length)||length<1||length>4092)throw new Exception(at+"Length must be 1..4092.");
            string session=f[5].ToUpperInvariant(),security=f[6].ToUpperInvariant();
            string sessionC=session=="ALL"?"0u":session=="EXTENDED"?"UDS_SESSION_EXTENDED":session=="PROGRAMMING"?"UDS_SESSION_PROGRAMMING":null;
            if(sessionC==null)throw new Exception(at+"Session must be ALL, EXTENDED or PROGRAMMING.");
            if(security!="NONE"&&security!="LEVEL1")throw new Exception(at+"Security must be NONE or LEVEL1.");
            string name="g_did_"+did.ToString("X4",CultureInfo.InvariantCulture);
            storage.Add("static uint8 "+name+"["+length+"] = { "+string.Join(", ",InitialBytes(f[7],length,at).Select(b=>"0x"+b.ToString("X2")+"u").ToArray())+" }; /* "+CText(f[1])+" */");
            table.Add("    { 0x"+did.ToString("X4",CultureInfo.InvariantCulture)+"u, "+name+", "+length+"u, "+Flag(f[3],at)+", "+Flag(f[4],at)+", "+sessionC+", "+(security=="LEVEL1"?"TRUE":"FALSE")+" }");
        }
        tokens["@@DID_STORAGE@@"]=string.Join("\n",storage.ToArray()); tokens["@@DID_TABLE@@"]=string.Join(",\n",table.ToArray());
    }

    // Columns: DTC,Name,InitialStatus,Description
    private static void AddDtcTokens(List<string[]> rows,Dictionary<string,string> tokens)
    {
        var table=new List<string>(); var seen=new HashSet<uint>();
        foreach(string[] f in rows)
        {
            string at="dtcs.csv, DTC "+f[0]+": "; uint dtc=ParseUInt(f[0]),status=ParseUInt(f[2]);
            if(dtc>=0xFFFFFFu)throw new Exception(at+"must be below 0xFFFFFF.");
            if(status>0xFFu)throw new Exception(at+"InitialStatus must be one byte.");
            if(!seen.Add(dtc))throw new Exception(at+"is listed twice.");
            table.Add("    { 0x"+dtc.ToString("X6",CultureInfo.InvariantCulture)+"u, 0x"+status.ToString("X2",CultureInfo.InvariantCulture)+"u, \""+CText(f[1])+"\" }");
        }
        tokens["@@DTC_TABLE@@"]=string.Join(",\n",table.ToArray());
    }

    // Text with exactly Length characters, or hexadecimal with two digits per byte.
    private static byte[] InitialBytes(string value,int length,string at)
    {
        if(value.Length==length&&value.All(c=>c>=0x20&&c<0x7F))return value.Select(c=>(byte)c).ToArray();
        if(value.Length==2*length&&value.All(Uri.IsHexDigit))return Enumerable.Range(0,length).Select(i=>Convert.ToByte(value.Substring(2*i,2),16)).ToArray();
        throw new Exception(at+"InitialValue must be "+length+" characters of text or "+(2*length)+" hexadecimal digits.");
    }
    private static string Flag(string s,string at){if(s=="1")return"TRUE";if(s=="0")return"FALSE";throw new Exception(at+"Read and Write must be 0 or 1.");}
    private static string CText(string s){return new string((s??"").Select(c=>char.IsLetterOrDigit(c)&&c<0x80||c=='_'||c==' '||c=='-'?c:'_').ToArray());}

    private static void ReplaceTokens(string root,Dictionary<string,string> tokens)
    {
        var textExt=new HashSet<string>(new[]{".c",".h",".md",".txt",".ini",".mk",".arxml",".xml",".csv",".dbc",".ps1",".cmd"},StringComparer.OrdinalIgnoreCase);
        foreach(string p in Directory.GetFiles(root,"*",SearchOption.AllDirectories))
        {
            string ext=Path.GetExtension(p); if(!textExt.Contains(ext)&&!Path.GetFileName(p).Equals("CMakeLists.txt",StringComparison.OrdinalIgnoreCase))continue;
            string s=File.ReadAllText(p); foreach(var kv in tokens)s=s.Replace(kv.Key,kv.Value); File.WriteAllText(p,s,new UTF8Encoding(false));
        }
    }

    private static void CopyDirectory(string src,string dst)
    {
        Directory.CreateDirectory(dst); foreach(string d in Directory.GetDirectories(src,"*",SearchOption.AllDirectories))Directory.CreateDirectory(d.Replace(src,dst)); foreach(string f in Directory.GetFiles(src,"*",SearchOption.AllDirectories)){string o=f.Replace(src,dst);Directory.CreateDirectory(Path.GetDirectoryName(o));File.Copy(f,o,true);}
    }

    private static void WriteReadme(string outDir,Dictionary<string,string> c)
    {
        var s=new StringBuilder();s.AppendLine("# "+Get(c,"ProjectName","TC375_UDS_MCMCAN"));s.AppendLine();s.AppendLine("Generated by AUTOSAR Configurator TC375 UDS example generator.");s.AppendLine();s.AppendLine("## Transport");s.AppendLine("- Target: `"+Get(c,"Device","TC375")+"`");s.AppendLine("- MCMCAN CAN0 Node "+Get(c,"CanNode","0")+", "+Get(c,"CanNominalBaudRate","500000")+" bit/s, Classical CAN 8-byte frames");s.AppendLine("- Physical request: `"+Get(c,"PhysicalRequestId","0x7E0")+"`");s.AppendLine("- Functional request: `"+Get(c,"FunctionalRequestId","0x7DF")+"`");s.AppendLine("- ECU response: `"+Get(c,"ResponseId","0x7E8")+"`");s.AppendLine("- ISO-TP BS="+Get(c,"CanTpBlockSize","8")+", STmin="+Get(c,"CanTpSTminMs","5")+" ms");s.AppendLine();s.AppendLine("## Layers");s.AppendLine("`MCMCAN/iLLD -> CanIf-like adapter -> ISO-TP/CanTp -> PduR-like router -> DCM -> application callouts / DEM example`");s.AppendLine();s.AppendLine("## Host test");s.AppendLine("```sh\ncmake -S . -B build-host\ncmake --build build-host\n./build-host/uds_host_demo\n```");s.AppendLine();s.AppendLine("## TC375 target integration");s.AppendLine("1. Import the official Infineon `MCMCAN_1_KIT_TC375_LK` example into AURIX Development Studio, or use your already working MCMCAN project.");s.AppendLine("2. Add `include/` and the target sources listed in `build/Tasking_AurixStudio.mk`.");s.AppendLine("3. Define `UDS_TARGET_AURIX=1`.");s.AppendLine("4. Verify `"+Get(c,"RxIlldSymbol","")+"` and `"+Get(c,"TxIlldSymbol","")+"` against the installed `IfxCan_PinMap.h`.");s.AppendLine("5. Call `Uds_Example_StartupHook()` after clocks/ports are ready and `Uds_Example_1msTask()` every 1 ms.");s.AppendLine();s.AppendLine("## Production boundary");s.AppendLine("This is an educational/integration example, not a certified AUTOSAR DCM/CanTp/DEM implementation. The 0x27 algorithm is intentionally weak and must be replaced with an OEM security design. Flash download services are disabled.");File.WriteAllText(Path.Combine(outDir,"README.md"),s.ToString(),new UTF8Encoding(false));
    }

    private static void WriteGenerationReport(string outDir,Dictionary<string,string> c,List<string[]> dids,List<string[]> dtcs)
    {
        string report=Path.Combine(outDir,"report");Directory.CreateDirectory(report);var s=new StringBuilder();s.AppendLine("TC375 UDS/MCMCAN Generation Report");s.AppendLine("Generated="+DateTime.Now.ToString("s"));s.AppendLine("Project="+Get(c,"ProjectName",""));s.AppendLine("Device="+Get(c,"Device",""));s.AppendLine("CAN="+Get(c,"CanNominalBaudRate","")+" bps");s.AppendLine("PhysicalRequest="+Get(c,"PhysicalRequestId",""));s.AppendLine("FunctionalRequest="+Get(c,"FunctionalRequestId",""));s.AppendLine("Response="+Get(c,"ResponseId",""));s.AppendLine("Services=0x10,0x11,0x14,0x19,0x22,0x27,0x28,0x2E,0x31,0x3E,0x85");s.AppendLine("DIDs="+string.Join(",",dids.Select(x=>x[0]).ToArray()));s.AppendLine("DTCs="+string.Join(",",dtcs.Select(x=>x[0]).ToArray()));s.AppendLine("SecurityAccess=DEMO_ONLY");File.WriteAllText(Path.Combine(report,"GenerationReport.txt"),s.ToString(),new UTF8Encoding(false));
    }

    private static Dictionary<string,string> LoadIni(string p){var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(string raw in File.ReadAllLines(p)){string x=raw.Trim();if(x.Length==0||x.StartsWith("#")||x.StartsWith(";"))continue;int i=x.IndexOf('=');if(i>0)d[x.Substring(0,i).Trim()]=x.Substring(i+1).Trim();}return d;}
    private static string Get(Dictionary<string,string>d,string k,string f){string v;return d.TryGetValue(k,out v)?v:f;}
    private static int GetInt(Dictionary<string,string>d,string k,int f){int v;return int.TryParse(Get(d,k,""),out v)?v:f;}
    private static uint ParseUInt(string s){s=(s??"").Trim();uint v;if(s.StartsWith("0x",StringComparison.OrdinalIgnoreCase)){if(uint.TryParse(s.Substring(2),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out v))return v;}else if(uint.TryParse(s,out v))return v;throw new Exception("Invalid numeric value: "+s);}
    private static string SafeName(string s){var b=new StringBuilder();foreach(char c in s??"")b.Append(char.IsLetterOrDigit(c)||c=='_'||c=='-'?c:'_');return b.Length==0?"TC375_UDS_MCMCAN":b.ToString();}
}
