/*  
 *  This file is a part of Autosar Configurator for ECU GUI based 
 *  configuration, checking and code generation.
 *  
 *  Copyright (C) 2021-2022 DJS Studio E-mail:DD-Silence@sina.cn
 *
 *  This program is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.

 *  This program is distributed in the hope that it will be useful,
 *  but WITHOUT ANY WARRANTY; without even the implied warranty of
 *  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 *  GNU General Public License for more details.

 *  You should have received a copy of the GNU General Public License
 *  along with this program.  If not, see <https://www.gnu.org/licenses/>.
 */

using System.Configuration;
using CSScriptLib;
using Ecuc.EcucBase.EBswmd;
using Ecuc.EcucBase.EInstance;
using Ecuc.EcucUi;

namespace AutosarConfigurator
{
    /// <summary>
    /// Main form.
    /// </summary>
    public partial class WdMain : Form
    {
        /// <summary>
        /// Data source of instance manager.
        /// </summary>
        private EcucInstanceManager? instanceManager;
        /// <summary>
        /// Directory the instance manager was loaded from.
        /// </summary>
        private string? loadedInstanceDirectory;
        /// <summary>
        /// Data source of bswmd manager.
        /// </summary>
        private EcucBswmdManager? bswmdManager;
        /// <summary>
        /// EcucTableLayout to display parameter.
        /// </summary>
        private EcucTableLayout? tpValue;
        /// <summary>
        /// TreeView of model.
        /// </summary>
        private EcucModelTreeView? tvModel;
        /// <summary>
        /// TreeView of validation.
        /// </summary>
        private EcucValidationTreeView? tvValidation;
        /// <summary>
        /// Reference form.
        /// </summary>
        private Reference? wdReference;

        private static string DataDirectory(string child) =>
            Path.Combine(AppContext.BaseDirectory, "Data", child);

        private static string ResolveConfiguredDirectory(string? configuredPath, string child)
        {
            var fallback = DataDirectory(child);
            if (string.IsNullOrWhiteSpace(configuredPath))
            {
                return fallback;
            }

            try
            {
                var resolved = Path.IsPathRooted(configuredPath)
                    ? Path.GetFullPath(configuredPath)
                    : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configuredPath));
                return Directory.Exists(resolved) ? resolved : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        /// <summary>
        /// Main form.
        /// </summary>
        public WdMain()
        {
            InitializeComponent();
            var adaptiveMenu = new ToolStripMenuItem("Adaptive AUTOSAR");
            adaptiveMenu.ToolTipText = "Open the dedicated Adaptive AUTOSAR configuration environment";
            adaptiveMenu.Click += (_, _) => new AdaptiveUi.AdaptiveMainForm().Show(this);
            menuStrip1.Items.Insert(1, adaptiveMenu);
            // Redirect console output to ConsoleRichTextBox
            Console.SetOut(new ConsoleRichTextBox(rtScript));
            // Read configuration
            HandleConfiguration();
        }

        /// <summary>
        /// Create EcucTableLayout.
        /// </summary>
        private void CreateTabelLayoutPanel()
        {
            splitContainer2.Panel2.Controls.Clear();
            if (wdReference != null)
            {
                tpValue = new EcucTableLayout(rtDesc, wdReference);
                splitContainer2.Panel2.Controls.Add(tpValue);
            }
        }

        /// <summary>
        /// Create tree view of model.
        /// </summary>
        private void CreateModelTreeView()
        {
            splitContainer2.Panel1.Controls.Clear();
            if (instanceManager != null && bswmdManager != null && tpValue != null)
            {
                tvModel = new EcucModelTreeView(instanceManager, bswmdManager, rtDesc, tpValue);
                splitContainer2.Panel1.Controls.Add(tvModel);
            }
        }

        /// <summary>
        /// Create tree view of validation.
        /// </summary>
        private void CreateValidationTreeView()
        {
            if (instanceManager != null && bswmdManager != null && tvModel != null)
            {
                tpValid.Controls.Clear();
                tvValidation = new EcucValidationTreeView(instanceManager, bswmdManager, tvModel);
                tpValid.Controls.Add(tvValidation);
            }
        }

        /// <summary>
        /// Create script menu according to script folder arrangement.
        /// </summary>
        /// <param name="path"></param>
        /// <param name="items"></param>
        private void CreateScriptMenu(string path, ToolStripItemCollection items)
        {
            if (!Directory.Exists(path))
            {
                Console.WriteLine($"Script directory does not exist: {path}");
                return;
            }

            var directories = Directory.GetDirectories(path).OrderBy(directory => directory, StringComparer.OrdinalIgnoreCase);
            foreach (var d in directories)
            {
                ToolStripItem item = items.Add(Path.GetFileName(d));
                if (item is ToolStripMenuItem menuItem)
                {
                    CreateScriptMenu(d, menuItem.DropDownItems);
                }
            }

            var files = Directory.GetFiles(path, "*.cs").OrderBy(file => file, StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
            {
                var item = items.Add(Path.GetFileName(file));
                item.Tag = file;
                item.MouseDown += MnScriptClickEventHandler;
            }
        }

        /// <summary>
        /// Reload operation.
        /// </summary>
        private void RefreshAll()
        {
            try
            {
                GC.Collect();
                var bswmdFiles = GetAllBswmdFiles();
                var instanceFiles = GetAllInstanceFiles();
                if (bswmdFiles.Length == 0)
                {
                    throw new InvalidOperationException($"No BSWMD ARXML files were found in {tbBswmd.Text}");
                }
                if (instanceFiles.Length == 0)
                {
                    throw new InvalidOperationException($"No instance ARXML files were found in {tbInstance.Text}");
                }

                bswmdManager = new EcucBswmdManager(bswmdFiles);
                instanceManager = new EcucInstanceManager(instanceFiles);
                loadedInstanceDirectory = Path.GetFullPath(tbInstance.Text);
                // Scripts read this value to work on the same project.
                AppDomain.CurrentDomain.SetData("EcucInstanceDirectory", loadedInstanceDirectory);
                wdReference = new Reference(instanceManager);

                CreateTabelLayoutPanel();
                CreateModelTreeView();
                if (tpValue != null && tvModel != null && tvModel.Nodes.Count > 0)
                {
                    tpValue.AddTreeNodes(tvModel.Nodes[0].Nodes);
                }
                mnScript.DropDownItems.Clear();
                CreateValidationTreeView();
                CreateScriptMenu(DataDirectory("script"), mnScript.DropDownItems);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Configuration reload failed: {ex}");
                MessageBox.Show(
                    ex.Message,
                    "AUTOSAR configuration could not be loaded",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Form load event handler.
        /// </summary>
        /// <param name="sender">Not used.</param>
        /// <param name="e">Not used.</param>
        private void WdMain_Load(object sender, EventArgs e)
        {
            RefreshAll();
        }

        /// <summary>
        /// Get all bswmd files from specified foler.
        /// </summary>
        /// <returns>Paths of all bswmd files.</returns>
        private string[] GetAllBswmdFiles()
        {
            if (!Directory.Exists(tbBswmd.Text))
            {
                throw new DirectoryNotFoundException($"BSWMD directory does not exist: {tbBswmd.Text}");
            }
            return Directory.GetFiles(tbBswmd.Text, "*.arxml")
                .OrderBy(file => file, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        /// <summary>
        /// Get all instance files from specified foler.
        /// </summary>
        /// <returns>Paths of all instance files.</returns>
        private string[] GetAllInstanceFiles()
        {
            if (!Directory.Exists(tbInstance.Text))
            {
                throw new DirectoryNotFoundException($"Instance directory does not exist: {tbInstance.Text}");
            }
            return Directory.GetFiles(tbInstance.Text, "*.arxml")
                .OrderBy(file => file, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        /// <summary>
        /// Save config of form.
        /// </summary>
        private void SaveConfiguration()
        {
            try
            {
                var config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                SetSetting(config, "BSWMD_PATH", tbBswmd.Text);
                SetSetting(config, "INSTANCE_PATH", tbInstance.Text);
                SetSetting(config, "FORM_WIDTH", Width.ToString());
                SetSetting(config, "FORM_HEIGHT", Height.ToString());
                SetSetting(config, "DISTANCE2", splitContainer2.SplitterDistance.ToString());
                SetSetting(config, "DISTANCE3", splitContainer3.SplitterDistance.ToString());
                SetSetting(config, "DISTANCE4", splitContainer4.SplitterDistance.ToString());
                config.Save();
                ConfigurationManager.RefreshSection("appSettings");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unable to save application settings: {ex.Message}");
            }
        }

        private static void SetSetting(Configuration config, string key, string value)
        {
            if (config.AppSettings.Settings[key] == null)
            {
                config.AppSettings.Settings.Add(key, value);
            }
            else
            {
                config.AppSettings.Settings[key].Value = value;
            }
        }

        private static int ReadPositiveInt(Configuration config, string key, int fallback)
        {
            var raw = config.AppSettings.Settings[key]?.Value;
            return int.TryParse(raw, out var value) && value > 0 ? value : fallback;
        }

        private static void TrySetSplitterDistance(SplitContainer container, int value)
        {
            try
            {
                container.SplitterDistance = value;
            }
            catch
            {
                // Retain the designer default if an old value no longer fits.
            }
        }

        /// <summary>
        /// Handle config of form.
        /// </summary>
        private void HandleConfiguration()
        {
            // A missing, stale, or malformed settings file must never prevent the
            // configurator from reaching the bundled data set.
            tbBswmd.Text = DataDirectory("bswmd");
            tbInstance.Text = DataDirectory("instance");

            try
            {
                var config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                tbBswmd.Text = ResolveConfiguredDirectory(config.AppSettings.Settings["BSWMD_PATH"]?.Value, "bswmd");
                tbInstance.Text = ResolveConfiguredDirectory(config.AppSettings.Settings["INSTANCE_PATH"]?.Value, "instance");

                Width = ReadPositiveInt(config, "FORM_WIDTH", Width);
                Height = ReadPositiveInt(config, "FORM_HEIGHT", Height);
                TrySetSplitterDistance(splitContainer2, ReadPositiveInt(config, "DISTANCE2", splitContainer2.SplitterDistance));
                TrySetSplitterDistance(splitContainer3, ReadPositiveInt(config, "DISTANCE3", splitContainer3.SplitterDistance));
                TrySetSplitterDistance(splitContainer4, ReadPositiveInt(config, "DISTANCE4", splitContainer4.SplitterDistance));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Application settings were ignored: {ex.Message}");
            }
        }

        /// <summary>
        /// Button of bswmd folder change.
        /// </summary>
        /// <param name="sender">Not used.</param>
        /// <param name="e">Not used</param>
        private void BtBswmd_Click(object sender, EventArgs e)
        {
            fdMain.RootFolder = Environment.SpecialFolder.LocalApplicationData;
            if (fdMain.ShowDialog() == DialogResult.OK)
            {
                tbBswmd.Text = fdMain.SelectedPath;
                SaveConfiguration();
            }
        }

        /// <summary>
        /// Button of instance folder change.
        /// </summary>
        /// <param name="sender">Not used.</param>
        /// <param name="e">Not used</param>
        private void BtInstance_Click(object sender, EventArgs e)
        {
            fdMain.RootFolder = Environment.SpecialFolder.LocalApplicationData;
            if (fdMain.ShowDialog() == DialogResult.OK)
            {
                tbInstance.Text = fdMain.SelectedPath;
                SaveConfiguration();
            }
        }

        /// <summary>
        /// Offer to save changes before they would be lost.
        /// </summary>
        /// <returns>False if the user cancels.</returns>
        private bool ConfirmUnsavedChanges()
        {
            Validate();
            if (instanceManager == null || !instanceManager.HasUnsavedChanges)
            {
                return true;
            }

            var answer = MessageBox.Show(
                "The configuration has unsaved changes. Save them now?",
                "AUTOSAR Configurator",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Warning);
            if (answer == DialogResult.Yes)
            {
                instanceManager.Save();
            }
            return answer != DialogResult.Cancel;
        }

        /// <summary>
        /// Name, size and time of every loaded instance file, to detect changes by a script.
        /// </summary>
        private string InstanceFileState()
        {
            if (loadedInstanceDirectory == null || !Directory.Exists(loadedInstanceDirectory))
            {
                return "";
            }
            return string.Join("|", new DirectoryInfo(loadedInstanceDirectory).GetFiles("*.arxml")
                .OrderBy(file => file.Name, StringComparer.Ordinal)
                .Select(file => $"{file.Name}:{file.Length}:{file.LastWriteTimeUtc.Ticks}"));
        }

        /// <summary>
        /// Save menu item click handler.
        /// </summary>
        /// <param name="sender">Not used.</param>
        /// <param name="e">Not used</param>
        private void MnSave_Click(object sender, EventArgs e)
        {
            // Commit the field being edited; a menu click does not move the focus.
            Validate();
            if (instanceManager != null)
            {
                instanceManager.Save();
            }
        }

        /// <summary>
        /// Reload menu item click handler.
        /// </summary>
        /// <param name="sender">Not used.</param>
        /// <param name="e">Not used</param>
        private void MnReload_Click(object sender, EventArgs e)
        {
            if (ConfirmUnsavedChanges())
            {
                RefreshAll();
            }
        }

        /// <summary>
        /// Quit menu item click handler.
        /// </summary>
        /// <param name="sender">Not used.</param>
        /// <param name="e">Not used</param>
        private void QuitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Close();
        }

        /// <summary>
        /// Script menu item click handler.
        /// </summary>
        /// <param name="sender">Menu item clicked</param>
        /// <param name="e">Mouse event.</param>
        private void MnScriptClickEventHandler(object? sender, MouseEventArgs e)
        {
            if (sender is ToolStripMenuItem item)
            {
                if (item.Tag is string file)
                {
                    // Scripts work on the files, so unsaved changes must reach the disk first.
                    if (!ConfirmUnsavedChanges())
                    {
                        return;
                    }

                    var stateBefore = InstanceFileState();
                    try
                    {
                        CSScript.CacheEnabled = false;
                        Console.WriteLine($"Start to compile script {file}");
                        dynamic script = CSScript.Evaluator.LoadFile(file);
                        GC.Collect();
                        script.ScriptRun(bswmdManager, instanceManager);
                        Console.WriteLine($"Script {file} executed successfully");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Script {file} failed:");
                        Console.WriteLine(ex);
                        MessageBox.Show(
                            $"{Path.GetFileNameWithoutExtension(file)} failed: {ex.Message}{Environment.NewLine}{Environment.NewLine}See the Console tab for details.",
                            "Script error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }

                    if (InstanceFileState() != stateBefore)
                    {
                        // Otherwise the next Save would write the old content back.
                        // The reload rebuilds this menu, so it must run after the click.
                        BeginInvoke(new Action(RefreshAll));
                    }
                }
            }
        }

        /// <summary>
        /// Form closing event handler.
        /// </summary>
        /// <param name="sender">Not used.</param>
        /// <param name="e">Not used.</param>
        private void WdMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!ConfirmUnsavedChanges())
            {
                e.Cancel = true;
                return;
            }
            SaveConfiguration();
        }
    }
}
