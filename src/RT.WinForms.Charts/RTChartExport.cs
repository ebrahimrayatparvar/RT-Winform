using System.Drawing.Imaging;
namespace RT.WinForms.Charts;
public static class RTChartExport
{
    public static Bitmap Render(Control chart,float scale=1f)
    {
        ArgumentNullException.ThrowIfNull(chart);if(!float.IsFinite(scale)||scale<=0||scale>8)throw new ArgumentOutOfRangeException(nameof(scale));
        int width=Math.Max(1,(int)Math.Ceiling(chart.Width*scale)),height=Math.Max(1,(int)Math.Ceiling(chart.Height*scale));
        var bitmap=new Bitmap(width,height,PixelFormat.Format32bppPArgb);
        try
        {
            using var g=Graphics.FromImage(bitmap);
            g.Clear(chart.BackColor);
            if(Math.Abs(scale-1f)<.001f)chart.DrawToBitmap(bitmap,new Rectangle(0,0,width,height));
            else
            {
                using var native=new Bitmap(Math.Max(1,chart.Width),Math.Max(1,chart.Height),PixelFormat.Format32bppPArgb);
                chart.DrawToBitmap(native,new Rectangle(Point.Empty,native.Size));
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(native,new Rectangle(0,0,width,height));
            }
            return bitmap;
        }
        catch{bitmap.Dispose();throw;}
    }
    public static void WritePng(Stream output,Control chart,float scale=1f){ArgumentNullException.ThrowIfNull(output);using var bitmap=Render(chart,scale);bitmap.Save(output,ImageFormat.Png);}
    public static void WriteJpeg(Stream output,Control chart,long quality=90,float scale=1f)
    {
        ArgumentNullException.ThrowIfNull(output);if(quality is <1 or >100)throw new ArgumentOutOfRangeException(nameof(quality));using var bitmap=Render(chart,scale);
        var encoder=ImageCodecInfo.GetImageEncoders().First(x=>x.FormatID==ImageFormat.Jpeg.Guid);using var parameters=new EncoderParameters(1);parameters.Param[0]=new EncoderParameter(Encoder.Quality,quality);bitmap.Save(output,encoder,parameters);
    }
    public static void CopyToClipboard(Control chart,float scale=1f){using var bitmap=Render(chart,scale);Clipboard.SetImage(new Bitmap(bitmap));}
}

public class RTChartToolBar:ToolStrip
{
    private Control? chart;
    public RTChartToolBar()
    {
        GripStyle=ToolStripGripStyle.Hidden;
        Items.Add("Reset zoom",null,(_,_)=>ResetZoom());
        Items.Add("Copy",null,(_,_)=>{if(chart is not null)RTChartExport.CopyToClipboard(chart);});
        Items.Add("Save PNG",null,(_,_)=>SavePng());
        Items.Add("Save JPEG",null,(_,_)=>SaveJpeg());
    }
    public void Attach(Control value)
    {
        if(value is not RTChartControl and not RTXYChartControl)throw new ArgumentException("Only RT chart controls are supported.",nameof(value));
        chart=value;
    }
    private void ResetZoom(){if(chart is RTChartControl c)c.ResetZoom();else if(chart is RTXYChartControl xy)xy.ResetZoom();}
    private void SaveJpeg()
    {
        if(chart is null)return;using var dialog=new SaveFileDialog{Filter="JPEG image (*.jpg)|*.jpg",DefaultExt="jpg",AddExtension=true,OverwritePrompt=true};
        if(dialog.ShowDialog(FindForm())!=DialogResult.OK)return;using var stream=File.Create(dialog.FileName);RTChartExport.WriteJpeg(stream,chart,90,2f);
    }
    private void SavePng()
    {
        if(chart is null)return;using var dialog=new SaveFileDialog{Filter="PNG image (*.png)|*.png",DefaultExt="png",AddExtension=true,OverwritePrompt=true};
        if(dialog.ShowDialog(FindForm())!=DialogResult.OK)return;using var stream=File.Create(dialog.FileName);RTChartExport.WritePng(stream,chart,2f);
    }
}