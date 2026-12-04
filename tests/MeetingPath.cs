// Chế độ họp: dấu "đang dùng micro" của một exe chỉ tính khi chính file exe đó (đúng đường dẫn) đang chạy.
// App khác trùng tên nhưng ở chỗ khác không làm mèo tưởng đang họp.
using System;
using System.Diagnostics;

static class MeetingPath
{
    [STAThread]
    static int Main(string[] args)
    {
        Kit.Init(args);
        var m = Kit.T("CatForm").GetMethod("RunningAt", Kit.B);
        Kit.Check(m != null, "có RunningAt");
        string me; using (var p = Process.GetCurrentProcess()) me = p.MainModule.FileName;
        string name = System.IO.Path.GetFileNameWithoutExtension(me);
        Func<string, bool> run = delegate(string path) { return (bool)m.Invoke(null, new object[] { path, name }); };
        Kit.Check(run(me), "đúng đường dẫn exe đang chạy: tính (" + me + ")");
        Kit.Check(run(me.ToUpperInvariant()), "khác hoa / thường vẫn tính");
        Kit.Check(!run(@"C:\Somewhere\Else\" + name + ".exe"), "cùng tên, khác chỗ: không tính");
        Kit.Check(!(bool)m.Invoke(null, new object[] { @"C:\x\khong-co-app-nay-123.exe", "khong-co-app-nay-123" }), "app không chạy: không tính");
        return Kit.Done();
    }
}
