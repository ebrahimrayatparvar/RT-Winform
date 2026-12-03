using System.ComponentModel;
using Microsoft.DotNet.DesignTools.Designers;
using Microsoft.DotNet.DesignTools.Designers.Actions;

namespace RT.WinForms.DesignTools;

internal sealed class RTControlDesigner:ControlDesigner
{
    private DesignerActionListCollection? actions;
    public override DesignerActionListCollection ActionLists=>actions??=new DesignerActionListCollection{new CommonActions(this)};

    protected override void OnPaintAdornments(PaintEventArgs e)
    {
        base.OnPaintAdornments(e);
        if(Control is null||SelectionService?.GetComponentSelected(Control)!=true)return;
        var rect=Control.ClientRectangle;rect.Inflate(-1,-1);if(rect.Width<2||rect.Height<2)return;
        using var pen=new Pen(Color.FromArgb(120,79,70,229)){DashStyle=System.Drawing.Drawing2D.DashStyle.Dash};
        e.Graphics.DrawRectangle(pen,rect);
    }

    private sealed class CommonActions:DesignerActionList
    {
        private readonly RTControlDesigner designer;
        public CommonActions(RTControlDesigner designer):base(designer.Component)=>this.designer=designer;

        public void StandardSize()
        {
            if(Component is not Control control)return;
            var size=TypeDescriptor.GetProperties(control)[nameof(Control.Size)];
            if(size is null)return;
            Size preferred=control switch
            {
                Button=>new Size(140,40),
                DataGridView=>new Size(620,300),
                _ when control.Height<36=>new Size(Math.Max(180,control.Width),36),
                _=>control.Size
            };
            size.SetValue(control,preferred);
        }

        public void ToggleRtl()
        {
            if(Component is not Control control)return;
            var property=TypeDescriptor.GetProperties(control)[nameof(Control.RightToLeft)];
            property?.SetValue(control,control.RightToLeft==RightToLeft.Yes?RightToLeft.No:RightToLeft.Yes);
        }

        public void DockFill()
        {
            if(Component is not Control control)return;
            TypeDescriptor.GetProperties(control)[nameof(Control.Dock)]?.SetValue(control,DockStyle.Fill);
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            var items=new DesignerActionItemCollection
            {
                new DesignerActionHeaderItem("RT WinForms"),
                new DesignerActionMethodItem(this,nameof(StandardSize),"Apply standard size","RT WinForms","Apply the RT recommended design-time size.",true),
                new DesignerActionMethodItem(this,nameof(ToggleRtl),"Toggle RTL","RT WinForms","Toggle RightToLeft on the selected control.",true),
                new DesignerActionMethodItem(this,nameof(DockFill),"Dock Fill","RT WinForms","Dock the selected control to Fill.",true)
            };
            return items;
        }
    }
}