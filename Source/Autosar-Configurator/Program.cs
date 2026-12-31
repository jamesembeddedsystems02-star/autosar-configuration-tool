namespace AutosarConfigurator
{
    internal static class Program
    {
        private static readonly object LogLock = new();

        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Directory.SetCurrentDirectory(AppContext.BaseDirectory);

            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, args) =>
            {
                LogUnhandledException(args.Exception);
                MessageBox.Show(
                    $"An unexpected error occurred. Details were written to Logs\\AutosarConfigurator-crash.log.{Environment.NewLine}{Environment.NewLine}{args.Exception.Message}",
                    "AUTOSAR Configurator",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };
            AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            {
                var exception = args.ExceptionObject as Exception
                    ?? new Exception($"Unhandled error: {args.ExceptionObject}");
                LogUnhandledException(exception);
            };
            Application.Run(new WdMain());
        }

        private static void LogUnhandledException(Exception exception)
        {
            try
            {
                lock (LogLock)
                {
                    var logDirectory = Path.Combine(AppContext.BaseDirectory, "Logs");
                    Directory.CreateDirectory(logDirectory);
                    var logFile = Path.Combine(logDirectory, "AutosarConfigurator-crash.log");
                    File.AppendAllText(
                        logFile,
                        $"[{DateTimeOffset.Now:O}] {exception}{Environment.NewLine}{Environment.NewLine}");
                }
            }
            catch
            {
                // Logging must never hide the original application failure.
            }
        }
    }
}
