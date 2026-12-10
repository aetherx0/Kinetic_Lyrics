using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal static class Program
{
    [STAThread] static void Main(string[] args)
    {
        bool preview = Array.IndexOf(args, "--preview") >= 0;
        bool first;
        using (var mutex = new Mutex(true, "Local\\KineticLyricsWindows." + preview, out first))
        {
            if (!first) { MessageBox.Show("Kinetic Lyrics is already running. Use its notification area icon to quit."); return; }
            Desktop.SetProcessDpiAwarenessContext(new IntPtr(-4));
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var window = new Wallpaper(preview)) Application.Run(window);
        }
    }
}

internal sealed class Wallpaper : Form
{
    readonly WebView2 view = new WebView2();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly System.Windows.Forms.Timer mediaTimer = new System.Windows.Forms.Timer { Interval = 650 };
    readonly System.Windows.Forms.Timer audioTimer = new System.Windows.Forms.Timer();
    readonly MediaFeed media = new MediaFeed();
    readonly OutputSpectrum spectrum = new OutputSpectrum();
    readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 8000000 };
    readonly bool preview;
    readonly string profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KineticLyricsWindows");
    bool busy, ready, closing;
    ToolStripMenuItem lowPower;
    const string Page = "https://kinetic.local/index.html";

    internal Wallpaper(bool preview)
    {
        this.preview = preview;
        Text = "Kinetic Lyrics";
        BackColor = Color.Black;
        ClientSize = new Size(960, 540);
        if (!preview) { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; }
        Controls.Add(view);
        view.Dock = DockStyle.Fill;
        Directory.CreateDirectory(profile);
        var menu = new ContextMenuStrip();
        lowPower = new ToolStripMenuItem("Low-power mode") { CheckOnClick = true, Checked = !File.Exists(Path.Combine(profile, "full-effects")) };
        lowPower.CheckedChanged += delegate {
            var flag = Path.Combine(profile, "full-effects");
            if (lowPower.Checked) File.Delete(flag); else File.WriteAllText(flag, "");
            ApplySettings();
        };
        menu.Items.Add(lowPower);
        menu.Items.Add("Quit Kinetic Lyrics", null, delegate { Close(); });
        tray.Icon = SystemIcons.Application;
        tray.Text = "Kinetic Lyrics";
        tray.ContextMenuStrip = menu;
        tray.Visible = true;
        mediaTimer.Tick += delegate { Poll(); };
        audioTimer.Tick += delegate {
            var bins = spectrum.TakeLatest();
            if (ready && bins != null) Send("Audio", bins);
        };
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            if (!preview) Desktop.Attach(Handle);
            var root = AppDomain.CurrentDomain.BaseDirectory;
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(profile, "WebView"));
            if (closing) return;
            await view.EnsureCoreWebView2Async(env);
            if (closing) return;
            var core = view.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = preview;
            core.Settings.AreHostObjectsAllowed = false;
            core.SetVirtualHostNameToFolderMapping("kinetic.local", Path.Combine(root, "wallpaper"), CoreWebView2HostResourceAccessKind.DenyCors);
            core.NavigationStarting += (s, a) => { a.Cancel = a.Uri != Page; };
            core.NewWindowRequested += (s, a) => { a.Handled = true; };
            core.NavigationCompleted += (s, a) => {
                if (closing) return;
                if (!a.IsSuccess) {
                    MessageBox.Show("Could not open the local wallpaper: " + a.WebErrorStatus, Text);
                    Close();
                    return;
                }
                ready = true;
                ApplySettings();
                Send("Status", new { enabled = true });
                mediaTimer.Start();
                audioTimer.Start();
                spectrum.Start();
                Poll();
            };
            await core.AddScriptToExecuteOnDocumentCreatedAsync(File.ReadAllText(Path.Combine(root, "bridge.js")));
            if (!closing) core.Navigate(Page);
        }
        catch (Exception ex)
        {
            if (!closing) { MessageBox.Show(ex.Message, "Kinetic Lyrics startup"); Close(); }
        }
    }

    void ApplySettings()
    {
        audioTimer.Interval = lowPower.Checked ? 125 : 50;
        if (ready) view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new { type = "Settings", lowPower = lowPower.Checked }));
    }
    void Send(string type, object value)
    {
        if (!closing && ready) view.CoreWebView2.PostWebMessageAsJson(json.Serialize(new { type = type, value = value }));
    }
    async void Poll()
    {
        if (busy || closing) return;
        busy = true;
        try {
            await media.Update(Send);
            if (!closing) { tray.Text = "Kinetic Lyrics"; mediaTimer.Interval = 650; }
        }
        catch (Exception ex) {
            if (!closing) {
                tray.Text = ex is UnauthorizedAccessException ? "Kinetic Lyrics: Windows denied media access" : "Kinetic Lyrics: waiting for Windows media";
                mediaTimer.Interval = 5000;
                System.Diagnostics.Debug.WriteLine(ex);
            }
        }
        finally { busy = false; }
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        closing = true;
        mediaTimer.Stop();
        audioTimer.Stop();
        spectrum.Stop();
        tray.Visible = false;
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { tray.Dispose(); mediaTimer.Dispose(); audioTimer.Dispose(); }
        base.Dispose(disposing);
    }
}
