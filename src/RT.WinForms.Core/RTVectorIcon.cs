using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
namespace RT.WinForms.Core;

/// <summary>Safe monochrome SVG icon renderer for local application assets. External resources, scripts, CSS and DTDs are not loaded.</summary>
public sealed class RTVectorIcon:IDisposable
{
    private readonly GraphicsPath path=new(FillMode.Winding);
    private readonly RectangleF view;
    private RTVectorIcon(RectangleF view)=>this.view=view;

    public static RTVectorIcon Parse(string svg)
    {
        ArgumentNullException.ThrowIfNull(svg);
        using var reader=XmlReader.Create(new StringReader(svg),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=262144});
        var root=XDocument.Load(reader,LoadOptions.None).Root??throw new FormatException("Missing SVG root.");
        if(root.Name.LocalName!="svg")throw new FormatException("Expected SVG root.");
        var box=Numbers((string?)root.Attribute("viewBox")??"0 0 24 24");
        if(box.Length!=4||box.Any(v=>!float.IsFinite(v))||box[2]<=0||box[3]<=0)throw new FormatException("Invalid viewBox.");
        var icon=new RTVectorIcon(new RectangleF(box[0],box[1],box[2],box[3]));
        try
        {
            var definitions=root.Descendants().Where(e=>e.Attribute("id") is not null).GroupBy(e=>(string)e.Attribute("id")!,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.First(),StringComparer.Ordinal);
            using var identity=new Matrix();AddChildren(icon.path,root,identity,definitions,false);return icon;
        }
        catch{icon.Dispose();throw;}
    }

    private static void AddChildren(GraphicsPath target,XElement parent,Matrix parentTransform,IReadOnlyDictionary<string,XElement> definitions,bool fromReference)
    {
        foreach(var element in parent.Elements())AddElement(target,element,parentTransform,definitions,fromReference);
    }

    private static void AddElement(GraphicsPath target,XElement element,Matrix parentTransform,IReadOnlyDictionary<string,XElement> definitions,bool fromReference)
    {
        string name=element.Name.LocalName;
        if(name is "title" or "desc" or "metadata" or "style" or "linearGradient" or "radialGradient" or "stop" or "clipPath" or "mask" or "filter")return;
        if(name is "defs" or "symbol")
        {
            if(fromReference){using var nested=parentTransform.Clone();using var symbolTransform=ParseTransform((string?)element.Attribute("transform"));nested.Multiply(symbolTransform,MatrixOrder.Append);AddChildren(target,element,nested,definitions,true);}
            return;
        }
        using var transform=parentTransform.Clone();
        if(name=="use")
        {
            float x=ParseLength((string?)element.Attribute("x")),y=ParseLength((string?)element.Attribute("y"));
            if(x!=0||y!=0)transform.Translate(x,y,MatrixOrder.Append);
            using var useTransform=ParseTransform((string?)element.Attribute("transform"));transform.Multiply(useTransform,MatrixOrder.Append);
            string? href=(string?)element.Attribute("href")??(string?)element.Attribute(XName.Get("href","http://www.w3.org/1999/xlink"));
            if(string.IsNullOrWhiteSpace(href)||!href.StartsWith('#'))throw new FormatException("SVG use must reference a local id.");
            string id=href[1..];if(!definitions.TryGetValue(id,out var referenced))throw new FormatException("Unknown SVG reference: "+id);
            AddElement(target,referenced,transform,definitions,true);return;
        }
        using var localTransform=ParseTransform((string?)element.Attribute("transform"));transform.Multiply(localTransform,MatrixOrder.Append);
        if(name is "g" or "svg"){AddChildren(target,element,transform,definitions,fromReference);return;}
        using var local=new GraphicsPath(FillMode.Winding);AddShape(local,element);
        if(local.PointCount>0){local.Transform(transform);target.AddPath(local,false);}
    }

    private static float ParseLength(string? raw)
    {
        if(string.IsNullOrWhiteSpace(raw))return 0;var match=Regex.Match(raw.Trim(),@"^([-+]?(?:\d*\.\d+|\d+\.?\d*)(?:[eE][-+]?\d+)?)(?:px)?$");
        if(!match.Success||!float.TryParse(match.Groups[1].Value,NumberStyles.Float,CultureInfo.InvariantCulture,out var value)||!float.IsFinite(value))throw new FormatException("Unsupported SVG length: "+raw);
        return value;
    }

    private static void AddShape(GraphicsPath path,XElement e)
    {
        float N(string name,float fallback=0)
        {
            var raw=(string?)e.Attribute(name);if(raw is null)return fallback;
            if(!float.TryParse(raw,NumberStyles.Float,CultureInfo.InvariantCulture,out var number)||!float.IsFinite(number))throw new FormatException("Invalid SVG coordinate.");
            return number;
        }
        switch(e.Name.LocalName)
        {
            case "rect":
            {
                float x=N("x"),y=N("y"),w=N("width"),h=N("height");if(w<0||h<0)throw new FormatException("Negative rectangle size.");
                float rx=N("rx"),ry=N("ry");if(rx<=0&&ry<=0){path.AddRectangle(new RectangleF(x,y,w,h));break;}
                if(rx<=0)rx=ry;if(ry<=0)ry=rx;rx=Math.Min(rx,w/2);ry=Math.Min(ry,h/2);AddRoundedRect(path,new RectangleF(x,y,w,h),rx,ry);break;
            }
            case "circle":{float r=N("r");if(r<0)throw new FormatException("Negative circle radius.");path.AddEllipse(N("cx")-r,N("cy")-r,2*r,2*r);break;}
            case "ellipse":{float rx=N("rx"),ry=N("ry");if(rx<0||ry<0)throw new FormatException("Negative ellipse radius.");path.AddEllipse(N("cx")-rx,N("cy")-ry,2*rx,2*ry);break;}
            case "line":path.AddLine(N("x1"),N("y1"),N("x2"),N("y2"));break;
            case "polygon":case "polyline":
            {
                var values=Numbers((string?)e.Attribute("points")??string.Empty);if(values.Length<4||values.Length%2!=0)throw new FormatException("Invalid points.");
                var points=Enumerable.Range(0,values.Length/2).Select(i=>new PointF(values[i*2],values[i*2+1])).ToArray();path.AddLines(points);if(e.Name.LocalName=="polygon")path.CloseFigure();break;
            }
            case "path":AddPath(path,(string?)e.Attribute("d")??string.Empty);break;
            default:throw new NotSupportedException("Unsupported SVG element: "+e.Name.LocalName);
        }
    }

    private static void AddRoundedRect(GraphicsPath path,RectangleF r,float rx,float ry)
    {
        if(r.Width<=0||r.Height<=0)return;float k=.55228475f;
        path.StartFigure();path.AddLine(r.Left+rx,r.Top,r.Right-rx,r.Top);
        path.AddBezier(r.Right-rx,r.Top,r.Right-rx+k*rx,r.Top,r.Right,r.Top+ry-k*ry,r.Right,r.Top+ry);
        path.AddLine(r.Right,r.Top+ry,r.Right,r.Bottom-ry);
        path.AddBezier(r.Right,r.Bottom-ry,r.Right,r.Bottom-ry+k*ry,r.Right-rx+k*rx,r.Bottom,r.Right-rx,r.Bottom);
        path.AddLine(r.Right-rx,r.Bottom,r.Left+rx,r.Bottom);
        path.AddBezier(r.Left+rx,r.Bottom,r.Left+rx-k*rx,r.Bottom,r.Left,r.Bottom-ry+k*ry,r.Left,r.Bottom-ry);
        path.AddLine(r.Left,r.Bottom-ry,r.Left,r.Top+ry);
        path.AddBezier(r.Left,r.Top+ry,r.Left,r.Top+ry-k*ry,r.Left+rx-k*rx,r.Top,r.Left+rx,r.Top);path.CloseFigure();
    }

    private static Matrix ParseTransform(string? text)
    {
        var result=new Matrix();if(string.IsNullOrWhiteSpace(text))return result;
        foreach(Match match in Regex.Matches(text,@"([A-Za-z]+)\s*\(([^)]*)\)"))
        {
            string name=match.Groups[1].Value.ToLowerInvariant();var v=Numbers(match.Groups[2].Value);using var m=new Matrix();
            switch(name)
            {
                case "translate":if(v.Length is <1 or >2)throw new FormatException("Invalid translate.");m.Translate(v[0],v.Length>1?v[1]:0);break;
                case "scale":if(v.Length is <1 or >2)throw new FormatException("Invalid scale.");m.Scale(v[0],v.Length>1?v[1]:v[0]);break;
                case "rotate":
                    if(v.Length==1)m.Rotate(v[0]);else if(v.Length==3)m.RotateAt(v[0],new PointF(v[1],v[2]));else throw new FormatException("Invalid rotate.");break;
                case "matrix":if(v.Length!=6)throw new FormatException("Invalid matrix.");m.Reset();m.Multiply(new Matrix(v[0],v[1],v[2],v[3],v[4],v[5]));break;
                case "skewx":if(v.Length!=1)throw new FormatException("Invalid skewX.");m.Shear((float)Math.Tan(v[0]*Math.PI/180),0);break;
                case "skewy":if(v.Length!=1)throw new FormatException("Invalid skewY.");m.Shear(0,(float)Math.Tan(v[0]*Math.PI/180));break;
                default:throw new NotSupportedException("Unsupported SVG transform: "+name);
            }
            result.Multiply(m,MatrixOrder.Append);
        }
        return result;
    }

    private static float[] Numbers(string text)=>Regex.Matches(text,@"[-+]?(?:\d*\.\d+|\d+\.?\d*)(?:[eE][-+]?\d+)?").Select(m=>{
        if(!float.TryParse(m.Value,NumberStyles.Float,CultureInfo.InvariantCulture,out var v)||!float.IsFinite(v))throw new FormatException("Invalid SVG number.");return v;
    }).ToArray();

    private static void AddPath(GraphicsPath path,string data)
    {
        var tokens=Regex.Matches(data,@"[A-Za-z]|[-+]?(?:\d*\.\d+|\d+\.?\d*)(?:[eE][-+]?\d+)?").Select(m=>m.Value).ToArray();
        int i=0;char cmd=' ';PointF current=default,start=default,lastCubic=default,lastQuad=default;char previous=' ';
        bool HasNumber()=>i<tokens.Length&&!(tokens[i].Length==1&&char.IsLetter(tokens[i][0]));
        float Read(){if(i>=tokens.Length||!float.TryParse(tokens[i++],NumberStyles.Float,CultureInfo.InvariantCulture,out var v)||!float.IsFinite(v))throw new FormatException("Invalid path coordinate.");return v;}
        PointF Point(bool relative){float x=Read(),y=Read();return relative?new(current.X+x,current.Y+y):new(x,y);}
        while(i<tokens.Length)
        {
            if(tokens[i].Length==1&&char.IsLetter(tokens[i][0]))cmd=tokens[i++][0];
            if(cmd==' ')throw new FormatException("Path command expected.");
            bool rel=char.IsLower(cmd);char upper=char.ToUpperInvariant(cmd);
            if(upper=='Z'){path.CloseFigure();current=start;previous=cmd;cmd=' ';continue;}
            if(!HasNumber())throw new FormatException("Path command requires values.");
            do
            {
                PointF p1,p2,end;
                switch(upper)
                {
                    case 'M':current=Point(rel);start=current;path.StartFigure();upper='L';cmd=rel?'l':'L';break;
                    case 'L':end=Point(rel);path.AddLine(current,end);current=end;break;
                    case 'H':{float x=Read();end=new(rel?current.X+x:x,current.Y);path.AddLine(current,end);current=end;break;}
                    case 'V':{float y=Read();end=new(current.X,rel?current.Y+y:y);path.AddLine(current,end);current=end;break;}
                    case 'C':p1=Point(rel);p2=Point(rel);end=Point(rel);path.AddBezier(current,p1,p2,end);lastCubic=p2;current=end;break;
                    case 'S':p1=char.ToUpperInvariant(previous) is 'C' or 'S'?Reflect(lastCubic,current):current;p2=Point(rel);end=Point(rel);path.AddBezier(current,p1,p2,end);lastCubic=p2;current=end;break;
                    case 'Q':p1=Point(rel);end=Point(rel);AddQuadratic(path,current,p1,end);lastQuad=p1;current=end;break;
                    case 'T':p1=char.ToUpperInvariant(previous) is 'Q' or 'T'?Reflect(lastQuad,current):current;end=Point(rel);AddQuadratic(path,current,p1,end);lastQuad=p1;current=end;break;
                    case 'A':
                    {
                        float rx=Read(),ry=Read(),rotation=Read(),large=Read(),sweep=Read();end=Point(rel);
                        AddArc(path,current,end,rx,ry,rotation,large!=0,sweep!=0);current=end;break;
                    }
                    default:throw new NotSupportedException("Unsupported SVG path command: "+cmd);
                }
                previous=cmd;
                if(i>=tokens.Length||tokens[i].Length==1&&char.IsLetter(tokens[i][0]))break;
            }while(true);
        }
    }

    private static PointF Reflect(PointF control,PointF around)=>new(2*around.X-control.X,2*around.Y-control.Y);
    private static void AddQuadratic(GraphicsPath path,PointF start,PointF control,PointF end)=>path.AddBezier(start,
        new(start.X+2*(control.X-start.X)/3,start.Y+2*(control.Y-start.Y)/3),
        new(end.X+2*(control.X-end.X)/3,end.Y+2*(control.Y-end.Y)/3),end);

    private static void AddArc(GraphicsPath path,PointF start,PointF end,float rx,float ry,float rotation,bool largeArc,bool sweep)
    {
        rx=Math.Abs(rx);ry=Math.Abs(ry);if(rx==0||ry==0||start==end){path.AddLine(start,end);return;}
        double phi=rotation*Math.PI/180,cos=Math.Cos(phi),sin=Math.Sin(phi);
        double dx=(start.X-end.X)/2d,dy=(start.Y-end.Y)/2d;
        double xp=cos*dx+sin*dy,yp=-sin*dx+cos*dy;
        double lambda=xp*xp/(rx*rx)+yp*yp/(ry*ry);if(lambda>1){double s=Math.Sqrt(lambda);rx=(float)(rx*s);ry=(float)(ry*s);}
        double rxs=rx*rx,rys=ry*ry,num=Math.Max(0,rxs*rys-rxs*yp*yp-rys*xp*xp),den=rxs*yp*yp+rys*xp*xp;
        double factor=(largeArc==sweep?-1:1)*Math.Sqrt(den==0?0:num/den);
        double cxp=factor*(rx*yp/ry),cyp=factor*(-ry*xp/rx);
        double cx=cos*cxp-sin*cyp+(start.X+end.X)/2d,cy=sin*cxp+cos*cyp+(start.Y+end.Y)/2d;
        double theta=Angle((xp-cxp)/rx,(yp-cyp)/ry,1,0);
        double delta=Angle((xp-cxp)/rx,(yp-cyp)/ry,(-xp-cxp)/rx,(-yp-cyp)/ry);
        if(!sweep&&delta>0)delta-=2*Math.PI;else if(sweep&&delta<0)delta+=2*Math.PI;
        int segments=Math.Max(1,(int)Math.Ceiling(Math.Abs(delta)/(Math.PI/2)));double step=delta/segments;
        PointF p=start;
        for(int s=0;s<segments;s++)
        {
            double a1=theta+s*step,a2=a1+step,k=4d/3d*Math.Tan((a2-a1)/4d);
            var q1=Ellipse(cx,cy,rx,ry,phi,a1);var q2=Ellipse(cx,cy,rx,ry,phi,a2);
            var d1=EllipseDerivative(rx,ry,phi,a1);var d2=EllipseDerivative(rx,ry,phi,a2);
            var c1=new PointF((float)(q1.X+k*d1.X),(float)(q1.Y+k*d1.Y));var c2=new PointF((float)(q2.X-k*d2.X),(float)(q2.Y-k*d2.Y));
            path.AddBezier(p,c1,c2,q2);p=q2;
        }
    }
    private static double Angle(double ux,double uy,double vx,double vy)=>Math.Atan2(ux*vy-uy*vx,ux*vx+uy*vy);
    private static PointF Ellipse(double cx,double cy,double rx,double ry,double phi,double a)=>new((float)(cx+Math.Cos(phi)*rx*Math.Cos(a)-Math.Sin(phi)*ry*Math.Sin(a)),(float)(cy+Math.Sin(phi)*rx*Math.Cos(a)+Math.Cos(phi)*ry*Math.Sin(a)));
    private static PointF EllipseDerivative(double rx,double ry,double phi,double a)=>new((float)(-Math.Cos(phi)*rx*Math.Sin(a)-Math.Sin(phi)*ry*Math.Cos(a)),(float)(-Math.Sin(phi)*rx*Math.Sin(a)+Math.Cos(phi)*ry*Math.Cos(a)));

    public void Draw(Graphics graphics,RectangleF bounds,Color color,float strokeWidth=0)
    {
        ArgumentNullException.ThrowIfNull(graphics);if(bounds.Width<=0||bounds.Height<=0||path.PointCount==0)return;
        float scale=Math.Min(bounds.Width/view.Width,bounds.Height/view.Height);using var copy=(GraphicsPath)path.Clone();
        using var matrix=new Matrix(scale,0,0,scale,bounds.X+(bounds.Width-view.Width*scale)/2-view.X*scale,bounds.Y+(bounds.Height-view.Height*scale)/2-view.Y*scale);copy.Transform(matrix);
        if(strokeWidth>0){using var pen=new Pen(color,strokeWidth*scale){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};graphics.DrawPath(pen,copy);}
        else{using var brush=new SolidBrush(color);graphics.FillPath(brush,copy);}
    }
    public Bitmap Render(int size,Color color,float strokeWidth=0)
    {
        if(size is <1 or >4096)throw new ArgumentOutOfRangeException(nameof(size));var bitmap=new Bitmap(size,size,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        try{using var g=Graphics.FromImage(bitmap);g.SmoothingMode=SmoothingMode.AntiAlias;Draw(g,new RectangleF(0,0,size,size),color,strokeWidth);return bitmap;}catch{bitmap.Dispose();throw;}
    }
    public void Dispose()=>path.Dispose();
}