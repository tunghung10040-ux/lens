// Lens - quet chu, hut mau, thuoc do (C# 5, .NET Framework 4.x)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

partial class Lens : Form
{
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    readonly NotifyIcon tray = new NotifyIcon();
    readonly ToolStripMenuItem stampItem = new ToolStripMenuItem("Bỏ mộc đỏ (chữ đen bị đóng dấu)");
    readonly ToolStripMenuItem markItem = new ToolStripMenuItem("Lọc watermark (nền chữ mờ)");
    readonly ToolStripMenuItem textMenu = new ToolStripMenuItem("Lịch sử chữ");
    readonly ToolStripMenuItem colorMenu = new ToolStripMenuItem("Lịch sử màu");
    readonly List<string> texts = new List<string>();
    readonly List<string> colors = new List<string>();
    bool busy;

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--restart") Thread.Sleep(1500);   // cho ban cu thoat
        bool first;
        using (new Mutex(true, "BokkieLens", out first))
        {
            if (!first) return;
            try { SetProcessDpiAwarenessContext(new IntPtr(-4)); }   // Per-Monitor V2
            catch (EntryPointNotFoundException) { SetProcessDPIAware(); }
            Application.EnableVisualStyles();
            new Lens();
            Application.Run();
        }
    }

    Lens()
    {
        Ui.Load();
        using (var icon = typeof(Lens).Assembly.GetManifestResourceStream("lens.ico"))
            tray.Icon = plainIcon = icon == null ? SystemIcons.Application : new Icon(icon, SystemInformation.SmallIconSize);
        tray.Text = "Lens " + App.Version;
        markItem.Checked = true;
        BuildMenu();
        tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) OpenToolbar(); };
        LoadHistory();
        RefreshHistory();
        tray.Visible = true;
        if (!RegisterHotKey(Handle, 1, Ui.Mods | 0x4000, (uint)Ui.Key))
            Notify(Ui.T("Phím tắt đang bị ứng dụng khác dùng. Hãy đổi trong menu ở khay.", "The shortcut is taken. Change it from the tray menu."));
        try { App.SetAutoStart(Ui.AutoStart); } catch (Exception) { }
        StartUpdates();
    }

    void Quit()
    {
        UnregisterHotKey(Handle, 1);
        updateTimer.Stop();
        tray.Dispose();
        Application.Exit();
    }

    void OpenFeedback()
    {
        if (busy) return;
        busy = true;
        try { using (var form = new FeedbackForm()) form.ShowDialog(); }
        finally { busy = false; }
    }

    void ChangeHotkey()
    {
        if (busy) return;
        busy = true;
        UnregisterHotKey(Handle, 1);
        using (var form = new HotkeyForm(Ui.Mods, Ui.Key))
            if (form.ShowDialog() == DialogResult.OK)
            {
                if (RegisterHotKey(Handle, 1, form.Mods | 0x4000, (uint)form.Key))
                {
                    UnregisterHotKey(Handle, 1);
                    Ui.Mods = form.Mods;
                    Ui.Key = form.Key;
                    Ui.Save();
                }
                else Notify(Ui.T("Tổ hợp này đã bị dùng, giữ phím cũ.", "That shortcut is taken; keeping the old one."));
            }
        RegisterHotKey(Handle, 1, Ui.Mods | 0x4000, (uint)Ui.Key);
        busy = false;
        BeginInvoke((MethodInvoker)BuildMenu);
    }

    static string DataDir { get { return Path.Combine(Application.StartupPath, "tessdata"); } }

    // Tu dong dung moi ngon ngu co trong thu muc tessdata
    static string Languages()
    {
        var codes = new List<string>();
        if (Directory.Exists(DataDir))
            foreach (var f in Directory.GetFiles(DataDir, "*.traineddata"))
                codes.Add(Path.GetFileNameWithoutExtension(f));
        codes.Remove("osd");
        // chi_sim dung dau de Tesseract khong chen khoang trang giua chu Han
        string[] first = { "eng", "vie", "chi_sim" };
        foreach (var c in first) if (codes.Remove(c)) codes.Insert(0, c);
        return string.Join("+", codes.ToArray());
    }

    void BuildMenu()
    {
        var menu = new ContextMenuStrip();
        var previous = tray.ContextMenuStrip;
        menu.Items.Add("Lens " + App.Version).Enabled = false;
        menu.Items.Add(Ui.T("Mở thanh công cụ", "Open toolbar") + " (" + HotkeyForm.Name(Ui.Mods, Ui.Key) + ")", null, delegate { OpenToolbar(); });
        menu.Items.Add(Ui.T("Quét chữ", "Scan text"), null, delegate { Run(Mode.Ocr); });
        menu.Items.Add(Ui.T("Ống hút màu", "Color picker"), null, delegate { Run(Mode.Color); });
        menu.Items.Add(Ui.T("Thước đo", "Pixel ruler"), null, delegate { Run(Mode.Ruler); });
        textMenu.Text = Ui.T("Lịch sử chữ", "Text history");
        colorMenu.Text = Ui.T("Lịch sử màu", "Color history");
        menu.Items.Add(textMenu);
        menu.Items.Add(colorMenu);
        stampItem.CheckOnClick = true;
        stampItem.Text = Ui.T("Bỏ mộc đỏ (chữ đen bị đóng dấu)", "Remove red stamp");
        menu.Items.Add(stampItem);
        markItem.CheckOnClick = true;
        markItem.Text = Ui.T("Lọc watermark (nền chữ mờ)", "Remove faint watermark");
        menu.Items.Add(markItem);
        menu.Items.Add(Ui.T("Xóa lịch sử", "Clear history"), null, delegate { texts.Clear(); colors.Clear(); SaveHistory(); RefreshHistory(); });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Ui.T("Cài đặt phím tắt...", "Shortcut settings..."), null, delegate { ChangeHotkey(); });
        var auto = new ToolStripMenuItem(Ui.T("Khởi động cùng Windows", "Start with Windows"));
        auto.Checked = Ui.AutoStart;
        auto.Click += delegate
        {
            try
            {
                App.SetAutoStart(!Ui.AutoStart);
                Ui.AutoStart = auto.Checked = !Ui.AutoStart;
                Ui.Save();
            }
            catch (Exception ex) { Notify(ex.Message); }
        };
        menu.Items.Add(auto);
        if (installed)
            menu.Items.Add(Ui.T("Khởi động lại để cập nhật", "Restart to update"), null, delegate { Restart(); });
        else if (update != null)
            menu.Items.Add(Ui.T("Cập nhật lên bản ", "Update to ") + update.version, null, delegate { InstallUpdate(true); });
        else
            menu.Items.Add(Ui.T("Kiểm tra cập nhật", "Check for updates"), null, delegate { CheckUpdate(true); });
        menu.Items.Add(Ui.T("Góp ý...", "Send feedback..."), null, delegate { OpenFeedback(); });
        menu.Items.Add(Ui.T("Thoát", "Exit"), null, delegate { Quit(); });
        tray.ContextMenuStrip = menu;
        if (previous != null)
        {
            // giu lai cac muc dung chung truoc khi huy menu cu
            previous.Items.Clear();
            previous.Dispose();
        }
        RefreshHistory();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312) OpenToolbar();
        base.WndProc(ref m);
    }

    void Notify(string msg) { tray.ShowBalloonTip(3000, "Lens", msg, ToolTipIcon.Info); }

    static string FindTesseract()
    {
        string[] paths = {
            Path.Combine(Application.StartupPath, @"tesseract\tesseract.exe"),
            Path.Combine(Environment.GetEnvironmentVariable("ProgramW6432") ?? @"C:\Program Files", @"Tesseract-OCR\tesseract.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Tesseract-OCR\tesseract.exe")
        };
        foreach (var p in paths) if (File.Exists(p)) return p;
        return null;
    }

    void OpenToolbar()
    {
        if (busy) return;
        busy = true;
        Mode? mode = null;
        bool english = Ui.English, feedback = false;
        using (var bar = new Toolbar())
            if (bar.ShowDialog() == DialogResult.OK)
            {
                if (bar.Feedback) feedback = true;
                else mode = bar.Chosen;
            }
        if (english != Ui.English) BeginInvoke((MethodInvoker)BuildMenu);
        busy = false;
        if (feedback) OpenFeedback();
        if (mode == null) return;
        Application.DoEvents();
        Thread.Sleep(150);   // cho thanh cong cu bien mat truoc khi chup
        Run(mode.Value);
    }

    void Run(Mode mode)
    {
        if (busy) return;
        busy = true;
        try
        {
            string exe = mode == Mode.Ocr ? FindTesseract() : null;
            if (mode == Mode.Ocr && exe == null) { Notify(Ui.T("Không tìm thấy Tesseract. Xem file HUONG-DAN.txt.", "Tesseract not found. See HUONG-DAN.txt.")); return; }
            Rectangle area = SystemInformation.VirtualScreen;
            // Anh chup man hinh duoc giai phong ngay khi ra khoi khoi using
            using (var shot = new Bitmap(area.Width, area.Height))
            {
                using (var g = Graphics.FromImage(shot)) g.CopyFromScreen(area.Location, Point.Empty, area.Size);
                Rectangle sel;
                string picked;
                using (var overlay = new Overlay(shot, area, mode))
                {
                    if (overlay.ShowDialog() != DialogResult.OK) return;
                    sel = overlay.Selection;
                    picked = overlay.Picked;
                }
                if (mode == Mode.Color)
                {
                    Clipboard.SetText(picked);
                    Remember(colors, picked);
                    Notify(Ui.T("Đã copy màu ", "Color copied: ") + picked);
                }
                else if (mode == Mode.Ruler)
                {
                    string size = sel.Width + " x " + sel.Height;
                    Clipboard.SetText(size);
                    Notify(Ui.T("Đã copy kích thước ", "Size copied: ") + size + " px");
                }
                else
                {
                    string text = Recognize(exe, shot, sel, stampItem.Checked, markItem.Checked);
                    if (text.Length == 0) { Notify(Ui.T("Không nhận được chữ nào.", "No text found.")); return; }
                    Clipboard.SetText(text);
                    Remember(texts, text);
                    Notify(Ui.T("Đã copy: ", "Copied: ") + (text.Length > 100 ? text.Substring(0, 100) + "..." : text));
                }
            }
        }
        catch (Exception ex) { Notify(Ui.T("Lỗi: ", "Error: ") + ex.Message); }
        finally { busy = false; }
    }

    // ---- Lich su 10 lan gan nhat, chi luu tren may ----
    static string HistoryFile
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Lens\history.txt"); }
    }

    void Remember(List<string> list, string value)
    {
        list.Remove(value);
        list.Insert(0, value);
        if (list.Count > 10) list.RemoveAt(10);
        SaveHistory();
        RefreshHistory();
    }

    void SaveHistory()
    {
        try
        {
            var lines = new List<string>();
            foreach (var t in texts) lines.Add("T" + Convert.ToBase64String(Encoding.UTF8.GetBytes(t)));
            foreach (var c in colors) lines.Add("C" + c);
            Directory.CreateDirectory(Path.GetDirectoryName(HistoryFile));
            File.WriteAllLines(HistoryFile, lines.ToArray());
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    void LoadHistory()
    {
        try
        {
            if (!File.Exists(HistoryFile)) return;
            foreach (var line in File.ReadAllLines(HistoryFile))
            {
                if (line.StartsWith("T")) texts.Add(Encoding.UTF8.GetString(Convert.FromBase64String(line.Substring(1))));
                else if (line.StartsWith("C")) colors.Add(line.Substring(1));
            }
        }
        catch (Exception) { texts.Clear(); colors.Clear(); }
    }

    void RefreshHistory()
    {
        Fill(textMenu, texts, false);
        Fill(colorMenu, colors, true);
    }

    static void Fill(ToolStripMenuItem menu, List<string> values, bool isColor)
    {
        while (menu.DropDownItems.Count > 0)
        {
            var old = menu.DropDownItems[0];
            if (old.Image != null) old.Image.Dispose();
            old.Dispose();
        }
        foreach (var v in values)
        {
            string value = v;
            string label = value.Replace("\r", " ").Replace("\n", " ").Trim();
            if (label.Length > 50) label = label.Substring(0, 50) + "...";
            var item = new ToolStripMenuItem(label.Replace("&", "&&"));
            if (isColor)
            {
                var swatch = new Bitmap(16, 16);
                try { using (var g = Graphics.FromImage(swatch)) g.Clear(ColorTranslator.FromHtml(value)); }
                catch (Exception) { }
                item.Image = swatch;
            }
            item.Click += delegate { Clipboard.SetText(value); };
            menu.DropDownItems.Add(item);
        }
        menu.Enabled = values.Count > 0;
    }

    // Anh xam, dao mau neu nen toi, phong 2x, them le trang
    static Bitmap Prepare(Bitmap shot, Rectangle sel, bool noStamp, bool noMark)
    {
        int zoom = noMark ? 3 : 2;
        double sum = 0; int n = 0;
        for (int y = sel.Top; y < sel.Bottom; y += 4)
            for (int x = sel.Left; x < sel.Right; x += 4) { sum += shot.GetPixel(x, y).GetBrightness(); n++; }
        bool dark = sum / n < 0.5;

        float k = dark ? -1f : 1f, o = dark ? 1f : 0f;
        // Kenh do lam mo mo dau mau do, giu lai chu den
        float wr = noStamp ? 1f : .299f, wg = noStamp ? 0f : .587f, wb = noStamp ? 0f : .114f;
        var matrix = new ColorMatrix(new float[][] {
            new float[] { wr * k, wr * k, wr * k, 0, 0 },
            new float[] { wg * k, wg * k, wg * k, 0, 0 },
            new float[] { wb * k, wb * k, wb * k, 0, 0 },
            new float[] { 0, 0, 0, 1, 0 },
            new float[] { o, o, o, 0, 1 } });

        var img = new Bitmap(sel.Width * zoom + 40, sel.Height * zoom + 40);
        using (var flat = new Bitmap(sel.Width, sel.Height, PixelFormat.Format32bppArgb))
        {
            // Doi mau o kich thuoc goc, loc nen mo roi moi phong to
            using (var g = Graphics.FromImage(flat))
            using (var attr = new ImageAttributes())
            {
                attr.SetColorMatrix(matrix);
                g.DrawImage(shot, new Rectangle(0, 0, sel.Width, sel.Height),
                    sel.X, sel.Y, sel.Width, sel.Height, GraphicsUnit.Pixel, attr);
            }
            if (noMark) Whiten(flat, 170);
            using (var g = Graphics.FromImage(img))
            using (var attr = new ImageAttributes())
            {
                g.Clear(Color.White);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                attr.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(flat, new Rectangle(20, 20, sel.Width * zoom, sel.Height * zoom),
                    0, 0, sel.Width, sel.Height, GraphicsUnit.Pixel, attr);
            }
        }
        return img;
    }

    // Diem anh sang hon nguong (watermark, nen mo) thanh mau trang
    static void Whiten(Bitmap img, int limit)
    {
        var data = img.LockBits(new Rectangle(0, 0, img.Width, img.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        var px = new byte[data.Stride * data.Height];
        Marshal.Copy(data.Scan0, px, 0, px.Length);
        for (int i = 0; i < px.Length; i += 4)
            if (px[i] > limit) px[i] = px[i + 1] = px[i + 2] = 255;
        Marshal.Copy(px, 0, data.Scan0, px.Length);
        img.UnlockBits(data);
    }

    static string Recognize(string exe, Bitmap shot, Rectangle sel, bool noStamp, bool noMark)
    {
        string file = Path.Combine(Path.GetTempPath(), "lens-" + Guid.NewGuid().ToString("N") + ".png");
        try
        {
            string lang = Languages();
            if (lang.Length == 0) throw new Exception("Thiếu thư mục tessdata cạnh Lens.exe.");
            using (var img = Prepare(shot, sel, noStamp, noMark)) img.Save(file, ImageFormat.Png);
            var info = new ProcessStartInfo(exe, "\"" + file + "\" stdout --tessdata-dir \"" + DataDir + "\" -l " + lang + " --psm 3 -c tessedit_create_tsv=1");
            info.UseShellExecute = false;
            info.CreateNoWindow = true;
            info.RedirectStandardOutput = true;
            info.StandardOutputEncoding = Encoding.UTF8;
            using (var p = Process.Start(info))
            {
                var read = p.StandardOutput.ReadToEndAsync();
                if (!p.WaitForExit(20000)) { p.Kill(); throw new Exception("OCR quá lâu, hãy chọn vùng nhỏ hơn."); }
                if (p.ExitCode != 0) throw new Exception("Tesseract lỗi. Kiểm tra đã cài dữ liệu ngôn ngữ chưa.");
                return BuildText(read.Result);
            }
        }
        finally { File.Delete(file); }
    }

    class Word { public int X, Y, W, H, LineY, LineH; public string Text; }

    static bool IsCjk(char c) { return (c >= 0x3000 && c <= 0x9fff) || (c >= 0xff00 && c <= 0xffef); }

    // Dung lai bo cuc tu toa do tung chu: cung dong, thut le va khoang cach cot
    static string BuildText(string tsv)
    {
        var words = new List<Word>();
        var lineBoxes = new Dictionary<string, int[]>();
        foreach (var row in tsv.Replace("\r", "").Split('\n'))
        {
            var c = row.Split('\t');
            float conf;
            // Dong muc 4 cua Tesseract cho biet vi tri va chieu cao cua ca dong
            if (c.Length >= 11 && c[0] == "4")
                lineBoxes[c[2] + "." + c[3] + "." + c[4]] = new[] { int.Parse(c[7]), int.Parse(c[9]) };
            if (c.Length != 12 || !float.TryParse(c[10], NumberStyles.Float, CultureInfo.InvariantCulture, out conf)) continue;
            if (conf < 30 || c[11].Trim().Length == 0) continue;
            words.Add(new Word { X = int.Parse(c[6]), Y = int.Parse(c[7]), W = int.Parse(c[8]), H = int.Parse(c[9]), Text = c[11] });
            var word = words[words.Count - 1];
            int[] box;
            bool found = lineBoxes.TryGetValue(c[2] + "." + c[3] + "." + c[4], out box);
            word.LineY = found ? box[0] : word.Y;
            word.LineH = found ? box[1] : word.H;
        }
        if (words.Count == 0) return "";

        var widths = new List<float>();
        int left = int.MaxValue;
        foreach (var w in words) { widths.Add((float)w.W / w.Text.Length); left = Math.Min(left, w.X); }
        widths.Sort();
        float charWidth = Math.Max(1f, widths[widths.Count / 2]);

        words.Sort((a, b) => (a.LineY * 2 + a.LineH).CompareTo(b.LineY * 2 + b.LineH));
        var lines = new List<List<Word>>();
        float middle = 0;
        foreach (var w in words)
        {
            float cy = w.LineY + w.LineH / 2f;
            if (lines.Count == 0 || Math.Abs(cy - middle) >= w.LineH * .6f) { lines.Add(new List<Word>()); middle = cy; }
            lines[lines.Count - 1].Add(w);
        }

        var text = new StringBuilder();
        foreach (var line in lines)
        {
            line.Sort((a, b) => a.X.CompareTo(b.X));
            var s = new StringBuilder();
            Word prev = null;
            foreach (var w in line)
            {
                int column = (int)((w.X - left) / charWidth);
                int gap = prev == null ? 0 : w.X - prev.X - prev.W;
                if (prev == null || gap > w.H * 1.2f)
                    s.Append(' ', Math.Max(prev == null ? 0 : 1, column - s.Length));
                else if (gap >= w.H * .25f && !(IsCjk(prev.Text[prev.Text.Length - 1]) && IsCjk(w.Text[0])))
                    s.Append(' ');
                s.Append(w.Text);
                prev = w;
            }
            text.AppendLine(s.ToString());
        }
        return text.ToString().TrimEnd();
    }
}

enum Mode { Ocr, Color, Ruler }

// Giao dien va ngon ngu chung cua app, luu tren may
static class Ui
{
    public static bool English;
    public static bool AutoStart = true;
    public static uint Mods = 6;          // Ctrl + Shift
    public static Keys Key = Keys.L;
    public static long LastCheck;

    public static string T(string vi, string en) { return English ? en : vi; }
    public static readonly Color Back = ColorTranslator.FromHtml("#1E293B");
    public static readonly Color Fore = ColorTranslator.FromHtml("#F8FAFC");
    public static readonly Color Hover = ColorTranslator.FromHtml("#334155");
    public static readonly Color Deep = ColorTranslator.FromHtml("#0F172A");
    public static readonly Color Line = ColorTranslator.FromHtml("#64748B");
    public static readonly Color Muted = ColorTranslator.FromHtml("#CBD5E1");
    public static readonly Color Border = ColorTranslator.FromHtml("#334155");

    static string FilePath
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Lens\settings.ini"); }
    }

    public static void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            foreach (var line in File.ReadAllLines(FilePath))
            {
                var p = line.Split('=');
                if (p.Length != 2) continue;
                if (p[0] == "lang") English = p[1] == "en";
                else if (p[0] == "autostart") AutoStart = p[1] == "1";
                else if (p[0] == "mods") uint.TryParse(p[1], out Mods);
                else if (p[0] == "key") { int k; if (int.TryParse(p[1], out k)) Key = (Keys)k; }
                else if (p[0] == "checked") long.TryParse(p[1], out LastCheck);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            File.WriteAllLines(FilePath, new[] { "lang=" + (English ? "en" : "vi"), "autostart=" + (AutoStart ? "1" : "0"),
                "mods=" + Mods, "key=" + (int)Key, "checked=" + LastCheck });
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

class Toolbar : Form
{
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attribute, ref int value, int size);

    public Mode Chosen;
    public bool Feedback;
    readonly float scale;
    readonly ToolTip tips = new ToolTip();
    bool nativeCorners;

    public Toolbar()
    {
        using (var g = CreateGraphics()) scale = g.DpiX / 96f;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        TopMost = true;
        ShowInTaskbar = false;
        KeyPreview = true;
        DoubleBuffered = true;
        Font = new Font("Segoe UI", 9.5f);
        StartPosition = FormStartPosition.Manual;
        Build();
        Load += delegate { Center(); Decorate(); };
        Shown += delegate { Activate(); };
        Deactivate += delegate { if (DialogResult == DialogResult.None) DialogResult = DialogResult.Cancel; };
    }

    int Px(int value) { return (int)Math.Round(value * scale); }

    // Mot hang ngang: 3 nut chuc nang, nut gop y, cong tac ngon ngu
    void Build()
    {
        while (Controls.Count > 0) Controls[0].Dispose();
        BackColor = Ui.Back;
        int x = Px(8);
        int height = Px(48);
        x = Add(x, height, "1 " + Ui.T("Quét chữ", "OCR"), DrawIcon(Mode.Ocr), null, delegate { Choose(Mode.Ocr); });
        x = Add(x, height, "2 " + Ui.T("Màu", "Color"), DrawIcon(Mode.Color), null, delegate { Choose(Mode.Color); });
        x = Add(x, height, "3 " + Ui.T("Thước", "Ruler"), DrawIcon(Mode.Ruler), null, delegate { Choose(Mode.Ruler); });
        x += Px(8);
        x = Add(x, height, Ui.T("Góp ý", "Feedback"), DrawBubble(), null, delegate { Feedback = true; DialogResult = DialogResult.OK; });
        var lang = new LangSwitch();
        lang.SetBounds(x + Px(6), (height - Px(28)) / 2, Px(72), Px(28));
        lang.Click += delegate { Ui.English = !Ui.English; Apply(); };
        tips.SetToolTip(lang, Ui.T("Đổi ngôn ngữ", "Change language"));
        Controls.Add(lang);
        x = lang.Right + Px(4);
        ClientSize = new Size(x + Px(4), height);
    }

    void Apply()
    {
        Ui.Save();
        // dung lai sau khi su kien click ket thuc
        BeginInvoke((MethodInvoker)delegate { Build(); Center(); Decorate(); Invalidate(); });
    }

    int Add(int x, int height, string text, Image image, string tip, EventHandler click)
    {
        var b = new RoundButton();
        b.Text = text;
        b.Fill = Ui.Back;
        b.HoverFill = Ui.Hover;
        b.ForeColor = Ui.Fore;
        b.TabStop = false;
        int width = TextRenderer.MeasureText(text, Font).Width + Px(20);
        if (image != null)
        {
            b.Image = image;
            b.TextImageRelation = TextImageRelation.ImageBeforeText;
            width += image.Width + Px(6);
            b.Disposed += delegate { image.Dispose(); };
        }
        b.SetBounds(x, (height - Px(36)) / 2, Math.Max(width, Px(36)), Px(36));
        b.Click += click;
        if (tip != null) tips.SetToolTip(b, tip);
        Controls.Add(b);
        return b.Right + Px(2);
    }

    // Icon tu ve: net tren moi ban Windows, doi mau theo giao dien
    Image DrawIcon(Mode mode)
    {
        var bmp = new Bitmap(Px(18), Px(18));
        using (var g = Graphics.FromImage(bmp))
        using (var pen = new Pen(Ui.Fore, 1.6f))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(bmp.Width / 18f, bmp.Height / 18f);
            pen.StartCap = pen.EndCap = LineCap.Round;
            if (mode == Mode.Ocr)
            {
                g.DrawEllipse(pen, 2, 2, 10, 10);
                g.DrawLine(pen, 11, 11, 16, 16);
            }
            else if (mode == Mode.Color)
            {
                using (var drop = new GraphicsPath())
                {
                    drop.AddArc(3.5f, 6, 11, 11, -30, 240);
                    drop.AddLine(drop.GetLastPoint(), new PointF(9, 1.5f));
                    drop.CloseFigure();
                    g.DrawPath(pen, drop);
                }
            }
            else
            {
                g.DrawRectangle(pen, 1, 5, 16, 8);
                for (int i = 4; i <= 14; i += 3) g.DrawLine(pen, i, 5, i, i % 2 == 0 ? 9 : 8);
            }
        }
        return bmp;
    }

    Image DrawBubble()
    {
        var bmp = new Bitmap(Px(18), Px(18));
        using (var g = Graphics.FromImage(bmp))
        using (var pen = new Pen(Ui.Fore, 1.6f))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(bmp.Width / 18f, bmp.Height / 18f);
            pen.LineJoin = LineJoin.Round;
            g.DrawPolygon(pen, new[] { new PointF(2, 3), new PointF(16, 3), new PointF(16, 12),
                new PointF(9, 12), new PointF(5, 16), new PointF(5, 12), new PointF(2, 12) });
        }
        return bmp;
    }

    void Center()
    {
        var screen = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(screen.Left + (screen.Width - Width) / 2, screen.Top + Px(24));
    }

    // Windows 11 bo goc va ve vien muot; Windows 10 thi tu cat va tu ve
    void Decorate()
    {
        try
        {
            int round = 2;   // DWMWCP_ROUND
            nativeCorners = DwmSetWindowAttribute(Handle, 33, ref round, 4) == 0;
            if (nativeCorners)
            {
                Color c = Ui.Border;
                int colorRef = c.R | (c.G << 8) | (c.B << 16);
                DwmSetWindowAttribute(Handle, 34, ref colorRef, 4);
            }
        }
        catch (DllNotFoundException) { nativeCorners = false; }
        catch (EntryPointNotFoundException) { nativeCorners = false; }
        if (!nativeCorners)
            using (var path = Rounded(new Rectangle(0, 0, Width, Height), Px(10))) Region = new Region(path);
    }

    static GraphicsPath Rounded(Rectangle r, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (nativeCorners) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = Rounded(new Rectangle(0, 0, Width - 1, Height - 1), Px(10)))
        using (var pen = new Pen(Ui.Border))
            e.Graphics.DrawPath(pen, path);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) tips.Dispose();
        base.Dispose(disposing);
    }

    void Choose(Mode mode) { Chosen = mode; DialogResult = DialogResult.OK; }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel;
        else if (e.KeyCode == Keys.D1 || e.KeyCode == Keys.NumPad1) Choose(Mode.Ocr);
        else if (e.KeyCode == Keys.D2 || e.KeyCode == Keys.NumPad2) Choose(Mode.Color);
        else if (e.KeyCode == Keys.D3 || e.KeyCode == Keys.NumPad3) Choose(Mode.Ruler);
    }
}

class Overlay : Form
{
    public Rectangle Selection;
    public string Picked;
    readonly Bitmap shot;
    readonly Mode mode;
    readonly Font font = new Font("Consolas", 10f);
    Point start, mouse;
    bool dragging;

    const int Cells = 15, Zoom = 10;

    public Overlay(Bitmap shot, Rectangle area, Mode mode)
    {
        this.shot = shot;
        this.mode = mode;
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = area;
        BackgroundImage = shot;
        TopMost = true;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        KeyPreview = true;
        Cursor = Cursors.Cross;
        Shown += delegate { Bounds = area; Activate(); mouse = PointToClient(Cursor.Position); Invalidate(); };
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) font.Dispose();
        base.Dispose(disposing);
    }

    Color PixelAt(Point p)
    {
        return shot.GetPixel(Math.Max(0, Math.Min(shot.Width - 1, p.X)), Math.Max(0, Math.Min(shot.Height - 1, p.Y)));
    }

    static string Hex(Color c) { return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); }
    static string Rgb(Color c) { return string.Format("rgb({0}, {1}, {2})", c.R, c.G, c.B); }
    static string Hsl(Color c)
    {
        return string.Format("hsl({0}, {1}%, {2}%)", (int)Math.Round(c.GetHue()) % 360,
            (int)Math.Round(c.GetSaturation() * 100), (int)Math.Round(c.GetBrightness() * 100));
    }

    void Pick(string value) { Picked = value; DialogResult = DialogResult.OK; }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel;
        if (mode != Mode.Color) return;
        if (e.KeyCode == Keys.R) Pick(Rgb(PixelAt(mouse)));
        if (e.KeyCode == Keys.H) Pick(Hsl(PixelAt(mouse)));
        // Phim mui ten: nhich con tro tung pixel
        int dx = e.KeyCode == Keys.Left ? -1 : e.KeyCode == Keys.Right ? 1 : 0;
        int dy = e.KeyCode == Keys.Up ? -1 : e.KeyCode == Keys.Down ? 1 : 0;
        if (dx != 0 || dy != 0) Cursor.Position = new Point(Cursor.Position.X + dx, Cursor.Position.Y + dy);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) { DialogResult = DialogResult.Cancel; return; }
        if (mode == Mode.Color) { Pick(Hex(PixelAt(e.Location))); return; }
        start = e.Location;
        Selection = new Rectangle(start, Size.Empty);
        dragging = true;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        mouse = e.Location;
        if (mode == Mode.Color) { Invalidate(); return; }
        if (!dragging) return;
        Selection = Rectangle.FromLTRB(Math.Min(start.X, e.X), Math.Min(start.Y, e.Y),
            Math.Max(start.X, e.X), Math.Max(start.Y, e.Y));
        Selection.Intersect(ClientRectangle);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!dragging) return;
        dragging = false;
        // Thuoc do chap nhan ca duong ke mong
        bool ok = mode == Mode.Ruler ? Selection.Width > 1 || Selection.Height > 1
                                     : Selection.Width > 5 && Selection.Height > 5;
        DialogResult = ok ? DialogResult.OK : DialogResult.Cancel;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        if (mode == Mode.Color) { DrawMagnifier(g); return; }   // khong lam toi de giu dung mau
        using (var shade = new SolidBrush(Color.FromArgb(mode == Mode.Ocr ? 90 : 40, 0, 0, 0)))
        using (var region = new Region(ClientRectangle))
        {
            region.Exclude(Selection);
            g.FillRegion(shade, region);
        }
        g.DrawRectangle(Pens.DeepSkyBlue, Selection.X, Selection.Y, Selection.Width - 1, Selection.Height - 1);
        if (mode == Mode.Ruler && dragging)
            DrawLabel(g, Selection.Width + " x " + Selection.Height + " px", new Point(mouse.X + 16, mouse.Y + 16));
    }

    void DrawLabel(Graphics g, string text, Point at)
    {
        Size size = Size.Ceiling(g.MeasureString(text, font));
        int x = Math.Min(at.X, ClientSize.Width - size.Width - 8);
        int y = Math.Min(at.Y, ClientSize.Height - size.Height - 8);
        using (var back = new SolidBrush(Ui.Back))
            g.FillRectangle(back, x, y, size.Width + 8, size.Height + 8);
        using (var ink = new SolidBrush(Ui.Fore)) g.DrawString(text, font, ink, x + 4, y + 4);
    }

    void DrawMagnifier(Graphics g)
    {
        const int side = Cells * Zoom;
        Color color = PixelAt(mouse);
        string info = Hex(color) + "\n" + Rgb(color) + "\n" + Hsl(color) + "\nClick: HEX  R: RGB  H: HSL";
        Size text = Size.Ceiling(g.MeasureString(info, font));
        int width = Math.Max(side, text.Width + 8), height = side + text.Height + 8;
        int x = mouse.X + 24, y = mouse.Y + 24;
        if (x + width > ClientSize.Width) x = mouse.X - 24 - width;
        if (y + height > ClientSize.Height) y = mouse.Y - 24 - height;

        using (var back = new SolidBrush(Ui.Back))
            g.FillRectangle(back, x, y, width, height);
        for (int i = 0; i < Cells; i++)
            for (int j = 0; j < Cells; j++)
                using (var b = new SolidBrush(PixelAt(new Point(mouse.X + i - Cells / 2, mouse.Y + j - Cells / 2))))
                    g.FillRectangle(b, x + (width - side) / 2 + i * Zoom, y + j * Zoom, Zoom, Zoom);
        g.DrawRectangle(Pens.White, x + (width - side) / 2 + Cells / 2 * Zoom, y + Cells / 2 * Zoom, Zoom, Zoom);
        g.DrawRectangle(Pens.Black, x + (width - side) / 2 + Cells / 2 * Zoom - 1, y + Cells / 2 * Zoom - 1, Zoom + 2, Zoom + 2);
        using (var ink = new SolidBrush(Ui.Fore)) g.DrawString(info, font, ink, x + 4, y + side + 4);
    }
}
