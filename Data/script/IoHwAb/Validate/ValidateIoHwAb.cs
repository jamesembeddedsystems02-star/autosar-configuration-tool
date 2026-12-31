using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;

class Script
{
    public void ScriptRun(EcucBswmdManager bswmdManager, EcucInstanceManager instanceManager)
    {
        try
        {
            string baseDir = AppContext.BaseDirectory;
            string checker = Path.Combine(baseDir, "Data", "tools", "Check-IoHwAb.ps1");
            string input = Path.Combine((AppContext.GetData("EcucInstanceDirectory") as string ?? Path.Combine(baseDir, "Data", "instance")), "IoHwAb_Template.arxml");
            if (!File.Exists(checker))
                throw new FileNotFoundException("IoHwAb validator was not found.", checker);
            if (!File.Exists(input))
                throw new FileNotFoundException("Active IoHwAb ARXML was not found.", input);

            var start = new ProcessStartInfo();
            start.FileName = "powershell.exe";
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            start.RedirectStandardOutput = true;
            start.RedirectStandardError = true;
            start.ArgumentList.Add("-NoProfile");
            start.ArgumentList.Add("-ExecutionPolicy");
            start.ArgumentList.Add("Bypass");
            start.ArgumentList.Add("-File");
            start.ArgumentList.Add(checker);
            start.ArgumentList.Add("-Path");
            start.ArgumentList.Add(input);

            string output;
            string error;
            int exitCode;
            using (Process process = Process.Start(start))
            {
                if (process == null)
                    throw new InvalidOperationException("PowerShell validator process could not be started.");
                output = process.StandardOutput.ReadToEnd();
                error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                exitCode = process.ExitCode;
            }
            if (!string.IsNullOrWhiteSpace(output)) Console.WriteLine(output);
            if (!string.IsNullOrWhiteSpace(error)) Console.WriteLine(error);
            MessageBox.Show(
                exitCode == 0 ? "IoHwAb configuration validation passed.\r\n\r\n" + output : "IoHwAb configuration validation failed.\r\n\r\n" + output + error,
                "IoHwAb Validation",
                MessageBoxButtons.OK,
                exitCode == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            Console.WriteLine("IoHwAb validation failed: " + ex);
            MessageBox.Show(ex.Message, "IoHwAb Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
