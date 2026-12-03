using System.Drawing.Drawing2D;
using System.Globalization;
using System.Xml;
using System.Xml.Linq;
namespace RT.WinForms.Core;
/// <summary>Restricted, monochrome SVG icon renderer. No external resources or scripts.</summary>
public sealed class RTVectorIcon : IDisposable
{
    private readonly GraphicsPath path = new();
    private readonly RectangleF view;
    private RTVectorIcon(RectangleF view) { this.view=view; }
    public static RTVectorIcon Parse(string svg)
    {
        ArgumentNullException.ThrowIfNull(svg);
        using var reader=XmlReader.Create(new StringReader(svg),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=65536});
        var root=XDocument.Load(reader).Root??throw new FormatException("Missing SVG root.");
        if(root.Name.LocalName!="svg")throw new FormatException("Expected SVG.");
        float[] Numbers(string text)=>text.Split(new[]{' ',',','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(s=>float.Parse(s,CultureInfo.InvariantCulture)).ToArray();
        var box=Numbers((string?)root.Attribute("viewBox")??"0 0 24 24");
        if(box.Length!=4||box.Any(v=>!float.IsFinite(v))||box[2]<=0||box[3]<=0)throw new FormatException("Invalid viewBox.");
        var icon=new RTVectorIcon(new RectangleF(box[0],box[1],box[2],box[3]));
        try
        {
            foreach(var e in root.Elements())
            {
                if(e.Attribute("transform") is not null)throw new NotSupportedException("Transforms are not supported.");
                float N(string name,float fallback=0){var v=(string?)e.Attribute(name);if(v is null)return fallback;var n=float.Parse(v,CultureInfo.InvariantCulture);if(!float.IsFinite(n))throw new FormatException("Nonfinite coordinate.");return n;}
                icon.path.StartFigure();
                switch(e.Name.LocalName)
                {
                    case "rect":icon.path.AddRectangle(new RectangleF(N("x"),N("y"),N("width"),N("height")));break;
                    case "circle":float r=N("r");icon.path.AddEllipse(N("cx")-r,N("cy")-r,2*r,2*r);break;
                    case "ellipse":float rx=N("rx"),ry=N("ry");icon.path.AddEllipse(N("cx")-rx,N("cy")-ry,2*rx,2*ry);break;
                    case "line":icon.path.AddLine(N("x1"),N("y1"),N("x2"),N("y2"));break;
                    case "polygon":case "polyline":
                        var ns=Numbers((string?)e.Attribute("points")??"");if(ns.Length<4||ns.Length%2!=0||ns.Any(v=>!float.IsFinite(v)))throw new FormatException("Invalid points.");
                        var points=Enumerable.Range(0,ns.Length/2).Select(i=>new PointF(ns[2*i],ns[2*i+1])).ToArray();icon.path.AddLines(points);if(e.Name.LocalName=="polygon")icon.path.CloseFigure();break;
                    case "path":AddPath(icon.path,(string?)e.Attribute("d")??"");break;
                    case "title":case "desc":break;
                    default:throw new NotSupportedException("Unsupported SVG element: "+e.Name.LocalName);
                }
            }
            return icon;
        }catch{icon.Dispose();throw;}
    }
    private static void AddPath(GraphicsPath path,string data)
    {
        var tokens=System.Text.RegularExpressions.Regex.Matches(data,@"[A-Za-z]|[-+]?(?:\d*\.\d+|\d+\.?\d*)(?:[eE][-+]?\d+)?").Select(m=>m.Value).ToArray();
        int i=0;char cmd=' ';PointF current=default,start=default;
        float Read(){if(i>=tokens.Length||!float.TryParse(tokens[i++],NumberStyles.Float,CultureInfo.InvariantCulture,out float v)||!float.IsFinite(v))throw new FormatException("Invalid path coordinate.");return v;}
        PointF Point(bool relative){float x=Read(),y=Read();return relative?new(current.X+x,current.Y+y):new(x,y);}
        while(i<tokens.Length)
        {
            if(tokens[i].Length==1&&char.IsLetter(tokens[i][0]))cmd=tokens[i++][0];
            bool rel=char.IsLower(cmd);
            switch(char.ToUpperInvariant(cmd))
            {
                case 'M':current=Point(rel);start=current;path.StartFigure();cmd=rel?'l':'L';break;
                case 'L':var l=Point(rel);path.AddLine(current,l);current=l;break;
                case 'H':float x=Read();var h=new PointF(rel?current.X+x:x,current.Y);path.AddLine(current,h);current=h;break;
                case 'V':float y=Read();var v=new PointF(current.X,rel?current.Y+y:y);path.AddLine(current,v);current=v;break;
                case 'C':var a=Point(rel);var b=Point(rel);var c=Point(rel);path.AddBezier(current,a,b,c);current=c;break;
                case 'Q':var q=Point(rel);var end=Point(rel);path.AddBezier(current,new PointF(current.X+2*(q.X-current.X)/3,current.Y+2*(q.Y-current.Y)/3),new PointF(end.X+2*(q.X-end.X)/3,end.Y+2*(q.Y-end.Y)/3),end);current=end;break;
                case 'Z':path.CloseFigure();current=start;cmd=' ';break;
                default:throw new NotSupportedException("Unsupported SVG path command: "+cmd);
            }
        }
    }
    public void Draw(Graphics graphics,RectangleF bounds,Color color,float strokeWidth=0)
    {
        if(bounds.Width<=0||bounds.Height<=0||path.PointCount==0)return;
        float scale=Math.Min(bounds.Width/view.Width,bounds.Height/view.Height);
        using var copy=(GraphicsPath)path.Clone();
        using var matrix=new Matrix(scale,0,0,scale,bounds.X+(bounds.Width-view.Width*scale)/2-view.X*scale,bounds.Y+(bounds.Height-view.Height*scale)/2-view.Y*scale);
        copy.Transform(matrix);
        if(strokeWidth>0){using var pen=new Pen(color,strokeWidth*scale){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};graphics.DrawPath(pen,copy);}
        else{using var brush=new SolidBrush(color);graphics.FillPath(brush,copy);}
    }
    public Bitmap Render(int size,Color color,float strokeWidth=0)
    {
        if(size is <1 or >2048)throw new ArgumentOutOfRangeException(nameof(size));
        var bitmap=new Bitmap(size,size,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        try{using var g=Graphics.FromImage(bitmap);g.SmoothingMode=SmoothingMode.AntiAlias;Draw(g,new RectangleF(0,0,size,size),color,strokeWidth);return bitmap;}catch{bitmap.Dispose();throw;}
    }
    public void Dispose()=>path.Dispose();
}