using System;
using System.Drawing;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Reflection;

[assembly:AssemblyTitle("Mic Mini · Typeless")]
[assembly:AssemblyDescription("DJI Mic Mini 配对键 → Typeless 右 Alt")]
[assembly:AssemblyVersion("1.0.0.0")]

internal sealed class Bridge : ApplicationContext
{
    const string AppName = "Mic Mini · Typeless";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName = "MicMiniTypeless";
    const string Instance = @"Local\MicMiniTypeless_4011";
    const string Stats = Instance + "_Stats";
    readonly VolumeGuard guard = new VolumeGuard();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly ToolStripMenuItem state,app,last,count,enabled,filter,startup;
    readonly MemoryMappedFile stats;
    readonly MemoryMappedViewAccessor view;
    readonly Stopwatch uptime=Stopwatch.StartNew();
    readonly object sending=new object();
    volatile bool closing,ready,active=true,protect=true;
    volatile int presses,sent,error;
    volatile string lastInfo="等待发射器短按";
    volatile string receiverInfo="正在查找接收器";
    int pulse;
    static string Command {get {return "\""+Application.ExecutablePath+"\"";}}
    static bool IsStartup()
    {
        try {using (var key=Registry.CurrentUser.OpenSubKey(RunKey))
            return key!=null && String.Equals(key.GetValue(RunName) as string,Command,StringComparison.OrdinalIgnoreCase);
        } catch {return false;}
    }
    void SetStartup(object sender,EventArgs args)
    {
        try {
            using (var key=Registry.CurrentUser.CreateSubKey(RunKey)) {
                if(IsStartup()) key.DeleteValue(RunName,false);
                else key.SetValue(RunName,Command);
            }
        } catch (Exception ex) { MessageBox.Show(ex.Message,AppName); }
        startup.Checked=IsStartup();
    }
    ToolStripMenuItem Item(string label, EventHandler click)
    {
        var item=new ToolStripMenuItem(label);
        if(click==null) item.Enabled=false; else item.Click+=click;
        menu.Items.Add(item);
        return item;
    }
    internal Bridge()
    {
        // Per-login, in-memory counters only. No log files or microphone access.
        stats=MemoryMappedFile.CreateOrOpen(Stats,64);
        view=stats.CreateViewAccessor();
        menu.ShowImageMargin=false;
        menu.ShowCheckMargin=true;
        menu.Font=new Font("Microsoft YaHei UI",9.5f);
        var title=new ToolStripLabel(AppName);
        title.Font=new Font(menu.Font,FontStyle.Bold);
        title.Margin=new Padding(6,6,6,5);
        menu.Items.Add(title);
        state=Item("",null);
        app=Item("",null);
        last=Item("",null);
        count=Item("",null);
        menu.Items.Add(new ToolStripSeparator());
        enabled=Item("配对键控制听写",delegate {active=!active; Sync(true);});
        filter=Item("拦截随按键产生的音量＋",delegate {protect=!protect; Sync(true);});
        startup=Item("登录时自动启动",SetStartup);
        menu.Items.Add(new ToolStripSeparator());
        Item("使用说明",delegate {
            MessageBox.Show("先打开 Typeless，把光标放到输入框。\n\n短按发射器配对键开始听写，再短按一次结束。两次请间隔至少半秒。电源键仍控制降噪。请勿长按配对键。\n\n此工具只模拟右 Alt，不会按回车。若按键未生效，请检查 Typeless 的听写快捷键和本菜单的按键计数。\n\n音量过滤按时间匹配，偶尔可能漏过。若影响键盘音量，可关闭过滤。退出工具即可停止映射。",AppName,MessageBoxButtons.OK,MessageBoxIcon.Information);
        });
        Item("退出",delegate {ExitThread();});
        menu.Opening+=delegate {Sync(true);};
        tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        tray.ContextMenuStrip=menu;
        tray.MouseClick+=delegate(object sender,MouseEventArgs e) {
            if(e.Button==MouseButtons.Left) menu.Show(Cursor.Position);
        };
        Sync(true);
        tray.Visible=true;
        timer.Interval=300;
        timer.Tick+=delegate { Sync(menu.Visible || ++pulse%10==0); };
        timer.Start();
        new Thread(Listen){IsBackground=true,Name="DJI HID"}.Start();
    }
    void Sync(bool detail)
    {
        bool need = ready && active && protect;
        if (need && !guard.Installed) guard.Install();
        else if (!need && guard.Installed) guard.Dispose();
        guard.Enable(need && guard.Installed);
        // Fixed set of non-content counters exposed only for local diagnostics.
        view.Write(0,ready?1:0);
        view.Write(4,presses);
        view.Write(8,sent);
        view.Write(12,guard.Matched);
        view.Write(16,guard.Installed?1:0);
        view.Write(20,error);
        view.Write(24,active?1:0);
        string info=active ? receiverInfo : "已暂停";
        string tip=AppName+"\n"+info+"  ·  已发送 "+sent+" 次";
        if(tray.Text!=tip) tray.Text=tip;
        if (!detail) return;
        state.Text=receiverInfo;
        app.Text=Shortcut.Running() ? "Typeless 正在运行  ·  右 Alt" : "请启动 Typeless";
        last.Text=lastInfo;
        count.Text="短按 "+presses+" 次  ·  已发送 "+sent+" 次  ·  音量拦截 "+guard.Matched+" 次";
        enabled.Checked=active;
        filter.Checked=protect;
        filter.Text=need && !guard.Installed ? "音量过滤未能启动" : "拦截随按键产生的音量＋";
        startup.Checked=IsStartup();
    }
    void Report(int code,string info)
    {
        error=code;
        lastInfo=DateTime.Now.ToString("HH:mm:ss")+"  "+info;
    }
    void Trigger()
    {
        if (!active || closing) return;
        guard.Mark();
        presses++;
        if (!Shortcut.Running()) {Report(1,"Typeless 未运行");return;}
        if (Shortcut.ModifiersDown()) {Report(2,"组合键按住，已略过");return;}
        lock (sending) {
            if (closing || !active) return;
            if (!Shortcut.Press()) {Report(3,"Windows 未接受快捷键");return;}
        }
        sent++;
        Report(0,"已发送右 Alt");
    }
    void Listen()
    {
        while (!closing) {
            try {
                string path=Receiver.Find();
                if (path==null) receiverInfo="等待 USB 接收器";
                else using (var d=new Receiver(path)) {
                    var edges=new Edges();
                    receiverInfo="DJI 接收器已连接";
                    ready=true;
                    while(!closing && d.Read()) {
                        if (edges.Tap(d.IsLouder(d.Buffer),uptime.ElapsedMilliseconds)) Trigger();
                    }
                }
            } catch (System.ComponentModel.Win32Exception ex) {
                receiverInfo="等待接收器重连 ("+ex.NativeErrorCode+")";
            } catch (Exception) {receiverInfo="接口读取失败，正在重试";}
            finally {ready=false;}
            Thread.Sleep(1500);
        }
    }
    protected override void ExitThreadCore()
    {
        closing=true;
        timer.Stop();
        guard.Dispose();
        lock (sending) {} // Let an in-flight Alt key-up finish before process exit.
        tray.Visible=false;
        tray.Dispose();
        menu.Dispose();
        timer.Dispose();
        view.Dispose();
        stats.Dispose();
        base.ExitThreadCore();
    }
    [STAThread] static void Main()
    {
        bool owner;
        using(var single=new Mutex(true,Instance,out owner)) {
            if (!owner) {
                MessageBox.Show("工具已在运行。请在任务栏托盘中点击麦克风图标。", AppName);
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var context=new Bridge()) Application.Run(context);
            single.ReleaseMutex();
        }
    }
}
