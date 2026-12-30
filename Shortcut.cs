using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

// A rising edge represents one tap. A second down with no release is ignored.
internal sealed class Edges
{
    bool held;
    long accepted = -1000;
    internal bool Tap(bool? down, long nowMs)
    {
        if (!down.HasValue) return false;
        if (!down.Value) { held = false; return false; }
        if (held) return false;
        held = true;
        if (nowMs-accepted < 480) return false;
        accepted = nowMs;
        return true;
    }
}

internal static class Shortcut
{
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll", SetLastError=true)] static extern uint SendInput(uint count, Input[] input, int size);
    // x64 INPUT, with KEYBDINPUT at offset 8.
    [StructLayout(LayoutKind.Explicit, Size=40)]
    internal struct Input
    {
        [FieldOffset(0)] internal uint type;
        [FieldOffset(8)] internal ushort vk;
        [FieldOffset(10)] internal ushort scan;
        [FieldOffset(12)] internal uint flags;
    }
    internal static Input RightAlt(bool up)
    {
        return new Input {type=1, vk=0xA5, scan=0x38, flags=up ? 3u : 1u};
    }
    internal static bool Running()
    {
        var processes = Process.GetProcessesByName("Typeless");
        try {
            using (Process me = Process.GetCurrentProcess())
                foreach (var p in processes)
                    if (p.SessionId == me.SessionId) return true;
        } catch (InvalidOperationException) {}
        finally { foreach (var p in processes) p.Dispose(); }
        return false;
    }
    internal static bool ModifiersDown()
    {
        // Avoid invoking translation or Ask Anything if another key is held.
        foreach(int key in new int[]{0x10,0x11,0x12,0x5B,0x5C,0x20})
            if ((GetAsyncKeyState(key)&0x8000)!=0) return true;
        return false;
    }
    static bool Send(bool up)
    {
        return SendInput(1,new Input[]{RightAlt(up)},Marshal.SizeOf(typeof(Input)))==1;
    }
    internal static bool Press()
    {
        if (!Send(false)) return false;
        bool released=false;
        try { Thread.Sleep(120); }
        finally {
            for(int i=0;i<3 && !released;i++) {
                if (i>0) Thread.Sleep(10);
                released=Send(true);
            }
        }
        return released;
    }
}

// The HID read is the only trigger. Volume keys on their own can never start dictation.
// Match the receiver's duplicate system volume event on a short, single-use time window.
internal sealed class VolumeGuard : IDisposable
{
    delegate IntPtr Callback(int code, IntPtr msg, IntPtr data);
    [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SetWindowsHookExW(int id,Callback cb,IntPtr module,uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr msg,IntPtr data);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandleW(IntPtr name);
    readonly Callback callback;
    readonly AutoResetEvent arrived=new AutoResetEvent(false);
    IntPtr hook;
    volatile bool live;
    long stamp;
    long upUntil;
    int matched;
    internal int Matched { get { return Volatile.Read(ref matched); } }
    internal VolumeGuard() { callback=Check; }
    internal bool Installed { get { return hook!=IntPtr.Zero; } }
    internal bool Install()
    {
        if (!Installed) hook=SetWindowsHookExW(13,callback,GetModuleHandleW(IntPtr.Zero),0);
        return Installed;
    }
    internal void Enable(bool on)
    {
        live=on;
        if(!on) Interlocked.Exchange(ref stamp,0);
    }
    internal void Mark()
    {
        if (!live) return;
        Interlocked.Exchange(ref stamp,Stopwatch.GetTimestamp());
        arrived.Set();
    }
    internal bool Match()
    {
        if(!live) return false;
        long start=Stopwatch.GetTimestamp();
        for(int i=0;i<3;i++) {
            long t=Interlocked.Read(ref stamp);
            long now=Stopwatch.GetTimestamp();
            if (t!=0 && now-t <= Stopwatch.Frequency*45/1000 && Interlocked.CompareExchange(ref stamp,0,t)==t)
                return true;
            if (now-start>Stopwatch.Frequency*10/1000 || !arrived.WaitOne(10)) break;
        }
        return false;
    }
    IntPtr Check(int code,IntPtr msg,IntPtr data)
    {
        // No text or other keystrokes are retained. Only test VK_VOLUME_UP.
        if (code==0 && live && Marshal.ReadInt32(data)==0xAF) {
            bool up=(Marshal.ReadInt32(data,8)&0x80)!=0;
            if (!up) {
                upUntil=0;
                if (Match()) {
                    upUntil=Stopwatch.GetTimestamp()+Stopwatch.Frequency/2;
                    Interlocked.Increment(ref matched);
                    return (IntPtr)1;
                }
            } else if (Stopwatch.GetTimestamp()<upUntil) {
                upUntil=0;
                return (IntPtr)1;
            }
        }
        return CallNextHookEx(IntPtr.Zero,code,msg,data);
    }
    public void Dispose()
    {
        Enable(false);
        if (Installed) { UnhookWindowsHookEx(hook); hook=IntPtr.Zero; }
    }
}
