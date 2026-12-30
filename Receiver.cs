using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

// Open only the consumer-control collection of the DJI USB receiver.
internal sealed class Receiver : IDisposable
{
    const string DevicePrefix = @"\\?\hid#vid_2ca3&pid_4011&mi_00&col01#";
    const int HidSuccess = 0x00110000;
    const ushort Consumer = 12;
    internal const ushort Louder = 0xE9;
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid value);
    [DllImport("cfgmgr32.dll", CharSet=CharSet.Unicode)]
    static extern uint CM_Get_Device_Interface_List_SizeW(out uint size, ref Guid type, string device, uint flags);
    [DllImport("cfgmgr32.dll", CharSet=CharSet.Unicode)]
    static extern uint CM_Get_Device_Interface_ListW(ref Guid type, string device, [Out] char[] buf, uint size, uint flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern SafeFileHandle CreateFile(string name, uint access, int share, IntPtr sec, int mode, int flags, IntPtr temp);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool ReadFile(SafeFileHandle f, [Out] byte[] buf, int size, out int read, IntPtr overlap);
    [DllImport("hid.dll",SetLastError=true)]
    static extern bool HidD_GetPreparsedData(SafeFileHandle f, out IntPtr data);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data, [Out] ushort[] caps);
    [DllImport("hid.dll")] static extern int HidP_GetUsages(int kind, ushort page, ushort link,
         [Out] ushort[] keys, ref uint count, IntPtr data, byte[] report, int bytes);
    [DllImport("hid.dll")] static extern int HidP_SetUsages(int kind, ushort page, ushort link,
         ushort[] keys, ref uint count, IntPtr data, [In, Out] byte[] report, int bytes);

    internal static string Find()
    {
        Guid guid;
        HidD_GetHidGuid(out guid);
        uint len;
        if (CM_Get_Device_Interface_List_SizeW(out len,ref guid,null,0)!=0 || len<2) return null;
        char[] buf = new char[len];
        if (CM_Get_Device_Interface_ListW(ref guid,null,buf,len,0)!=0) return null;
        foreach(string s in new string(buf).Split('\0'))
            if (s.StartsWith(DevicePrefix,StringComparison.OrdinalIgnoreCase)) return s;
        return null;
    }
    IntPtr data;
    SafeFileHandle file;
    internal readonly byte[] Buffer;
    internal Receiver(string path)
    {
        // GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE, OPEN_EXISTING
        file = CreateFile(path,0x80000000u,3,IntPtr.Zero,3,0,IntPtr.Zero);
        try
        {
            if (file.IsInvalid || !HidD_GetPreparsedData(file,out data)) throw new Win32Exception();
            ushort[] caps = new ushort[32];
            if (HidP_GetCaps(data,caps)!=HidSuccess || caps[0]!=1 || caps[1]!=Consumer || caps[2]<2)
                throw new InvalidDataException("Unexpected receiver HID descriptor");
            Buffer = new byte[caps[2]];
        }
        catch { Dispose(); throw; }
    }
    internal bool Read()
    {
        int n;
        if (!ReadFile(file,Buffer,Buffer.Length,out n,IntPtr.Zero)) throw new Win32Exception();
        return n==Buffer.Length;
    }
    internal bool? IsLouder(byte[] report)
    {
        uint count = 32;
        ushort[] usages = new ushort[count];
        if (report.Length!=Buffer.Length || HidP_GetUsages(0,Consumer,0,usages,ref count,data,report,report.Length)!=HidSuccess)
            return null;
        for(int i=0;i<count;i++) if (usages[i]==Louder) return true;
        return false;
    }
    // Offline check against the live HID descriptor. Only edits this in-memory byte array.
    internal byte[] Sample(ushort usage)
    {
        byte[] report = new byte[Buffer.Length];
        uint count=1;
        int code=HidP_SetUsages(0,Consumer,0,new ushort[]{usage},ref count,data,report,report.Length);
        if (code!=HidSuccess) throw new InvalidDataException("HidP_SetUsages: "+code.ToString("x8"));
        return report;
    }
    public void Dispose()
    {
        if (data!=IntPtr.Zero) { HidD_FreePreparsedData(data); data=IntPtr.Zero; }
        if (file!=null) file.Dispose();
    }
}
