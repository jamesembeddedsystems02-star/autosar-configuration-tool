using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        string baseDir = AppContext.BaseDirectory;
        string inst = (AppContext.GetData("EcucInstanceDirectory") as string ?? Path.Combine(baseDir, "Data", "instance"));
        string[] modules = { "Crypto", "CryIf", "Csm", "KeyM", "SecOC", "Crc" };
        var lines = new List<string>();
        lines.Add("AUTOSAR Crypto/Security stack status:");
        foreach (string m in modules)
        {
            string file = Path.Combine(inst, m + "_Template.arxml");
            bool present = File.Exists(file);
            lines.Add((present ? "[OK] " : "[MISSING] ") + m + " - " + (present ? Path.GetFileName(file) : "instance template not found"));
        }
        lines.Add("");
        lines.Add("Typical dependency flow: Csm -> CryIf -> Crypto driver; KeyM manages keys/certificates; SecOC uses Csm for authentication/freshness protection.");
        lines.Add("Configure driver-object references, keys, jobs/queues, primitives, SecOC PDU mappings, freshness values and callbacks for the target ECU/HSM.");
        string text = string.Join(Environment.NewLine, lines);
        Console.WriteLine(text);
        MessageBox.Show(text, "Crypto Stack Check", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
