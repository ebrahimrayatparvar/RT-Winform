using System.ComponentModel;
namespace RT.WinForms.Controls;
public class RTImageEdit:UserControl
{
    private readonly RTPictureBox preview=new(){Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom};
    private readonly RTButton browse=new(){Dock=DockStyle.Bottom,Text="Select image"};
    public RTImageEdit(){Size=new Size(220,180);Controls.Add(preview);Controls.Add(browse);browse.Click+=(_,_)=>{using var f=new OpenFileDialog{Filter="Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif"};if(f.ShowDialog(this)==DialogResult.OK){using var image=Image.FromFile(f.FileName);SetImage(image);}};}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public Image? GetImage()=>preview.Image is null?null:new Bitmap(preview.Image);
    public event EventHandler? ImageChanged;
    public void SetImage(Image? value){var copy=value is null?null:new Bitmap(value);var old=preview.Image;preview.Image=copy;old?.Dispose();ImageChanged?.Invoke(this,EventArgs.Empty);}
    protected override void Dispose(bool disposing){if(disposing){var old=preview.Image;preview.Image=null;old?.Dispose();}base.Dispose(disposing);}
}