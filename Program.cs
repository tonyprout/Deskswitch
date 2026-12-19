using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

internal static class Program {
    [STAThread] static void Main() {
        using var mutex = new Mutex(true, "Local\\DeskSwitch", out bool first);
        if (!first) return;
        ApplicationConfiguration.Initialize();
        Application.Run(new Tray());
    }
}
public class Settings {
    public string LogPath {get;set;} = @"C:\Tools\Deskflow\deskflow.log";
    public string MonitorTool {get;set;} = @"C:\Tools\ControlMyMonitor\ControlMyMonitor.exe";
    public string MonitorId {get;set;} = "Primary";
    public string DesktopName {get;set;} = "Desktop";
    public string MacBookName {get;set;} = "MacBook";
    public int DesktopInput {get;set;} = 15;
    public int MacBookInput {get;set;} = 17;
    public int ConsoleInput {get;set;} = 18;
    public bool UseBrightnessProfiles {get;set;} = false;
    public int DesktopBrightness {get;set;} = 75;
    public int MacBookBrightness {get;set;} = 40;
}
internal sealed class Tray : ApplicationContext {
    readonly string config = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeskSwitch", "settings.json");
    readonly NotifyIcon icon = new() { Icon = SystemIcons.Application, Visible = true, Text = "DeskSwitch" };
    readonly ToolStripMenuItem status = new("Waiting for Deskflow") { Enabled = false };
    readonly System.Windows.Forms.Timer timer = new() { Interval = 250 };
    Settings s = new(); long offset; DateTime creation; bool initialized; string pending = ""; string? target; bool busy;
    static readonly Regex Switch = new("switch from \"[^\"]+\" to \"([^\"]+)\"", RegexOptions.Compiled);
    public Tray() {
        try { if(File.Exists(config)) s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(config)) ?? new(); } catch(Exception e) { MessageBox.Show(e.Message, "Settings could not be loaded"); }
        var menu = new ContextMenuStrip(); menu.Items.Add(status); menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Desktop display", null, async (_,_) => await Apply(s.DesktopInput, "Desktop", s.DesktopBrightness));
        menu.Items.Add("MacBook display", null, async (_,_) => await Apply(s.MacBookInput, "MacBook", s.MacBookBrightness));
        menu.Items.Add("Console display", null, async (_,_) => await Apply(s.ConsoleInput, "Console", null));
        menu.Items.Add("Settings", null, (_,_) => Edit());
        var startup = new ToolStripMenuItem("Start with Windows") { CheckOnClick = true };
        using(var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")) startup.Checked = key?.GetValue("DeskSwitch") != null;
        startup.Click += (_,_) => { try { using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"); if(startup.Checked) key.SetValue("DeskSwitch", $"\"{Application.ExecutablePath}\""); else key.DeleteValue("DeskSwitch", false); } catch(Exception e) { startup.Checked = !startup.Checked; MessageBox.Show(e.Message); } };
        menu.Items.Add(startup); menu.Items.Add("Exit", null, (_,_) => ExitThread()); icon.ContextMenuStrip = menu; icon.DoubleClick += (_,_) => Edit();
        timer.Tick += async (_,_) => await Poll(); timer.Start();
    }
    void ShowStatus(string message) { status.Text = message; icon.Text = message.Length > 63 ? message[..63] : message; }
    async Task Poll() {
        if(busy) return;
        try {
            var info = new FileInfo(s.LogPath); if(!info.Exists) { ShowStatus("Waiting for Deskflow log"); return; }
            using(var stream = new FileStream(s.LogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) {
                if(!initialized) { offset = stream.Length; creation = info.CreationTimeUtc; initialized = true; ShowStatus("Watching Deskflow"); return; }
                if(creation != info.CreationTimeUtc || stream.Length < offset) { offset = 0; pending = ""; creation = info.CreationTimeUtc; }
                stream.Position = offset; using var reader = new StreamReader(stream, Encoding.UTF8, false, 4096, true);
                var chunk = reader.ReadToEnd(); offset = stream.Position;
                if(chunk.Length > 0) { var lines = (pending + chunk).Split('\n'); pending = lines[^1]; foreach(var line in lines.Take(lines.Length-1)) { var m = Switch.Match(line); if(m.Success) target = m.Groups[1].Value; } }
            }
            var next = target; target = null;
            if(next == s.DesktopName) await Apply(s.DesktopInput, "Desktop", s.DesktopBrightness);
            else if(next == s.MacBookName) await Apply(s.MacBookInput, "MacBook", s.MacBookBrightness);
            else if(next != null) ShowStatus("Unknown Deskflow computer: " + next);
        } catch(Exception e) { ShowStatus("Log error: " + e.Message); }
    }
    async Task Apply(int input, string label, int? brightness) {
        if(busy) return; busy = true;
        try { await Command("60", input); if(s.UseBrightnessProfiles && brightness.HasValue) await Command("10", brightness.Value); ShowStatus("Display: " + label); }
        catch(Exception e) { ShowStatus("Switch failed: " + label); icon.ShowBalloonTip(3000, "DeskSwitch", e.Message, ToolTipIcon.Error); }
        finally { busy = false; }
    }
    async Task Command(string code, int value) {
        var psi = new ProcessStartInfo(s.MonitorTool) { UseShellExecute = false, CreateNoWindow = true };
        foreach(var arg in new[]{"/SetValue", s.MonitorId, code, value.ToString()}) psi.ArgumentList.Add(arg);
        using var p = Process.Start(psi) ?? throw new Exception("Could not launch ControlMyMonitor");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        try { await p.WaitForExitAsync(timeout.Token); } catch(OperationCanceledException) { try { p.Kill(); } catch {} throw new Exception("Monitor command timed out"); }
        if(p.ExitCode != 0) throw new Exception($"ControlMyMonitor returned {p.ExitCode}");
    }
    void Edit() {
        if(busy) return; timer.Stop();
        try {
            var draft = JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(s))!;
            using var form = new Form { Text = "DeskSwitch settings", Width = 700, Height = 530, StartPosition = FormStartPosition.CenterScreen };
            var grid = new PropertyGrid { SelectedObject = draft, Dock = DockStyle.Fill, ToolbarVisible = false };
            var save = new Button { Text = "Save", Dock = DockStyle.Bottom, Height = 36, DialogResult = DialogResult.OK };
            form.Controls.Add(grid); form.Controls.Add(save); form.AcceptButton = save;
            if(form.ShowDialog() == DialogResult.OK) {
                if(!File.Exists(draft.MonitorTool)) { MessageBox.Show("ControlMyMonitor executable not found."); return; }
                if(new[]{draft.DesktopBrightness,draft.MacBookBrightness}.Any(x=>x<0||x>100)) { MessageBox.Show("Brightness must be 0–100."); return; }
                Directory.CreateDirectory(Path.GetDirectoryName(config)!); File.WriteAllText(config, JsonSerializer.Serialize(draft,new JsonSerializerOptions{WriteIndented=true})); s = draft; initialized = false; pending = ""; target = null;
            }
        } catch(Exception e) { MessageBox.Show(e.Message); } finally { timer.Start(); }
    }
    protected override void ExitThreadCore() { timer.Stop(); timer.Dispose(); icon.Visible = false; icon.Dispose(); base.ExitThreadCore(); }
}
