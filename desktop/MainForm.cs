using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace EchosHud;

/// <summary>
/// Schlankes Hostfenster: zeigt die eingebettete HTML-Oberfläche in WebView2 an.
/// Keine Netzwerkzugriffe, keine Navigation außerhalb der App, kein Zugriff auf andere Prozesse.
/// </summary>
internal sealed class MainForm : Form
{
    private const string Host = "echos.local";
    private static readonly Color Backdrop = Color.FromArgb(6, 6, 9);
    private static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ECHOS");
    private static readonly string WindowFile = Path.Combine(Root, "window.json");

    private readonly WebView2 _web = new()
    {
        Dock = DockStyle.Fill,
        DefaultBackgroundColor = Backdrop,
    };

    public MainForm()
    {
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        Text = "ECHOS";
        BackColor = Backdrop;
        MinimumSize = new Size(760, 480);
        try { Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath ?? Application.ExecutablePath); } catch { /* Standardsymbol */ }

        ApplyStartBounds();

        Controls.Add(_web);
        Load += async (_, _) => await InitAsync();
        FormClosing += (_, _) => SaveBounds();
    }

    /// <summary>Startgröße und -position: gespeicherte Werte, sonst zentriert; immer in den sichtbaren Bereich geklemmt (Bug 11/14).</summary>
    private void ApplyStartBounds()
    {
        StartPosition = FormStartPosition.Manual;
        Rectangle? stored = LoadBounds();
        Rectangle wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);

        if (stored is Rectangle s && IsVisibleOnAnyScreen(s))
        {
            Bounds = s;
            return;
        }

        int w = Math.Min(1330, wa.Width - 40);
        int h = Math.Min(760, wa.Height - 40);
        Size = new Size(Math.Max(MinimumSize.Width, w), Math.Max(MinimumSize.Height, h));
        Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);
    }

    private static bool IsVisibleOnAnyScreen(Rectangle r)
    {
        // Mindestens eine kleine Ecke muss auf einem Monitor liegen, sonst wäre das Fenster unerreichbar.
        var probe = new Rectangle(r.X, r.Y, Math.Max(80, r.Width / 4), Math.Max(60, r.Height / 4));
        foreach (Screen sc in Screen.AllScreens)
            if (sc.WorkingArea.IntersectsWith(probe)) return true;
        return false;
    }

    private Rectangle? LoadBounds()
    {
        try
        {
            if (!File.Exists(WindowFile)) return null;
            var w = JsonSerializer.Deserialize<WinBox>(File.ReadAllText(WindowFile));
            if (w is null || w.W < MinimumSize.Width || w.H < MinimumSize.Height) return null;
            _startMaximized = w.Max;   // Maximieren erst nach dem Laden der Oberfläche
            return new Rectangle(w.X, w.Y, w.W, w.H);
        }
        catch { return null; }
    }

    private bool _startMaximized;

    private void SaveBounds()
    {
        try
        {
            Directory.CreateDirectory(Root);
            Rectangle b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            var w = new WinBox
            {
                X = b.X, Y = b.Y, W = b.Width, H = b.Height,
                Max = WindowState == FormWindowState.Maximized
            };
            File.WriteAllText(WindowFile, JsonSerializer.Serialize(w));
        }
        catch { /* Fenstergröße nicht speicherbar – unkritisch */ }
    }

    private sealed class WinBox
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int W { get; set; }
        public int H { get; set; }
        public bool Max { get; set; }
    }

    private async Task InitAsync()
    {
        try
        {
            if (_startMaximized) WindowState = FormWindowState.Maximized;

            string uiDir = Path.Combine(Root, "ui");
            Directory.CreateDirectory(uiDir);

            // Oberfläche aus der .exe in eine Datei pro Benutzer entpacken
            using (Stream src = typeof(MainForm).Assembly.GetManifestResourceStream("ui.html")
                                ?? throw new InvalidOperationException("Eingebettete Oberfläche fehlt."))
            using (FileStream dst = File.Create(Path.Combine(uiDir, "index.html")))
            {
                src.CopyTo(dst);
            }

            CoreWebView2Environment env;
            try
            {
                env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Root, "WebView2"));
                await _web.EnsureCoreWebView2Async(env);
            }
            catch (WebView2RuntimeNotFoundException)
            {
                Fatal("Die Microsoft Edge WebView2 Runtime ist nicht installiert.\n\n" +
                      "Sie ist unter Windows 11 normalerweise vorhanden und kann kostenlos bei Microsoft heruntergeladen werden.");
                return;
            }

            CoreWebView2 core = _web.CoreWebView2;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = true;   // Bug 15: Rechtsklick-Einfügen wieder möglich
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.Settings.IsGeneralAutofillEnabled = false;
#if !DEBUG
            core.Settings.AreDevToolsEnabled = false;
#endif
            core.SetVirtualHostNameToFolderMapping(Host, uiDir, CoreWebView2HostResourceAccessKind.Deny);

            // Nur die eigene Oberfläche zulassen
            core.NavigationStarting += (_, e) =>
            {
                if (!e.Uri.StartsWith($"https://{Host}/", StringComparison.OrdinalIgnoreCase) &&
                    !e.Uri.StartsWith("blob:", StringComparison.OrdinalIgnoreCase))
                {
                    e.Cancel = true;
                }
            };
            core.NewWindowRequested += (_, e) => e.Handled = true;

            // Fenster-Buttons der Oberfläche (Minimieren / Schließen)
            core.WebMessageReceived += (_, e) =>
            {
                string? msg;
                try { msg = e.TryGetWebMessageAsString(); } catch { return; }
                switch (msg)
                {
                    case "min": WindowState = FormWindowState.Minimized; break;
                    case "close": Close(); break;
                }
            };

            _web.Source = new Uri($"https://{Host}/index.html");
        }
        catch (Exception ex)
        {
            // Bug 12: jeden Startfehler verständlich melden statt mit .NET-Fehlerdialog abzustürzen
            Fatal("ECHOS konnte nicht gestartet werden.\n\n" + ex.Message);
        }
    }

    private void Fatal(string message)
    {
        MessageBox.Show(this, message, "ECHOS", MessageBoxButtons.OK, MessageBoxIcon.Error);
        Close();
    }

    // Dunkle Titelleiste passend zur Oberfläche (Windows 10 20H1+ / Windows 11)
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int on = 1;
        _ = DwmSetWindowAttribute(Handle, 20, ref on, sizeof(int));          // DWMWA_USE_IMMERSIVE_DARK_MODE
        int caption = Backdrop.R | (Backdrop.G << 8) | (Backdrop.B << 16);    // COLORREF (BGR)
        _ = DwmSetWindowAttribute(Handle, 35, ref caption, sizeof(int));     // DWMWA_CAPTION_COLOR (Windows 11)
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
}
