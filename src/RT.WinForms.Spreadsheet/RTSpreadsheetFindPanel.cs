using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Spreadsheet;

public class RTSpreadsheetFindPanel:UserControl
{
    private readonly RTSearchBox find=new(){Width=210};
    private readonly RTRoundedTextEdit replace=new(){Width=170,PlaceholderText="Replace with"};
    private readonly RTCheckBox formulas=new(){Text="Formulas",AutoSize=true};
    private readonly RTButton previous=new(){Text="‹",Width=42,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton next=new(){Text="›",Width=42,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton replaceAll=new(){Text="Replace all",Width=110,VisualStyle=RTButtonStyle.Outline};
    private readonly RTLabel status=new(){AutoSize=false,Width=100,TextAlign=ContentAlignment.MiddleLeft,Tone=RTLabelTone.Muted};
    private RTSpreadsheetControl? sheet;
    private IReadOnlyList<RTCellAddress> results=Array.Empty<RTCellAddress>();
    private int index=-1;

    public RTSpreadsheetFindPanel()
    {
        Height=44;var flow=new RTFlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Padding=new Padding(4)};
        flow.Controls.AddRange(new Control[]{find,replace,formulas,previous,next,replaceAll,status});Controls.Add(flow);
        find.SearchSubmitted+=(_,_)=>RefreshResults(true);find.TextChanged+=(_,_)=>RefreshResults(false);formulas.CheckedChanged+=(_,_)=>RefreshResults(false);
        previous.Click+=(_,_)=>Move(-1);next.Click+=(_,_)=>Move(1);replaceAll.Click+=(_,_)=>ReplaceAll();
        RTSettings.Changed+=SettingsChanged;UpdateText();
    }

    public void Attach(RTSpreadsheetControl value)
    {
        if(ReferenceEquals(sheet,value))return;Detach();sheet=value??throw new ArgumentNullException(nameof(value));sheet.CellChanged+=SheetChanged;RefreshResults(false);
    }
    public void Detach(){if(sheet is not null)sheet.CellChanged-=SheetChanged;sheet=null;results=Array.Empty<RTCellAddress>();index=-1;UpdateStatus();}
    private void SheetChanged(object? s,EventArgs e)=>RefreshResults(false);

    private void RefreshResults(bool selectFirst)
    {
        if(sheet is null||string.IsNullOrEmpty(find.Text)){results=Array.Empty<RTCellAddress>();index=-1;UpdateStatus();return;}
        try{results=sheet.Model.Find(find.Text,formulas.Checked);index=results.Count==0?-1:selectFirst?0:Math.Clamp(index,0,results.Count-1);if(selectFirst&&index>=0)Select();status.Tone=RTLabelTone.Muted;}
        catch(Exception){results=Array.Empty<RTCellAddress>();index=-1;status.Tone=RTLabelTone.Danger;}
        UpdateStatus();
    }

    private void Move(int delta)
    {
        if(results.Count==0){RefreshResults(true);return;}index=(index+delta)%results.Count;if(index<0)index+=results.Count;Select();UpdateStatus();
    }
    private void Select(){if(sheet is not null&&index>=0&&index<results.Count)sheet.SelectCell(results[index]);}

    private void ReplaceAll()
    {
        if(sheet is null||string.IsNullOrEmpty(find.Text))return;
        int count=sheet.Model.ReplaceAll(find.Text,replace.Text,formulas.Checked);RefreshResults(false);
        status.Text=count.ToString(System.Globalization.CultureInfo.CurrentCulture)+" "+RTLocalization.Text("Spreadsheet.Replaced","replaced");
    }

    private void SettingsChanged(object? sender,EventArgs e)=>UpdateText();
    private void UpdateStatus(){status.Text=results.Count==0?"0":(index+1).ToString(System.Globalization.CultureInfo.CurrentCulture)+" / "+results.Count.ToString(System.Globalization.CultureInfo.CurrentCulture);}
    private void UpdateText(){replace.PlaceholderText=RTLocalization.Text("Spreadsheet.ReplaceWith","Replace with");formulas.Text=RTLocalization.Text("Spreadsheet.Formulas","Formulas");replaceAll.Text=RTLocalization.Text("Spreadsheet.ReplaceAll","Replace all");}

    protected override void Dispose(bool disposing){if(disposing){Detach();RTSettings.Changed-=SettingsChanged;}base.Dispose(disposing);}
}
