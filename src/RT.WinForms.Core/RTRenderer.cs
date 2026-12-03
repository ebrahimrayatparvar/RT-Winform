using System.Drawing.Drawing2D;
namespace RT.WinForms.Core;
public static class RTRenderer
{
    public static GraphicsPath Rounded(Rectangle bounds,int radius)
    {
        var path=new GraphicsPath();
        if(bounds.Width<=0||bounds.Height<=0)return path;
        int d=(int)Math.Min(Math.Min(bounds.Width,bounds.Height),Math.Max(0L,2L*radius));
        if(d==0)path.AddRectangle(bounds);
        else{path.AddArc(bounds.X,bounds.Y,d,d,180,90);path.AddArc(bounds.Right-d,bounds.Y,d,d,270,90);path.AddArc(bounds.Right-d,bounds.Bottom-d,d,d,0,90);path.AddArc(bounds.X,bounds.Bottom-d,d,d,90,90);}
        path.CloseFigure();return path;
    }
    public static Color Blend(Color a,Color b,double fraction)
    {
        fraction=Math.Clamp(fraction,0,1);
        int L(int x,int y)=>(int)Math.Round(x+(y-x)*fraction);
        return Color.FromArgb(L(a.A,b.A),L(a.R,b.R),L(a.G,b.G),L(a.B,b.B));
    }
    public static void Fill(Graphics g,Rectangle bounds,int radius,Color start,Color end,float angle=90)
    {
        if(bounds.Width<=0||bounds.Height<=0)return;
        using var path=Rounded(bounds,radius);
        using Brush brush=start==end?new SolidBrush(start):new LinearGradientBrush(bounds,start,end,angle);
        g.FillPath(brush,path);
    }
    public static void Shadow(Graphics g,Rectangle bounds,int radius,int depth,Color color)
    {
        depth=Math.Clamp(depth,0,24);
        for(int i=depth;i>0;i--){var b=Rectangle.Inflate(bounds,i,i);b.Offset(0,depth/2);using var path=Rounded(b,radius+i);using var brush=new SolidBrush(Color.FromArgb(Math.Max(1,color.A/(depth+1)),color));g.FillPath(brush,path);}
    }
}