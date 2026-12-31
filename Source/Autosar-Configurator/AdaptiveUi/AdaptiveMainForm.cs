using System.ComponentModel;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace AutosarConfigurator.AdaptiveUi;

public sealed class AdaptiveMainForm : Form
{
    private readonly string modelPath = Path.Combine(AppContext.BaseDirectory, "Data", "adaptive", "AdaptiveStudioProject.json");
    private readonly TreeView navigation = new() { Dock = DockStyle.Fill, HideSelection = false };
    private readonly PropertyGrid properties = new() { Dock = DockStyle.Fill, HelpVisible = true, ToolbarVisible = true };
    private readonly DataGridView components = new() { Dock = DockStyle.Fill, AutoGenerateColumns = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, AllowUserToAddRows = false };
    private readonly RichTextBox output = new() { Dock = DockStyle.Fill, ReadOnly = true, BackColor = Color.FromArgb(22, 27, 34), ForeColor = Color.Gainsboro, Font = new Font("Consolas", 9F) };
    private readonly ToolStripStatusLabel status = new("Ready");
    private AdaptiveProject project = AdaptiveProject.CreateDefault();

    public AdaptiveMainForm()
    {
        Text = "Adaptive AUTOSAR Studio";
        Width = 1500; Height = 940; MinimumSize = new Size(1050, 700); StartPosition = FormStartPosition.CenterScreen;
        Icon = Form.ActiveForm?.Icon;
        var menu = BuildMenu();
        var tools = BuildToolbar();
        var body = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 330 };
        var right = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 590 };
        var editor = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 780 };
        var tabs = new TabControl { Dock = DockStyle.Fill };
        var overview = new TabPage("Components & Executables"); overview.Controls.Add(components);
        var architecture = new TabPage("Architecture"); architecture.Controls.Add(BuildArchitecturePanel());
        tabs.TabPages.Add(overview); tabs.TabPages.Add(architecture);
        editor.Panel1.Controls.Add(tabs); editor.Panel2.Controls.Add(properties);
        right.Panel1.Controls.Add(editor); right.Panel2.Controls.Add(output);
        body.Panel1.Controls.Add(navigation); body.Panel2.Controls.Add(right);
        var bar = new StatusStrip(); bar.Items.Add(status);
        Controls.Add(body); Controls.Add(tools); Controls.Add(menu); Controls.Add(bar);
        MainMenuStrip = menu;
        navigation.AfterSelect += (_, e) => SelectNode(e.Node);
        components.SelectionChanged += (_, _) => { if (components.CurrentRow?.DataBoundItem is AdaptiveComponent c) properties.SelectedObject = c; };
        FormClosing += (_, _) => Save(false);
        LoadProject();
    }

    private MenuStrip BuildMenu()
    {
        var m = new MenuStrip();
        var file = new ToolStripMenuItem("File");
        file.DropDownItems.Add("New Adaptive Project", null, (_, _) => NewProject());
        file.DropDownItems.Add("Open Model...", null, (_, _) => OpenModel());
        file.DropDownItems.Add("Save", null, (_, _) => Save(true));
        file.DropDownItems.Add(new ToolStripSeparator()); file.DropDownItems.Add("Close", null, (_, _) => Close());
        var model = new ToolStripMenuItem("Model");
        model.DropDownItems.Add("Add Adaptive Component", null, (_, _) => AddComponent());
        model.DropDownItems.Add("Add Executable", null, (_, _) => AddExecutable());
        model.DropDownItems.Add("Add Service Interface", null, (_, _) => AddService());
        model.DropDownItems.Add("Add Service Instance", null, (_, _) => AddInstance());
        model.DropDownItems.Add("Add Machine", null, (_, _) => AddMachine());
        var build = new ToolStripMenuItem("Build");
        build.DropDownItems.Add("Validate Model", null, (_, _) => ValidateModel(true));
        build.DropDownItems.Add("Generate Adaptive Artifacts", null, (_, _) => Generate());
        m.Items.Add(file); m.Items.Add(model); m.Items.Add(build); return m;
    }

    private ToolStrip BuildToolbar()
    {
        var t = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Dock = DockStyle.Top };
        t.Items.Add("Save", null, (_, _) => Save(true)); t.Items.Add(new ToolStripSeparator());
        t.Items.Add("+ Component", null, (_, _) => AddComponent()); t.Items.Add("+ Service", null, (_, _) => AddService());
        t.Items.Add("+ Executable", null, (_, _) => AddExecutable()); t.Items.Add(new ToolStripSeparator());
        t.Items.Add("Validate", null, (_, _) => ValidateModel(true)); t.Items.Add("Generate", null, (_, _) => Generate()); return t;
    }

    private Control BuildArchitecturePanel()
    {
        var p = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
        var title = new Label { Left = 24, Top = 20, Width = 700, Height = 32, Font = new Font("Segoe UI", 15F, FontStyle.Bold), Text = "Adaptive AUTOSAR Application Architecture" };
        p.Controls.Add(title);
        string[] layers = { "Adaptive Applications & Adaptive Software Components", "ARA APIs: com · exec · log · diag · per · crypto · phm · ucm · iam", "Adaptive Platform Functional Clusters", "POSIX OS · Network · Hardware / Hypervisor" };
        for (int i = 0; i < layers.Length; i++) p.Controls.Add(new Label { Left = 60, Top = 80 + i * 95, Width = 650, Height = 62, TextAlign = ContentAlignment.MiddleCenter, BackColor = i == 0 ? Color.FromArgb(36, 99, 170) : Color.FromArgb(225 - i * 10, 235 - i * 6, 245), ForeColor = i == 0 ? Color.White : Color.Black, Font = new Font("Segoe UI", 11F, FontStyle.Bold), Text = layers[i], BorderStyle = BorderStyle.FixedSingle });
        return p;
    }

    private void LoadProject(string? path = null)
    {
        path ??= modelPath;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(modelPath)!);
            if (File.Exists(path)) project = JsonSerializer.Deserialize<AdaptiveProject>(File.ReadAllText(path), JsonOptions()) ?? AdaptiveProject.CreateDefault();
            else project = AdaptiveProject.CreateDefault();
        }
        catch (Exception ex) { Log("Load warning: " + ex.Message); project = AdaptiveProject.CreateDefault(); }
        project.Normalize(); Bind(); status.Text = "Loaded: " + project.Name;
    }

    private void Bind()
    {
        navigation.BeginUpdate(); navigation.Nodes.Clear();
        var root = Node(project.Name, project);
        root.Nodes.Add(Node("Project Settings", project));
        var app = Node("Application Design", null);
        app.Nodes.Add(Group("Adaptive Software Components", project.Components.Cast<object>()));
        app.Nodes.Add(Group("Service Interfaces", project.ServiceInterfaces.Cast<object>()));
        app.Nodes.Add(Group("Service Instances", project.ServiceInstances.Cast<object>()));
        app.Nodes.Add(Group("Executables & Processes", project.Executables.Cast<object>())); root.Nodes.Add(app);
        var deploy = Node("Deployment", null); deploy.Nodes.Add(Group("Machines", project.Machines.Cast<object>())); deploy.Nodes.Add(Node("SOME/IP Deployment", project.SomeIp)); deploy.Nodes.Add(Node("Manifests", project.Manifests)); root.Nodes.Add(deploy);
        foreach (var category in project.Modules.GroupBy(x => x.Category)) root.Nodes.Add(Group(category.Key, category.Cast<object>()));
        navigation.Nodes.Add(root); root.Expand(); app.Expand(); deploy.Expand(); navigation.EndUpdate();
        components.DataSource = new BindingList<AdaptiveComponent>(project.Components);
        properties.SelectedObject = project;
    }

    private static TreeNode Node(string text, object? value) => new(text) { Tag = value };
    private static TreeNode Group(string text, IEnumerable<object> values) { var n = Node(text, null); foreach (var v in values) n.Nodes.Add(Node(Display(v), v)); return n; }
    private static string Display(object v) => v switch { AdaptiveModule x => x.Name, AdaptiveComponent x => x.Name, ServiceInterface x => x.Name, ServiceInstance x => x.Name, AdaptiveExecutable x => x.Name, Machine x => x.Name, _ => v.ToString() ?? "Item" };
    private void SelectNode(TreeNode? n) { if (n?.Tag != null) properties.SelectedObject = n.Tag; status.Text = n == null ? "Ready" : n.FullPath; }

    private void NewProject() { if (MessageBox.Show("Replace the current Adaptive model?", "New Project", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return; project = AdaptiveProject.CreateDefault(); Bind(); Save(true); }
    private void OpenModel() { using var d = new OpenFileDialog { Filter = "Adaptive Studio model (*.json)|*.json|All files (*.*)|*.*" }; if (d.ShowDialog() == DialogResult.OK) LoadProject(d.FileName); }
    private void Save(bool notify)
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(modelPath)!); File.WriteAllText(modelPath, JsonSerializer.Serialize(project, JsonOptions()), new UTF8Encoding(false)); status.Text = "Saved " + DateTime.Now.ToString("HH:mm:ss"); if (notify) Log("Saved model: " + modelPath); }
        catch (Exception ex) { if (notify) MessageBox.Show(ex.Message, "Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void AddComponent() { var n = Prompt("Adaptive component name", "VehicleControlComponent"); if (n == null) return; project.Components.Add(new AdaptiveComponent { Name = n, Kind = "AdaptiveApplicationSwComponentType", Executable = project.Executables.FirstOrDefault()?.Name ?? "VehicleApp", Language = "C++17", Description = "Adaptive software component" }); Bind(); }
    private void AddExecutable() { var n = Prompt("Executable name", "VehicleApp"); if (n == null) return; project.Executables.Add(new AdaptiveExecutable { Name = n, Binary = ToId(n).ToLowerInvariant(), Startup = "Auto", RestartPolicy = "OnFailure", Process = n + "Process" }); Bind(); }
    private void AddService() { var n = Prompt("Service interface name", "VehicleService"); if (n == null) return; project.ServiceInterfaces.Add(new ServiceInterface { Name = n, ServiceId = NextHex(project.ServiceInterfaces.Select(x => x.ServiceId), 0x1200), MajorVersion = 1, MinorVersion = 0, Methods = "SetMode", Events = "VehicleState", Fields = "Mode" }); Bind(); }
    private void AddInstance() { var n = Prompt("Service instance name", "VehicleServiceProvider"); if (n == null) return; project.ServiceInstances.Add(new ServiceInstance { Name = n, Interface = project.ServiceInterfaces.FirstOrDefault()?.Name ?? "VehicleService", InstanceId = NextHex(project.ServiceInstances.Select(x => x.InstanceId), 1), Role = "Provided", Address = "127.0.0.1", Port = 30509, Protocol = "UDP" }); Bind(); }
    private void AddMachine() { var n = Prompt("Machine name", "VehicleHpc"); if (n == null) return; project.Machines.Add(new Machine { Name = n, Target = "Linux_x86_64", NetworkInterface = "eth0", Address = "127.0.0.1", Os = "POSIX/Linux" }); Bind(); }

    private List<string> ValidateModel(bool show)
    {
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(project.Name)) e.Add("Project name is required.");
        if (project.Components.Count == 0) e.Add("At least one Adaptive Software Component is required.");
        if (project.Executables.Count == 0) e.Add("At least one executable is required.");
        if (project.Machines.Count == 0) e.Add("At least one machine is required.");
        CheckUnique(project.ServiceInterfaces.Select(x => x.ServiceId), "service ID", e);
        CheckUnique(project.ServiceInstances.Select(x => x.InstanceId), "instance ID", e);
        foreach (var x in project.Components) if (!project.Executables.Any(y => y.Name == x.Executable)) e.Add($"Component {x.Name} references missing executable {x.Executable}.");
        foreach (var x in project.ServiceInstances) if (!project.ServiceInterfaces.Any(y => y.Name == x.Interface)) e.Add($"Instance {x.Name} references missing interface {x.Interface}.");
        foreach (var x in project.ServiceInstances) if (x.Port is < 1 or > 65535) e.Add($"Instance {x.Name} has invalid port {x.Port}.");
        Log(e.Count == 0 ? "VALIDATION PASSED: model is internally consistent." : "VALIDATION FAILED:\n- " + string.Join("\n- ", e));
        if (show) MessageBox.Show(e.Count == 0 ? "Adaptive AUTOSAR model validation passed." : string.Join("\r\n", e), "Adaptive Validation", MessageBoxButtons.OK, e.Count == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Error);
        return e;
    }

    private void Generate()
    {
        if (ValidateModel(false).Count != 0) { MessageBox.Show("Correct validation errors before generation.", "Generation", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        try
        {
            Save(false); string dir = Path.Combine(AppContext.BaseDirectory, "Generated", "AdaptivePlatform", ToId(project.Name)); Directory.CreateDirectory(dir);
            Directory.CreateDirectory(Path.Combine(dir, "manifests")); Directory.CreateDirectory(Path.Combine(dir, "src"));
            File.WriteAllText(Path.Combine(dir, "manifests", "adaptive_project.json"), JsonSerializer.Serialize(project, JsonOptions()), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(dir, project.Name + ".arxml"), BuildArxml(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(dir, "src", "main.cpp"), BuildCpp(), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(dir, "CMakeLists.txt"), "cmake_minimum_required(VERSION 3.16)\nproject(" + ToId(project.Name) + " LANGUAGES CXX)\nset(CMAKE_CXX_STANDARD 17)\nadd_executable(" + ToId(project.Name) + " src/main.cpp)\n", new UTF8Encoding(false));
            Log("Generated Adaptive ARXML, deployment model and C++17 scaffold: " + dir); MessageBox.Show("Generation completed.\r\n\r\n" + dir, "Adaptive AUTOSAR", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Generation Error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private string BuildArxml()
    {
        var s = new StringBuilder("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<AUTOSAR xmlns=\"http://autosar.org/schema/r4.0\"><AR-PACKAGES><AR-PACKAGE><SHORT-NAME>").Append(ToId(project.Name)).Append("</SHORT-NAME><ELEMENTS>");
        foreach (var c in project.Components) s.Append("<ADAPTIVE-APPLICATION-SW-COMPONENT-TYPE><SHORT-NAME>").Append(Xml(c.Name)).Append("</SHORT-NAME><CATEGORY>").Append(Xml(c.Kind)).Append("</CATEGORY></ADAPTIVE-APPLICATION-SW-COMPONENT-TYPE>");
        foreach (var i in project.ServiceInterfaces) s.Append("<SERVICE-INTERFACE><SHORT-NAME>").Append(Xml(i.Name)).Append("</SHORT-NAME></SERVICE-INTERFACE>");
        foreach (var e in project.Executables) s.Append("<EXECUTABLE><SHORT-NAME>").Append(Xml(e.Name)).Append("</SHORT-NAME></EXECUTABLE>");
        return s.Append("</ELEMENTS></AR-PACKAGE></AR-PACKAGES></AUTOSAR>").ToString();
    }

    private string BuildCpp() => "#include <atomic>\n#include <chrono>\n#include <csignal>\n#include <thread>\n// Generated C++17 Adaptive application scaffold. Bind to the target vendor ara::exec/com/log SDK.\nstatic std::atomic_bool running{true};\nstatic void stop(int){running=false;}\nint main(){std::signal(SIGTERM,stop); while(running) std::this_thread::sleep_for(std::chrono::milliseconds(100)); return 0;}\n";
    private void Log(string text) { output.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text + Environment.NewLine); output.ScrollToCaret(); }
    private static JsonSerializerOptions JsonOptions() => new() { WriteIndented = true, PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } };
    private static string Xml(string x) => System.Security.SecurityElement.Escape(x) ?? "";
    private static string ToId(string x) { var y = Regex.Replace(x ?? "", "[^A-Za-z0-9_]", "_"); return string.IsNullOrEmpty(y) ? "Unnamed" : char.IsDigit(y[0]) ? "_" + y : y; }
    private static void CheckUnique(IEnumerable<string> v, string label, List<string> e) { foreach (var g in v.Where(x => !string.IsNullOrWhiteSpace(x)).GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Where(x => x.Count() > 1)) e.Add("Duplicate " + label + ": " + g.Key); }
    private static string NextHex(IEnumerable<string> used, int start) { var set = new HashSet<string>(used, StringComparer.OrdinalIgnoreCase); for (int n = start; n < 0xFFFF; n++) { var x = "0x" + n.ToString("X4"); if (!set.Contains(x)) return x; } return "0xFFFF"; }
    private static string? Prompt(string title, string initial) { using var f = new Form { Text = title, Width = 430, Height = 155, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false }; var t = new TextBox { Left = 18, Top = 20, Width = 375, Text = initial }; var ok = new Button { Left = 205, Top = 62, Width = 90, Text = "OK", DialogResult = DialogResult.OK }; var cancel = new Button { Left = 303, Top = 62, Width = 90, Text = "Cancel", DialogResult = DialogResult.Cancel }; f.Controls.AddRange([t, ok, cancel]); f.AcceptButton = ok; f.CancelButton = cancel; return f.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(t.Text) ? t.Text.Trim() : null; }
}

public sealed class AdaptiveProject
{
    [Category("Project")] public string Name { get; set; } = "AdaptiveVehiclePlatform";
    [Category("Project")] public string AutosarRelease { get; set; } = "R24-11";
    [Category("Project")] public string Namespace { get; set; } = "globalscalar::adaptive";
    [Category("Project")] public string Description { get; set; } = "Adaptive AUTOSAR vehicle application";
    [Browsable(false)] public List<AdaptiveComponent> Components { get; set; } = [];
    [Browsable(false)] public List<ServiceInterface> ServiceInterfaces { get; set; } = [];
    [Browsable(false)] public List<ServiceInstance> ServiceInstances { get; set; } = [];
    [Browsable(false)] public List<AdaptiveExecutable> Executables { get; set; } = [];
    [Browsable(false)] public List<Machine> Machines { get; set; } = [];
    [Browsable(false)] public List<AdaptiveModule> Modules { get; set; } = [];
    [TypeConverter(typeof(ExpandableObjectConverter))] public SomeIpConfiguration SomeIp { get; set; } = new();
    [TypeConverter(typeof(ExpandableObjectConverter))] public ManifestConfiguration Manifests { get; set; } = new();
    public void Normalize() { Components ??=[]; ServiceInterfaces ??=[]; ServiceInstances ??=[]; Executables ??=[]; Machines ??=[]; Modules ??=[]; SomeIp ??=new(); Manifests ??=new(); if (Modules.Count == 0) Modules = AdaptiveCatalog.All(); }
    public static AdaptiveProject CreateDefault() { var p = new AdaptiveProject(); p.Modules = AdaptiveCatalog.All(); p.Components.Add(new AdaptiveComponent { Name="VehicleControlComponent", Kind="AdaptiveApplicationSwComponentType", Executable="VehicleApp", Language="C++17", ProvidedServices="VehicleState", RequiredServices="Diagnostics", Description="Vehicle domain Adaptive component" }); p.ServiceInterfaces.Add(new ServiceInterface { Name="VehicleState", ServiceId="0x1234", MajorVersion=1, MinorVersion=0, Methods="SetDrivingMode", Events="VehicleSpeed", Fields="DrivingMode" }); p.ServiceInstances.Add(new ServiceInstance { Name="VehicleStateProvider", Interface="VehicleState", InstanceId="0x0001", Role="Provided", Address="127.0.0.1", Port=30509, Protocol="UDP" }); p.Executables.Add(new AdaptiveExecutable { Name="VehicleApp", Binary="vehicle_app", Process="VehicleAppProcess", Startup="Auto", RestartPolicy="OnFailure" }); p.Machines.Add(new Machine { Name="VehicleHpc", Target="Linux_x86_64", Os="POSIX/Linux", Address="127.0.0.1", NetworkInterface="eth0" }); return p; }
}

public sealed class AdaptiveComponent { [Category("Identity")] public string Name {get;set;}="Component"; [Category("Identity")] public string Kind {get;set;}="AdaptiveApplicationSwComponentType"; [Category("Deployment")] public string Executable {get;set;}=""; [Category("Implementation")] public string Language {get;set;}="C++17"; [Category("Ports & Services")] public string ProvidedServices {get;set;}=""; [Category("Ports & Services")] public string RequiredServices {get;set;}=""; [Category("Documentation")] public string Description {get;set;}=""; }
public sealed class ServiceInterface { public string Name {get;set;}="Service"; public string ServiceId {get;set;}="0x1234"; public int MajorVersion {get;set;}=1; public int MinorVersion {get;set;}=0; public string Methods {get;set;}=""; public string Events {get;set;}=""; public string Fields {get;set;}=""; }
public sealed class ServiceInstance { public string Name {get;set;}="Instance"; public string Interface {get;set;}=""; public string InstanceId {get;set;}="0x0001"; public string Role {get;set;}="Provided"; public string Address {get;set;}="127.0.0.1"; public int Port {get;set;}=30509; public string Protocol {get;set;}="UDP"; }
public sealed class AdaptiveExecutable { public string Name {get;set;}="Executable"; public string Binary {get;set;}="application"; public string Process {get;set;}="ApplicationProcess"; public string Startup {get;set;}="Auto"; public string RestartPolicy {get;set;}="OnFailure"; public int TerminationTimeoutMs {get;set;}=5000; public string FunctionGroup {get;set;}="MachineFG"; public string State {get;set;}="Running"; }
public sealed class Machine { public string Name {get;set;}="Machine"; public string Target {get;set;}="Linux_x86_64"; public string Os {get;set;}="POSIX/Linux"; public string Address {get;set;}="127.0.0.1"; public string NetworkInterface {get;set;}="eth0"; public int CpuCores {get;set;}=4; }
public sealed class AdaptiveModule { public string Category {get;set;}="Platform Services"; public string Name {get;set;}="Module"; public string Api {get;set;}=""; public bool Enabled {get;set;}=true; public string Implementation {get;set;}="Vendor SDK"; [Description("Purpose of this Adaptive Platform functional cluster.")] public string Description {get;set;}=""; public override string ToString()=>Name; }
public sealed class SomeIpConfiguration { public bool ServiceDiscovery {get;set;}=true; public int SdPort {get;set;}=30490; public int InitialDelayMinMs {get;set;}=10; public int InitialDelayMaxMs {get;set;}=100; public int TtlSeconds {get;set;}=3; public override string ToString()=>"SOME/IP + SD"; }
public sealed class ManifestConfiguration { public bool GenerateApplicationManifest {get;set;}=true; public bool GenerateExecutionManifest {get;set;}=true; public bool GenerateMachineManifest {get;set;}=true; public bool GenerateServiceInstanceManifest {get;set;}=true; public override string ToString()=>"Application · Execution · Machine · Service"; }

internal static class AdaptiveCatalog
{
    public static List<AdaptiveModule> All() =>
    [
        M("Foundation","Core Types","ara::core","Error domains, Result, Future/Promise, initialization and core data types"),
        M("Foundation","Operating System Interface","POSIX","Processes, threads, IPC, scheduling, memory and filesystem integration"),
        M("Foundation","Platform Initialization","ara::core::Initialize","Deterministic platform/application initialization and shutdown"),
        M("Communication","Communication Management","ara::com","Service discovery, proxy/skeleton, methods, events and fields"),
        M("Communication","SOME/IP Binding","SOME/IP","Service/instance/method/event deployment and serialization"),
        M("Communication","SOME/IP Service Discovery","SOME/IP-SD","Offer/find service, event groups, TTL and endpoint discovery"),
        M("Communication","DDS Binding","DDS","Optional data-centric communication binding"),
        M("Communication","Raw Data Stream","ara::com raw","Stream-oriented communication channels"),
        M("Execution & State","Execution Management","ara::exec","Process lifecycle, deterministic startup, execution dependencies and reporting"),
        M("Execution & State","State Management","ara::exec / SM","Machine and function-group state coordination"),
        M("Execution & State","Deterministic Client","ara::exec::DeterministicClient","Activation cycles and deterministic data access"),
        M("Diagnostics","Diagnostic Management","ara::diag","UDS services, diagnostic conversations, DTCs and diagnostic data"),
        M("Diagnostics","DoIP Transport","DoIP","Diagnostic communication over IP"),
        M("Safety & Health","Platform Health Management","ara::phm","Alive, deadline and logical supervision with recovery actions"),
        M("Safety & Health","Time Synchronization","ara::tsync","Synchronized time bases, clocks and status monitoring"),
        M("Security","Cryptography","ara::crypto","Keys, hashes, signatures, encryption, RNG and certificates"),
        M("Security","Identity and Access Management","IAM","Application identity, capabilities, access-control policy and authorization"),
        M("Security","Secure Communication","TLS/IPsec","Transport security and authenticated channels"),
        M("Storage","Persistency","ara::per","Key-value storage, file storage and update-safe persistent data"),
        M("Storage","Configuration Management","ara::com/config","Machine and application configuration datasets"),
        M("Update","Update and Configuration Management","ara::ucm","Software package transfer, verification, activation and rollback"),
        M("Update","Vehicle Update and Configuration Management","ara::ucm vehicle","Vehicle-level campaign coordination and status"),
        M("Network","Network Management","ara::nm","Network state coordination, wakeup and shutdown"),
        M("Network","Firewall and Routing","Platform network","Routing, filtering, VLAN and endpoint policy"),
        M("Observability","Log and Trace","ara::log","Structured logging, trace messages, severity and remote collection"),
        M("Observability","Metrics and Tracing","Platform metrics","Health, latency and resource telemetry"),
        M("Application Design","Adaptive Software Components","ARXML","Component types, ports, service dependencies and internal behavior"),
        M("Application Design","Service Interfaces","ARXML","Methods, events, fields, data types and versioning"),
        M("Application Design","Executables and Processes","Manifest","Binaries, process instances, startup and resource groups"),
        M("Application Design","Machine Design","Machine Manifest","Machines, processors, network endpoints and function groups"),
        M("Application Design","Manifest Design","Deployment","Application, execution, machine and service-instance manifests")
    ];
    private static AdaptiveModule M(string c,string n,string api,string d)=>new(){Category=c,Name=n,Api=api,Description=d};
}
