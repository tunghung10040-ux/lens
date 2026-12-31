// Lens - khoi dong cung Windows, cap nhat, gop y, phim tat (C# 5)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

static class App
{
    public const string Version = "1.0.0";

    // links.txt canh Lens.exe: version_url=... va feedback_url=...
    public static string Link(string name)
    {
        try
        {
            foreach (var line in File.ReadAllLines(Path.Combine(Application.StartupPath, "links.txt")))
                if (line.StartsWith(name + "="))
                {
                    string url = line.Substring(name.Length + 1).Trim();
                    return url.StartsWith("https://") ? url : "";
                }
        }
        catch (IOException) { }
        return "";
    }

    public static void UseTls12() { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; }

    public static void SetAutoStart(bool on)
    {
        using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
        {
            if (on) key.SetValue("BokkieLens", "\"" + Application.ExecutablePath + "\"");
            else key.DeleteValue("BokkieLens", false);
        }
    }
}

class UpdateInfo
{
    public string version = "", url = "", sha256 = "";
    public bool is_critical = false;

    // Tra ve null neu dang la ban moi nhat
    public static UpdateInfo Fetch(string source)
    {
        App.UseTls12();
        using (var web = new WebClient())
        {
            web.Encoding = Encoding.UTF8;
            var info = new JavaScriptSerializer().Deserialize<UpdateInfo>(web.DownloadString(source));
            return new Version(info.version) > new Version(App.Version) ? info : null;
        }
    }

    // Tai ban moi, kiem tra SHA-256 roi thay file exe dang chay
    public void Install()
    {
        if (!url.StartsWith("https://")) throw new Exception("URL must be https");
        string exe = Application.ExecutablePath, fresh = exe + ".new", old = exe + ".old";
        using (var web = new WebClient()) web.DownloadFile(url, fresh);
        string hash;
        using (var sha = SHA256.Create())
        using (var file = File.OpenRead(fresh))
            hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
        if (!hash.Equals(sha256, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(fresh);
            throw new Exception("SHA-256 mismatch");
        }
        File.Delete(old);
        File.Move(exe, old);
        try { File.Move(fresh, exe); }
        catch { File.Move(old, exe); throw; }
    }
}

partial class Lens
{
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);

    UpdateInfo update;
    bool updating, installed;
    Icon plainIcon, dotIcon;
    readonly System.Windows.Forms.Timer updateTimer = new System.Windows.Forms.Timer();

    void StartUpdates()
    {
        try { File.Delete(Application.ExecutablePath + ".old"); } catch (Exception) { }
        updateTimer.Interval = 3600 * 1000;
        updateTimer.Tick += delegate { AutoCheck(); };
        updateTimer.Start();
        AutoCheck();
    }

    void AutoCheck()
    {
        // moi 72 gio
        if ((DateTime.UtcNow - new DateTime(Ui.LastCheck, DateTimeKind.Utc)).TotalHours >= 72) CheckUpdate(false);
    }

    void CheckUpdate(bool manual)
    {
        string source = App.Link("version_url");
        if (source.Length == 0)
        {
            if (manual) Notify(Ui.T("Chưa cấu hình version_url trong links.txt.", "version_url is not set in links.txt."));
            return;
        }
        if (updating || installed) return;
        updating = true;
        ThreadPool.QueueUserWorkItem(delegate
        {
            UpdateInfo found = null;
            Exception error = null;
            try { found = UpdateInfo.Fetch(source); }
            catch (Exception ex) { error = ex; }
            BeginInvoke((MethodInvoker)delegate
            {
                updating = false;
                if (error != null)
                {
                    if (manual) Notify(Ui.T("Không kiểm tra được cập nhật.", "Could not check for updates."));
                    return;
                }
                Ui.LastCheck = DateTime.UtcNow.Ticks;
                Ui.Save();
                update = found;
                if (found == null)
                {
                    if (manual) Notify(Ui.T("Bạn đang dùng bản mới nhất.", "You have the latest version."));
                    return;
                }
                ShowDot();
                BuildMenu();
                if (found.is_critical) InstallUpdate(false);   // ban quan trong: tu tai ngam
                else if (manual) Notify(Ui.T("Có bản mới: ", "New version: ") + found.version);
            });
        });
    }

    void InstallUpdate(bool restartNow)
    {
        if (updating) return;
        if (installed) { Restart(); return; }
        updating = true;
        var target = update;
        ThreadPool.QueueUserWorkItem(delegate
        {
            Exception error = null;
            try { target.Install(); }
            catch (Exception ex) { error = ex; }
            BeginInvoke((MethodInvoker)delegate
            {
                updating = false;
                if (error != null) { Notify(Ui.T("Cập nhật lỗi: ", "Update failed: ") + error.Message); return; }
                installed = true;
                BuildMenu();
                if (restartNow) Restart();
                else Notify(Ui.T("Đã tải bản mới. Mở menu để khởi động lại.", "Update ready. Restart from the menu."));
            });
        });
    }

    void Restart()
    {
        Process.Start(Application.ExecutablePath, "--restart");
        Quit();
    }

    // Cham xanh tren icon khay khi co ban moi
    void ShowDot()
    {
        if (dotIcon != null) return;
        using (var bmp = plainIcon.ToBitmap())
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float d = bmp.Width * .45f;
                g.FillEllipse(Brushes.LimeGreen, bmp.Width - d - 1, bmp.Height - d - 1, d, d);
            }
            IntPtr handle = bmp.GetHicon();
            using (var temp = System.Drawing.Icon.FromHandle(handle)) dotIcon = (Icon)temp.Clone();
            DestroyIcon(handle);
        }
        tray.Icon = dotIcon;
    }
}

// Nut bo tron, tu ve de mau sac ro va mem
class RoundButton : Button
{
    public Color Fill = Ui.Hover, HoverFill = ColorTranslator.FromHtml("#475569"), Outline = Color.Empty;
    bool over;

    public static GraphicsPath Path(RectangleF r, float radius)
    {
        float d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.Left, r.Top, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public RoundButton() { Cursor = Cursors.Hand; }

    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var area = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (var path = Path(area, Math.Min(Height / 3.2f, 14f * g.DpiX / 96f)))
        {
            Color fill = !Enabled ? Ui.Hover : over ? HoverFill : Fill;
            using (var brush = new SolidBrush(fill)) g.FillPath(brush, path);
            // vien sang khi dieu khien bang ban phim
            Color line = Focused && ShowFocusCues ? Ui.Fore : Outline;
            if (line != Color.Empty) using (var pen = new Pen(line)) g.DrawPath(pen, path);
        }
        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
        var text = ClientRectangle;
        if (Image != null)
        {
            int gap = Image.Width / 3;
            int total = Image.Width + gap + TextRenderer.MeasureText(Text, Font).Width;
            int left = (Width - total) / 2;
            g.DrawImage(Image, left, (Height - Image.Height) / 2, Image.Width, Image.Height);
            text = new Rectangle(left + Image.Width + gap, 0, total - Image.Width - gap, Height);
        }
        TextRenderer.DrawText(g, Text, Font, text, Enabled ? ForeColor : Color.Silver, flags);
    }
}

// Khung bo tron quanh o nhap
class RoundPanel : Panel
{
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent.BackColor);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = RoundButton.Path(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10f * e.Graphics.DpiX / 96f))
        using (var brush = new SolidBrush(Ui.Hover))
        using (var pen = new Pen(Ui.Line))
        {
            e.Graphics.FillPath(brush, path);
            e.Graphics.DrawPath(pen, path);
        }
    }
}

// Nen toi chung cho cac hop thoai
class DarkDialog : Form
{
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attribute, ref int value, int size);
    protected static readonly Color Accent = ColorTranslator.FromHtml("#0369A1");
    protected static readonly Color AccentHover = ColorTranslator.FromHtml("#075985");

    protected DarkDialog(string title)
    {
        Text = title;
        Font = new Font("Segoe UI", 10f);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = MinimizeBox = false;
        TopMost = true;
        BackColor = Ui.Deep;
        ForeColor = Ui.Fore;
    }

    // Thanh tieu de toi (Windows 10 ban moi va Windows 11)
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try { int on = 1; DwmSetWindowAttribute(Handle, 20, ref on, 4); }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }

    // Phong hop thoai theo do scale man hinh
    protected override void OnLoad(EventArgs e)
    {
        float k;
        using (var g = CreateGraphics()) k = g.DpiX / 96f;
        if (k != 1f) Scale(new SizeF(k, k));
        base.OnLoad(e);
        CenterToScreen();
    }

    protected T Put<T>(T control, int x, int y, int w, int h) where T : Control
    {
        control.SetBounds(x, y, w, h);
        Controls.Add(control);
        return control;
    }

    protected RoundButton Primary(string text)
    {
        return new RoundButton { Text = text, Fill = Accent, HoverFill = AccentHover, ForeColor = Color.White };
    }
}

class HotkeyForm : DarkDialog
{
    public uint Mods;
    public Keys Key;
    readonly Label shown = new Label();
    readonly RoundButton ok;

    public HotkeyForm(uint mods, Keys key) : base(Ui.T("Cài đặt phím tắt", "Shortcut settings"))
    {
        Mods = mods;
        Key = key;
        ClientSize = new Size(320, 140);
        KeyPreview = true;
        Put(new Label { Text = Ui.T("Nhấn tổ hợp mới (có Ctrl hoặc Alt):", "Press a new combination (with Ctrl or Alt):") }, 16, 14, 296, 22);
        shown.Text = Name(mods, key);
        shown.Font = new Font("Segoe UI", 14f);
        shown.TextAlign = ContentAlignment.MiddleCenter;
        Put(shown, 16, 42, 288, 36);
        ok = Primary(Ui.T("Lưu", "Save"));
        ok.Click += delegate { DialogResult = DialogResult.OK; };
        Put(ok, 200, 90, 104, 36);
    }

    public static new string Name(uint mods, Keys key)
    {
        string k = key >= Keys.D0 && key <= Keys.D9 ? ((char)key).ToString() : key.ToString();
        return ((mods & 2) != 0 ? "Ctrl+" : "") + ((mods & 1) != 0 ? "Alt+" : "") + ((mods & 4) != 0 ? "Shift+" : "") + k;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys data)
    {
        Keys key = data & Keys.KeyCode;
        if (key == Keys.Escape) { DialogResult = DialogResult.Cancel; return true; }
        uint mods = ((data & Keys.Control) != 0 ? 2u : 0) | ((data & Keys.Alt) != 0 ? 1u : 0) | ((data & Keys.Shift) != 0 ? 4u : 0);
        if ((mods & 3) == 0 || key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu)
            return base.ProcessCmdKey(ref msg, data);
        Mods = mods;
        Key = key;
        shown.Text = Name(mods, key);
        return true;
    }
}

class FeedbackForm : DarkDialog
{
    int rating;
    readonly Label[] stars = new Label[5];
    readonly RoundButton bug = new RoundButton(), idea = new RoundButton();
    bool isBug = true;
    readonly TextBox message = new TextBox();
    readonly Label files = new Label();
    readonly RoundButton send, attach = new RoundButton();
    readonly List<string> images = new List<string>();

    public FeedbackForm() : base(Ui.T("Góp ý cho Lens", "Lens feedback"))
    {
        ClientSize = new Size(420, 420);
        Put(new Label { Text = Ui.T("Bạn thấy Lens thế nào?", "How do you like Lens?"), Font = new Font("Segoe UI Semibold", 11f) }, 20, 16, 380, 24);
        var starFont = new Font("Segoe UI Symbol", 22f);
        for (int i = 0; i < 5; i++)
        {
            int value = i + 1;
            stars[i] = Put(new Label { Text = "\u2605", Font = starFont, Cursor = Cursors.Hand, ForeColor = Ui.Line }, 16 + i * 46, 44, 44, 46);
            stars[i].Click += delegate { Rate(value); };
        }
        bug.Text = Ui.T("Báo lỗi", "Bug report");
        idea.Text = Ui.T("Đề xuất tính năng/giao diện", "Feature / UI idea");
        bug.Click += delegate { Choose(true); };
        idea.Click += delegate { Choose(false); };
        Put(bug, 20, 100, 130, 36);
        Put(idea, 158, 100, 242, 36);
        Choose(true);

        var box = Put(new RoundPanel(), 20, 150, 380, 150);
        message.Multiline = true;
        message.BorderStyle = BorderStyle.None;
        message.MaxLength = 4000;
        message.BackColor = Ui.Hover;
        message.ForeColor = Ui.Fore;
        message.SetBounds(12, 10, 356, 130);
        box.Controls.Add(message);

        attach.Text = Ui.T("Đính kèm ảnh", "Attach images");
        attach.Outline = Ui.Line;
        attach.Click += delegate { Pick(); };
        Put(attach, 20, 312, 140, 36);
        files.Text = Ui.T("Tối đa 3 ảnh", "Up to 3 images");
        files.ForeColor = Ui.Muted;
        files.AutoEllipsis = true;
        Put(files, 170, 320, 230, 22);
        send = Primary(Ui.T("Gửi góp ý", "Send feedback"));
        send.Click += delegate { Send(); };
        Put(send, 20, 362, 380, 40);
    }

    void Choose(bool value)
    {
        isBug = value;
        foreach (var b in new[] { bug, idea })
        {
            bool on = (b == bug) == isBug;
            b.Fill = on ? Accent : Ui.Deep;
            b.HoverFill = on ? AccentHover : Ui.Hover;
            b.Outline = on ? Color.Empty : Ui.Line;
            b.Invalidate();
        }
    }

    void Rate(int value)
    {
        rating = value;
        for (int i = 0; i < 5; i++)
        {
            stars[i].ForeColor = i < value ? Color.Gold : Ui.Line;
        }
    }

    void Pick()
    {
        using (var open = new OpenFileDialog { Multiselect = true, Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp" })
        {
            if (open.ShowDialog(this) != DialogResult.OK) return;
            images.Clear();
            var names = new List<string>();
            foreach (var f in open.FileNames)
            {
                if (images.Count == 3) break;
                images.Add(f);
                names.Add(Path.GetFileName(f));
            }
            files.Text = string.Join(", ", names.ToArray());
        }
    }

    // Thu nho anh toi da 1600px, nen JPEG de gui nhe
    static string Encode(string path)
    {
        using (var source = Image.FromFile(path))
        {
            float k = Math.Min(1f, 1600f / Math.Max(source.Width, source.Height));
            using (var small = new Bitmap(Math.Max(1, (int)(source.Width * k)), Math.Max(1, (int)(source.Height * k))))
            using (var stream = new MemoryStream())
            {
                using (var g = Graphics.FromImage(small))
                {
                    g.Clear(Color.White);
                    g.DrawImage(source, 0, 0, small.Width, small.Height);
                }
                small.Save(stream, ImageFormat.Jpeg);
                return Convert.ToBase64String(stream.ToArray());
            }
        }
    }

    void Send()
    {
        string url = App.Link("feedback_url");
        string problem = url.Length == 0 ? Ui.T("Chưa cấu hình feedback_url trong links.txt.", "feedback_url is not set in links.txt.")
            : rating == 0 ? Ui.T("Hãy chọn số sao.", "Please pick a star rating.") : null;
        if (problem != null) { MessageBox.Show(this, problem, "Lens"); return; }

        string body;
        try
        {
            var pictures = new List<object>();
            foreach (var f in images) pictures.Add(new { name = Path.GetFileName(f), mime = "image/jpeg", data = Encode(f) });
            var json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            body = json.Serialize(new { app = "Lens", version = App.Version, rating = rating,
                type = isBug ? "bug" : "feature", message = message.Text.Trim(), images = pictures });
        }
        catch (Exception) { MessageBox.Show(this, Ui.T("Không đọc được ảnh đính kèm.", "Could not read an image."), "Lens"); return; }

        send.Enabled = false;
        App.UseTls12();
        var web = new WebClient { Encoding = Encoding.UTF8 };
        web.Headers[HttpRequestHeader.ContentType] = "text/plain;charset=utf-8";
        web.UploadStringCompleted += delegate(object s, UploadStringCompletedEventArgs e)
        {
            // trang HTML tra ve thuong la trang bao loi cua Apps Script
            bool ok = e.Error == null && !e.Result.TrimStart().StartsWith("<");
            web.Dispose();
            if (IsDisposed) return;
            send.Enabled = true;
            MessageBox.Show(this, ok ? Ui.T("Đã gửi. Cảm ơn bạn!", "Sent. Thank you!")
                : Ui.T("Gửi không thành công, hãy thử lại.", "Sending failed, please try again."), "Lens");
            if (ok) Close();
        };
        web.UploadStringAsync(new Uri(url), "POST", body);
    }
}

// Cong tac VI | EN
class LangSwitch : Control
{
    public LangSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Cursor = Cursors.Hand;
    }

    static GraphicsPath Pill(RectangleF r)
    {
        var p = new GraphicsPath();
        p.AddArc(r.Left, r.Top, r.Height, r.Height, 90, 180);
        p.AddArc(r.Right - r.Height, r.Top, r.Height, r.Height, 270, 180);
        p.CloseFigure();
        return p;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Ui.Back);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float half = (Width - 1) / 2f;
        using (var track = Pill(new RectangleF(0, 0, Width - 1, Height - 1)))
        using (var fill = new SolidBrush(Ui.Hover)) g.FillPath(fill, track);
        using (var knob = Pill(new RectangleF(Ui.English ? half + 1 : 2, 2, half - 3, Height - 5)))
        using (var fill = new SolidBrush(ColorTranslator.FromHtml("#0284C7"))) g.FillPath(fill, knob);
        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
        TextRenderer.DrawText(g, "VI", Font, new Rectangle(0, 0, Width / 2, Height), Ui.Fore, flags);
        TextRenderer.DrawText(g, "EN", Font, new Rectangle(Width / 2, 0, Width / 2, Height), Ui.Fore, flags);
    }
}
