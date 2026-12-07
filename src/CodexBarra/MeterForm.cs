using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.Win32;

namespace CodexBarra;

internal sealed class MeterForm : Form
{
    private readonly System.Windows.Forms.Timer positionTimer = new() { Interval = 750 };
    private readonly System.Windows.Forms.Timer refreshTimer = new() { Interval = 60000 };
    private readonly CancellationTokenSource closing = new();
    private readonly ToolTip tip = new() { AutoPopDelay = 15000, InitialDelay = 300, ReshowDelay = 100 };
    private readonly ContextMenuStrip menu = new();
    private readonly NotifyIcon tray;
    private readonly ToolStripMenuItem fiveLine = new(), fiveReset = new(), weeklyLine = new(), weeklyReset = new(), statusLine = new(), startup = new("Iniciar con Windows");
    private static readonly string DataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodexBarra");
    private static readonly string PreferencesFile = Path.Combine(DataDirectory, "preferences.json");
    private readonly Color surface = Color.FromArgb(22, 34, 52);
    private UsageSnapshot? snapshot;
    private DateTimeOffset? lastRead;
    private bool busy, failed;
    private string? error;
    private int shift;
    private bool mouseOver;

    public MeterForm()
    {
        Text = "Codex · Límites restantes";
        AccessibleName = Text;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = surface;
        ForeColor = Color.White;
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        Size = new Size(224, 32);
        LoadPreferences();

        menu.Font = new Font("Segoe UI", 10);
        foreach (var item in new[] { fiveLine, fiveReset, weeklyLine, weeklyReset, statusLine }) item.Enabled = false;
        var heading = new ToolStripMenuItem("CODEX · USO RESTANTE") { Enabled = false };
        menu.Items.AddRange([heading, new ToolStripSeparator(), fiveLine, fiveReset, weeklyLine, weeklyReset, new ToolStripSeparator(), statusLine]);
        menu.Items.Add("Actualizar ahora", null, async (_, _) => await RefreshUsage());
        menu.Items.Add("Iniciar sesión en Codex CLI…", null, (_, _) => {
            try {
                Process.Start(new ProcessStartInfo(CodexClient.FindExecutable(), "login") { UseShellExecute = true });
            } catch (Exception ex) {
                MessageBox.Show(ex.Message, "Configurar Codex", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        });
        menu.Items.Add("Ayuda de configuración", null, (_, _) => {
            try { Process.Start(new ProcessStartInfo("https://github.com/yelsoft-media/codex-barra#instalación") { UseShellExecute = true }); }
            catch { MessageBox.Show("Consulta README.md en github.com/yelsoft-media/codex-barra", "Codex Barra"); }
        });
        var position = new ToolStripMenuItem("Posición en la barra");
        position.DropDownItems.Add("Mover 20 px a la izquierda", null, (_, _) => MoveBy(-20));
        position.DropDownItems.Add("Mover 20 px a la derecha", null, (_, _) => MoveBy(20));
        position.DropDownItems.Add("Restablecer posición", null, (_, _) => { shift = 0; SavePreferences(); PositionMeter(); });
        menu.Items.Add(position);
        startup.Checked = IsStartupEnabled();
        startup.Click += (_, _) => ToggleStartup();
        menu.Items.Add(startup);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Salir", null, (_, _) => Close());
        menu.Opening += (_, _) => { UpdateDetails(); startup.Checked = IsStartupEnabled(); };
        ContextMenuStrip = menu;
        tray = new NotifyIcon {
            Icon = SystemIcons.Information, Text = "Codex: consultando límites…", Visible = true, ContextMenuStrip = menu
        };
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowDetails(); };
        MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) ShowDetails(); };
        MouseEnter += (_, _) => { mouseOver = true; Invalidate(); };
        MouseLeave += (_, _) => { mouseOver = false; Invalidate(); };
        positionTimer.Tick += (_, _) => { PositionMeter(); Invalidate(); };
        refreshTimer.Tick += async (_, _) => await RefreshUsage();
        Shown += async (_, _) => { PositionMeter(); positionTimer.Start(); refreshTimer.Start(); await RefreshUsage(); };
        UpdateDetails();
    }

    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams {
        get { var cp = base.CreateParams; cp.ExStyle |= 0x08000000 | 0x00000080; return cp; }
    }

    private bool IsOld => failed || lastRead is null || DateTimeOffset.Now - lastRead.Value > TimeSpan.FromMinutes(3);
    private string Percent(UsageWindow? window) => window is null ? "--" : $"{window.Remaining}%";
    private Color ValueColor(UsageWindow? window) => IsOld ? Color.FromArgb(255, 208, 116) : window?.Remaining switch {
        <= 10 => Color.FromArgb(255, 151, 151), <= 25 => Color.FromArgb(255, 208, 116), _ => Color.FromArgb(120, 239, 203)
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var scale = DeviceDpi / 96f;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var area = new RectangleF(.5f, .5f, Width - 1, Height - 1);
        using var path = Rounded(area, 7 * scale);
        using var fill = new SolidBrush(mouseOver ? Color.FromArgb(33, 49, 71) : surface);
        using var border = new Pen(Color.FromArgb(68, 91, 118));
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);
        using var labelFont = new Font("Segoe UI", 9, FontStyle.Regular);
        using var valueFont = new Font("Segoe UI", 10, FontStyle.Bold);
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        int x = (int)(10 * scale), middle = Width / 2;
        TextRenderer.DrawText(e.Graphics, "5 h", labelFont, new Rectangle(x, 0, (int)(29 * scale), Height), Color.FromArgb(217, 227, 240), flags);
        TextRenderer.DrawText(e.Graphics, Percent(snapshot?.FiveHours), valueFont, new Rectangle(x + (int)(30 * scale), 0, (int)(50 * scale), Height), ValueColor(snapshot?.FiveHours), flags);
        using var divider = new Pen(Color.FromArgb(72, 91, 115));
        e.Graphics.DrawLine(divider, middle - 7 * scale, 9 * scale, middle - 7 * scale, Height - 9 * scale);
        x = middle + (int)(3 * scale);
        TextRenderer.DrawText(e.Graphics, "Sem.", labelFont, new Rectangle(x, 0, (int)(35 * scale), Height), Color.FromArgb(217, 227, 240), flags);
        TextRenderer.DrawText(e.Graphics, Percent(snapshot?.Weekly), valueFont, new Rectangle(x + (int)(36 * scale), 0, (int)(50 * scale), Height), ValueColor(snapshot?.Weekly), flags);
        if (IsOld && snapshot is not null) {
            using var dot = new SolidBrush(Color.FromArgb(255, 208, 116));
            e.Graphics.FillEllipse(dot, Width - 8 * scale, 4 * scale, 4 * scale, 4 * scale);
        }
    }

    private static GraphicsPath Rounded(RectangleF rect, float radius)
    {
        var path = new GraphicsPath(); var d = radius * 2;
        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure(); return path;
    }

    private async Task RefreshUsage()
    {
        if (busy || closing.IsCancellationRequested) return;
        busy = true; UpdateDetails();
        try {
            var result = await CodexClient.ReadAsync(closing.Token);
            if (closing.IsCancellationRequested) return;
            snapshot = result; lastRead = DateTimeOffset.Now; failed = false; error = null;
        } catch (OperationCanceledException) when (closing.IsCancellationRequested) { }
        catch (Exception ex) { failed = true; error = ex.Message; }
        finally {
            busy = false;
            if (!IsDisposed && !closing.IsCancellationRequested) { UpdateDetails(); Invalidate(); }
        }
    }

    private string ResetText(UsageWindow? window)
    {
        if (window is null) return "No disponible en esta cuenta";
        if (window.ResetsAt is null) return "Reinicio no informado por Codex";
        var local = window.ResetsAt.Value.ToLocalTime();
        if (local <= DateTimeOffset.Now) return "Ventana cumplida; pendiente de confirmar con Codex";
        return "Se renueva: " + local.ToString("ddd d MMM, HH:mm", CultureInfo.GetCultureInfo("es-MX"));
    }

    private void UpdateDetails()
    {
        fiveLine.Text = "5 horas · " + Percent(snapshot?.FiveHours) + " restante";
        fiveReset.Text = ResetText(snapshot?.FiveHours);
        weeklyLine.Text = "Semanal · " + Percent(snapshot?.Weekly) + " restante";
        weeklyReset.Text = ResetText(snapshot?.Weekly);
        statusLine.Text = busy ? "Consultando Codex…" : failed ? "Sin actualizar · reintento cada minuto" : lastRead is null ? "Esperando primera lectura" : "Actualizado: " + lastRead.Value.ToLocalTime().ToString("HH:mm:ss");
        var detail = $"Codex · porcentajes restantes\n5 horas: {Percent(snapshot?.FiveHours)}\n{ResetText(snapshot?.FiveHours)}\nSemanal: {Percent(snapshot?.Weekly)}\n{ResetText(snapshot?.Weekly)}\n{statusLine.Text}";
        if (failed) detail += "\n" + error + "\nLos valores mostrados son de la última lectura.";
        tip.SetToolTip(this, detail);
        AccessibleDescription = detail;
        var trayText = $"Codex: 5 h {Percent(snapshot?.FiveHours)} · Sem. {Percent(snapshot?.Weekly)}" + (IsOld ? " · Sin actualizar" : "");
        tray.Text = trayText.Length > 63 ? trayText[..63] : trayText;
    }

    private void ShowDetails()
    {
        UpdateDetails();
        var preferred = menu.GetPreferredSize(Size.Empty);
        var monitor = Screen.FromHandle(Handle).Bounds;
        var point = new Point(Math.Clamp(Left, monitor.Left, Math.Max(monitor.Left, monitor.Right - preferred.Width)), Math.Max(monitor.Top, Top - preferred.Height - 4));
        menu.Show(point);
    }

    private void PositionMeter()
    {
        var taskbar = Native.FindWindow("Shell_TrayWnd", null);
        if (taskbar == IntPtr.Zero || !Native.IsWindowVisible(taskbar) || !Native.GetWindowRect(taskbar, out var bar)) { Hide(); return; }
        var monitor = Screen.FromHandle(taskbar).Bounds;
        var visibleBar = Rectangle.Intersect(new Rectangle(bar.Left, bar.Top, bar.Width, bar.Height), monitor);
        if (visibleBar.Height < 12 || bar.Height > bar.Width) { Hide(); return; }
        var foreground = Native.GetForegroundWindow();
        if (foreground != Handle && foreground != taskbar && Native.GetWindowRect(foreground, out var front)) {
            if (front.Left <= monitor.Left && front.Top <= monitor.Top && front.Right >= monitor.Right && front.Bottom >= monitor.Bottom) {
                // Explorer's desktop is also monitor-sized; it is not a full-screen application.
                var desktop = Native.FindWindow("Progman", null);
                var worker = Native.FindWindow("WorkerW", null);
                if (foreground != desktop && foreground != worker) { Hide(); return; }
            }
        }
        var dpi = Native.GetDpiForWindow(taskbar); var scale = (dpi == 0 ? 96 : dpi) / 96f;
        var width = (int)Math.Round(224 * scale);
        var height = Math.Min(visibleBar.Height - 4, (int)Math.Round(32 * scale));
        var notify = Native.FindWindowEx(taskbar, IntPtr.Zero, "TrayNotifyWnd", null);
        int right = bar.Right - (int)(230 * scale);
        if (notify != IntPtr.Zero && Native.GetWindowRect(notify, out var trayRect) && trayRect.Width > 0) right = trayRect.Left;
        int x = Math.Clamp(right - width - (int)(6 * scale) + (int)(shift * scale), monitor.Left + 4, Math.Max(monitor.Left + 4, right - width - 2));
        int y = visibleBar.Top + (visibleBar.Height - height) / 2;
        if (!Visible) Show();
        Native.SetWindowPos(Handle, new IntPtr(-1), x, y, width, height, 0x0010 | 0x0040);
    }

    private void MoveBy(int delta) { shift = Math.Clamp(shift + delta, -2000, 0); SavePreferences(); PositionMeter(); }
    private void LoadPreferences() {
        try { using var doc = JsonDocument.Parse(File.ReadAllText(PreferencesFile)); shift = Math.Clamp(doc.RootElement.GetProperty("shift").GetInt32(), -2000, 0); } catch { shift = 0; }
    }
    private void SavePreferences() {
        try { Directory.CreateDirectory(DataDirectory); File.WriteAllText(PreferencesFile, JsonSerializer.Serialize(new { shift })); }
        catch { MessageBox.Show("No se pudo guardar la posición.", "Codex Barra", MessageBoxButtons.OK, MessageBoxIcon.Information); }
    }
    private bool IsStartupEnabled() {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        return key?.GetValue("CodexBarra") as string == "\"" + Application.ExecutablePath + "\"";
    }
    private void ToggleStartup() {
        try {
            using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            if (IsStartupEnabled()) key.DeleteValue("CodexBarra", false);
            else key.SetValue("CodexBarra", "\"" + Application.ExecutablePath + "\"");
            startup.Checked = IsStartupEnabled();
        } catch { MessageBox.Show("No se pudo cambiar el inicio con Windows.", "Codex Barra", MessageBoxButtons.OK, MessageBoxIcon.Information); }
    }
    protected override void OnFormClosed(FormClosedEventArgs e) {
        closing.Cancel(); positionTimer.Stop(); refreshTimer.Stop();
        tray.Visible = false; tray.Dispose(); tip.Dispose(); menu.Dispose();
        positionTimer.Dispose(); refreshTimer.Dispose(); base.OnFormClosed(e);
    }
}
