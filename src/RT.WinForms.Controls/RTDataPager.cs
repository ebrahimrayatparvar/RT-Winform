using System.ComponentModel;
using RT.WinForms.Core;

namespace RT.WinForms.Controls;

public sealed class RTPageChangedEventArgs:EventArgs
{
    public int PageIndex{get;}public int PageSize{get;}
    public RTPageChangedEventArgs(int pageIndex,int pageSize){PageIndex=pageIndex;PageSize=pageSize;}
}

public class RTDataPager:UserControl
{
    private readonly RTButton first=new(){Text="|‹",Width=42,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton previous=new(){Text="‹",Width=42,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton next=new(){Text="›",Width=42,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton last=new(){Text="›|",Width=42,VisualStyle=RTButtonStyle.Outline};
    private readonly RTNumericEdit page=new(){Width=70,Minimum=1,Maximum=1,DecimalPlaces=0};
    private readonly RTComboBox size=new(){Width=82,DropDownStyle=ComboBoxStyle.DropDownList};
    private readonly RTLabel status=new(){AutoSize=true,Margin=new Padding(10,9,4,0)};
    private int pageIndex,pageSize=50,totalCount;
    private bool syncing;

    [DefaultValue(0)]public int PageIndex{get=>pageIndex;set=>SetPage(value,pageSize,true);}
    [DefaultValue(50)]public int PageSize{get=>pageSize;set{if(value<1)throw new ArgumentOutOfRangeException(nameof(value));SetPage(0,value,true);}}
    [DefaultValue(0)]public int TotalCount{get=>totalCount;set{if(value<0)throw new ArgumentOutOfRangeException(nameof(value));totalCount=value;SetPage(Math.Min(pageIndex,Math.Max(0,PageCount-1)),pageSize,false);}}
    [Browsable(false)]public int PageCount=>totalCount==0?0:(totalCount+pageSize-1)/pageSize;
    [Browsable(false)]public int Offset=>pageIndex*pageSize;
    public event EventHandler<RTPageChangedEventArgs>? PageChanged;

    public RTDataPager()
    {
        Height=44;var flow=new RTFlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Padding=new Padding(3)};
        flow.Controls.AddRange(new Control[]{first,previous,page,next,last,size,status});Controls.Add(flow);
        size.Items.AddRange(new object[]{10,25,50,100,250,500});size.SelectedItem=50;
        first.Click+=(_,_)=>SetPage(0,pageSize,true);previous.Click+=(_,_)=>SetPage(pageIndex-1,pageSize,true);next.Click+=(_,_)=>SetPage(pageIndex+1,pageSize,true);last.Click+=(_,_)=>SetPage(Math.Max(0,PageCount-1),pageSize,true);
        page.ValueChanged+=(_,_)=>{if(!syncing)SetPage((int)page.Value-1,pageSize,true);};
        size.SelectedIndexChanged+=(_,_)=>{if(!syncing&&size.SelectedItem is int value)SetPage(0,value,true);};
        RTThemeManager.Changed+=ThemeChanged;UpdateUi();
    }

    public void SetState(int total,int index=0,int sizeValue=50)
    {
        if(total<0||sizeValue<1)throw new ArgumentOutOfRangeException();totalCount=total;SetPage(index,sizeValue,false);
    }

    private void SetPage(int index,int sizeValue,bool notify)
    {
        int normalizedSize=Math.Max(1,sizeValue);bool sizeChanged=normalizedSize!=pageSize;pageSize=normalizedSize;
        int pages=totalCount==0?0:(totalCount+pageSize-1)/pageSize;
        int nextIndex=pages==0?0:Math.Clamp(index,0,pages-1);bool changed=nextIndex!=pageIndex||sizeChanged;
        pageIndex=nextIndex;UpdateUi();
        if(notify&&(changed||pages>0))PageChanged?.Invoke(this,new(pageIndex,pageSize));
    }

    private void UpdateUi()
    {
        syncing=true;
        try
        {
            int pages=PageCount;page.Maximum=Math.Max(1,pages);page.Value=Math.Clamp(pageIndex+1,1,Math.Max(1,pages));
            if(!size.Items.Contains(pageSize))size.Items.Add(pageSize);size.SelectedItem=pageSize;
            first.Enabled=previous.Enabled=pages>0&&pageIndex>0;next.Enabled=last.Enabled=pages>0&&pageIndex<pages-1;page.Enabled=pages>0;
            int from=totalCount==0?0:pageIndex*pageSize+1,to=Math.Min(totalCount,(pageIndex+1)*pageSize);
            status.Text=$"{from:N0}–{to:N0} / {totalCount:N0}";
        }
        finally{syncing=false;}
    }

    private void ThemeChanged(object? s,EventArgs e)=>Invalidate(true);
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}
