// Đồ nghề chung cho các bài thử tự động (tests\*.cs). Mỗi bài thử là một exe nhỏ, nạp build\MeoGoPhim.exe
// bằng reflection rồi điều khiển cửa sổ Cài đặt như người thật. Chạy hết bằng tests\run-tests.ps1.
// Dữ liệu (settings.txt, yêu thích…) để trong một thư mục tạm riêng: không đụng tới thiết lập thật của bạn.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

static class Kit
{
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Point p);
    [DllImport("user32.dll")] static extern void mouse_event(int f, int dx, int dy, int data, IntPtr extra);

    public static readonly BindingFlags B = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
    public static Assembly Asm;
    public static string DataDir;
    static int fails, passes;
    static Point mouseStart;

    // args[0] = đường dẫn MeoGoPhim.exe; args[1] (tuỳ chọn) = thư mục dữ liệu tạm
    public static void Init(string[] args)
    {
        Asm = Assembly.LoadFrom(Path.GetFullPath(args[0]));
        DataDir = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "MeoGoPhim-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(DataDir);
        T("Settings").GetField("dir", B).SetValue(null, DataDir);
        Application.EnableVisualStyles();
        T("KeySound").GetField("Muted").SetValue(null, true);
        GetCursorPos(out mouseStart);
    }

    public static Type T(string name) { return Asm.GetType("MeoGoPhim." + name, true); }
    public static object Get(object o, string member)
    {
        var t = o as Type ?? o.GetType(); object inst = o is Type ? null : o;
        var f = t.GetField(member, B); if (f != null) return f.GetValue(inst);
        return t.GetProperty(member, B).GetValue(inst, null);
    }
    public static void Set(object o, string field, object v) { var t = o as Type ?? o.GetType(); t.GetField(field, B).SetValue(o is Type ? null : o, v); }

    public static Form NewCat() { return (Form)Activator.CreateInstance(T("CatForm")); }
    public static object Cfg(Form cat) { return Get(cat, "Cfg"); }

    // Mở cửa sổ Cài đặt ở trang page, đặt ở góc trên trái màn hình
    public static Form OpenSettings(Form cat, int page)
    {
        var sf = (Form)Activator.CreateInstance(T("SettingsForm"), B, null, new object[] { cat, page, false }, null);
        Set(cat, "settingsForm", sf);
        sf.StartPosition = FormStartPosition.Manual; sf.Location = new Point(100, 60);
        sf.Show(); sf.Activate(); Pump(800);
        return sf;
    }

    public static void Pump(int ms)
    {
        var t = DateTime.Now;
        while ((DateTime.Now - t).TotalMilliseconds < ms) { Application.DoEvents(); Thread.Sleep(5); }
    }
    public static List<Control> All(Control root, string typeName)
    {
        var t = T(typeName); var l = new List<Control>();
        Walk(root, t, l); return l;
    }
    static void Walk(Control r, Type t, List<Control> l) { foreach (Control c in r.Controls) { if (t.IsInstanceOfType(c)) l.Add(c); Walk(c, t, l); } }
    public static List<Control> Visible(Control root, string typeName)
    {
        var l = new List<Control>();
        foreach (var c in All(root, typeName)) if (c.Visible) l.Add(c);
        l.Sort(delegate(Control x, Control y) { return x.Top != y.Top ? x.Top - y.Top : x.Left - y.Left; });
        return l;
    }
    public static Form Popup() { foreach (Form f in Application.OpenForms) if (f.GetType().Name == "DropPopup" && f.Visible) return f; return null; }
    public static Control ChipText(Control root, string text)
    {
        foreach (var c in All(root, "Chip")) if (c.Visible && c.Text == text) return c;
        return null;
    }

    // Thanh chọn có ảnh (DropBar cao) có nhiều lựa chọn nhất, hoặc có đúng n lựa chọn
    public static Control TileBar(Form sf, int n = -1)
    {
        Control best = null; int bestN = -1;
        foreach (var b in All(sf, "DropBar"))
        {
            if (b.Height < 50) continue;
            string sub = (string)Get(b, "Sub");
            int k = 0; foreach (var part in sub.Split(' ')) if (int.TryParse(part, out k)) break;
            if (n >= 0 ? k == n : k > bestN) { best = b; bestN = k; if (n >= 0) break; }
        }
        return best;
    }
    // Thanh danh sách chữ (DropBar thấp) dài nhất
    public static Control ListBar(Form sf)
    {
        Control best = null;
        foreach (var b in All(sf, "DropBar"))
            if (b.Height < 50 && (best == null || ((string)Get(b, "AllText")).Length > ((string)Get(best, "AllText")).Length)) best = b;
        return best;
    }
    // Bấm không cần chuột thật (gọi thẳng OnClick)
    public static void Invoke(Control c) { c.GetType().GetMethod("OnClick", B).Invoke(c, new object[] { EventArgs.Empty }); }

    // ---- chuột thật (để bắt lỗi chỉ xảy ra khi bấm thật: mất focus, bảng tự đóng…) ----
    public static void ClickAt(Control c, Point p, bool right = false)
    {
        var s = c.PointToScreen(p); SetCursorPos(s.X, s.Y); Pump(120);
        mouse_event(right ? 8 : 2, 0, 0, 0, IntPtr.Zero); mouse_event(right ? 16 : 4, 0, 0, 0, IntPtr.Zero); Pump(300);
    }
    public static void Click(Control c) { ClickAt(c, new Point(c.Width / 2, c.Height / 2)); }
    public static void MoveTo(int x, int y) { SetCursorPos(x, y); Pump(150); }
    public static void Wheel(int delta) { mouse_event(0x0800, 0, 0, delta, IntPtr.Zero); Pump(300); }

    public static void Check(bool ok, string what)
    {
        Console.WriteLine((ok ? "  PASS  " : "  FAIL  ") + what);
        if (ok) passes++; else fails++;
    }
    public static void Info(string what) { Console.WriteLine("  ····  " + what); }

    // Đóng mọi cửa sổ, trả chuột về chỗ cũ, xoá thư mục tạm. Trả về mã thoát (0 = không có FAIL)
    public static int Done(params Form[] forms)
    {
        var p = Popup(); if (p != null) p.Close();
        foreach (var f in forms) if (f != null && !f.IsDisposed) f.Close();
        Pump(200);
        SetCursorPos(mouseStart.X, mouseStart.Y);
        try { Directory.Delete(DataDir, true); } catch { }
        Console.WriteLine("  " + passes + " pass, " + fails + " fail");
        return fails == 0 ? 0 : 1;
    }
}
