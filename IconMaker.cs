using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
class IconMaker
{
    static GraphicsPath Round(float x, float y,float w, float h,float r)
    {
        var p=new GraphicsPath();
        p.AddArc(x,y,2*r,2*r,180,90);
        p.AddArc(x+w-2*r,y,2*r,2*r,270,90);
        p.AddArc(x+w-2*r,y+h-2*r,2*r,2*r,0,90);
        p.AddArc(x,y+h-2*r,2*r,2*r,90,90);
        p.CloseFigure();
        return p;
    }
    static byte[] Draw(int size)
    {
        using (var b=new Bitmap(size,size))
        using (var g=Graphics.FromImage(b))
        using (var m=new MemoryStream())
        using (var bg = new LinearGradientBrush(new Point(20,2),new Point(72,96),Color.FromArgb(14,68,73),Color.FromArgb(9,28,47)))
        using (var lime = new SolidBrush(Color.FromArgb(105,251,189)))
        using (var line = new Pen(Color.White,7)) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.ScaleTransform(size/100f,size/100f);
            g.FillPath(bg,Round(0,0,100,100,24));
            g.FillPath(lime,Round(35,13,30,46,15));
            line.StartCap=line.EndCap=LineCap.Round;
            g.DrawArc(line,23,18,54,54,0,180);
            g.DrawLine(line,50,73,50,85);
            g.DrawLine(line,37,85,63,85);
            b.Save(m,ImageFormat.Png);
            return m.ToArray();
        }
    }
    static void Main()
    {
        var sizes=new int[]{16,20,24,32,40,48,64,128,256};
        using(var w=new BinaryWriter(File.Create("MicMini.ico"))) {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset=6+16*sizes.Length;
            foreach(var size in sizes) {
                var data=Draw(size);
                w.Write((byte)size); w.Write((byte)size); w.Write((short)0);
                w.Write((short)1); w.Write((short)32); w.Write(data.Length); w.Write(offset);
                offset+=data.Length;
            }
            foreach(var size in sizes) w.Write(Draw(size));
        }
    }
}
