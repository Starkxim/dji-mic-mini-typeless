using System;
using System.Threading;
using System.Runtime.InteropServices;
class Check
{
    static void Test(bool ok,string name) {
        if(!ok) throw new Exception("FAIL: "+name);
        Console.WriteLine("PASS "+name);
    }
    static void Main()
    {
        Test(Shortcut.Running(),"Typeless is running in the same session");
        var down=Shortcut.RightAlt(false); var up=Shortcut.RightAlt(true);
        Test(Marshal.SizeOf(down)==40 && down.type==1 && down.vk==0xa5 && down.flags==1 && up.flags==3 && up.vk==down.vk && down.scan==0x38 && up.scan==down.scan,"x64 RightAlt extended down/up packet format (not sent)");
        using(var rx=new Receiver(Receiver.Find())) {
            var e=new Edges();
            var d=rx.Sample(Receiver.Louder);
            var r=(byte[])d.Clone();
            Array.Clear(r,1,r.Length-1);
            Test(rx.IsLouder(d)==true && rx.IsLouder(r)==false && rx.IsLouder(new byte[1])==null, "Actual descriptor parsed; local samples "+BitConverter.ToString(d)+" / "+BitConverter.ToString(r));
            foreach (ushort u in new ushort[]{0xea,0xe2,0xcd,0xb5,0xb6,0xb1,0xb7})
                Test(rx.IsLouder(rx.Sample(u))==false, "ignore HID usage "+u.ToString("X"));
            Test(e.Tap(rx.IsLouder(d),0) && !e.Tap(rx.IsLouder(d),700) && !e.Tap(rx.IsLouder(r),720) && e.Tap(rx.IsLouder(d),900),"single transition per tap, even if held");
            Test(!e.Tap(false,940) && !e.Tap(true,1010) && !e.Tap(false,1020) && e.Tap(true,1510),"reject bouncing, then allow next tap");
            e.Tap(false,1580);
            int n=0;
            for(int i=0;i<100;i++) {
                long ms=2000+i*1000;
                if(e.Tap(rx.IsLouder(d),ms)) n++;
                if(e.Tap(rx.IsLouder(d),ms+10)) n++;
                if(e.Tap(rx.IsLouder(r),ms+60)) n++;
            }
            Test(n==100,"100 synthetic taps produce 100 triggers");
        }
        using(var v=new VolumeGuard()) {
            v.Enable(true);
            Test(!v.Match(),"no recent DJI event leaves system volume alone");
            v.Mark(); Test(v.Match() && !v.Match(),"single-use volume filter");
            v.Mark(); Thread.Sleep(80); Test(!v.Match(),"stale match discarded");
            v.Enable(false); v.Mark(); Test(!v.Match(),"filter off");
        }
    }
}
