// Mở exe lần nữa trong lúc mèo đang chạy: mèo đang chạy nhận tín hiệu và gọi Summon:
// mèo đang ẩn thì hiện lại, Cài đặt mở ra (đã mở thì đưa lên trước, không mở cửa sổ thứ hai).
using System;
using System.Windows.Forms;

static class SecondLaunch
{
    static int Count() { int n = 0; foreach (Form f in Application.OpenForms) if (f.GetType().Name == "SettingsForm" && !f.IsDisposed) n++; return n; }

    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var cat = Kit.NewCat();
        var summon = cat.GetType().GetMethod("Summon", Kit.B);
        Kit.Check(summon != null, "mèo có Summon");
        cat.Hide(); Kit.Pump(100);
        summon.Invoke(cat, null); Kit.Pump(400);
        Kit.Check(cat.Visible, "mèo đang ẩn: hiện lại");
        Kit.Check(Count() == 1, "mở Cài đặt (" + Count() + " cửa sổ)");
        Form sf = null; foreach (Form f in Application.OpenForms) if (f.GetType().Name == "SettingsForm") sf = f;
        if (sf != null) sf.WindowState = FormWindowState.Minimized;
        Kit.Pump(200);
        summon.Invoke(cat, null); Kit.Pump(300);
        Kit.Check(Count() == 1, "gọi lần nữa: không mở cửa sổ thứ hai (" + Count() + ")");
        Kit.Check(sf != null && sf.WindowState == FormWindowState.Normal, "Cài đặt đang thu nhỏ thì bật lên lại");
        var ev = Kit.T("Installer").GetField("ShowEventName", Kit.B);
        Kit.Check(ev != null && ((string)ev.GetValue(null)).Length > 0, "có tên tín hiệu cho lần mở thứ hai");
        return Kit.Done(sf, cat);
    }
}
