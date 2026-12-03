using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public sealed class RTValidationProvider:Component
{
    private readonly ErrorProvider errors=new(){BlinkStyle=ErrorBlinkStyle.NeverBlink};
    private readonly Dictionary<Control,RTValidationIssue> issues=new();
    private ContainerControl? container;
    [DefaultValue(ErrorIconAlignment.MiddleRight)]public ErrorIconAlignment IconAlignment{get;set;}=ErrorIconAlignment.MiddleRight;
    [DefaultValue(3)]public int IconPadding{get;set;}=3;
    public IReadOnlyCollection<RTValidationIssue> Issues=>issues.Values.ToArray();
    public event EventHandler? Changed;

    public void Bind(ContainerControl value)
    {
        container=value??throw new ArgumentNullException(nameof(value));errors.ContainerControl=value;
    }

    public void Clear()
    {
        foreach(var control in issues.Keys.ToArray())SetIssue(control,null);issues.Clear();Changed?.Invoke(this,EventArgs.Empty);
    }

    public void SetIssue(Control control,RTValidationIssue? issue)
    {
        ArgumentNullException.ThrowIfNull(control);
        if(container is null)Bind(control.FindForm()??throw new InvalidOperationException("Bind the validation provider to a ContainerControl first."));
        if(issue is null)
        {
            issues.Remove(control);errors.SetError(control,string.Empty);if(control is RTRoundedTextEdit rounded)rounded.Invalid=false;control.AccessibleDescription=null;Changed?.Invoke(this,EventArgs.Empty);return;
        }
        issues[control]=issue;errors.SetIconAlignment(control,RightToLeft(control)?Mirror(IconAlignment):IconAlignment);errors.SetIconPadding(control,IconPadding);errors.SetError(control,issue.Message);
        if(control is RTRoundedTextEdit edit)edit.Invalid=issue.Severity==RTValidationSeverity.Error;
        control.AccessibleDescription=issue.Message;Changed?.Invoke(this,EventArgs.Empty);
    }

    public void Apply(RTValidationResult result,IReadOnlyDictionary<string,Control> fields)
    {
        ArgumentNullException.ThrowIfNull(result);ArgumentNullException.ThrowIfNull(fields);Clear();
        foreach(var issue in result.Issues)if(fields.TryGetValue(issue.Key,out var control))SetIssue(control,issue);
    }

    private static bool RightToLeft(Control control)=>control.RightToLeft==System.Windows.Forms.RightToLeft.Yes;
    private static ErrorIconAlignment Mirror(ErrorIconAlignment value)=>value switch
    {
        ErrorIconAlignment.TopRight=>ErrorIconAlignment.TopLeft,
        ErrorIconAlignment.MiddleRight=>ErrorIconAlignment.MiddleLeft,
        ErrorIconAlignment.BottomRight=>ErrorIconAlignment.BottomLeft,
        ErrorIconAlignment.TopLeft=>ErrorIconAlignment.TopRight,
        ErrorIconAlignment.MiddleLeft=>ErrorIconAlignment.MiddleRight,
        ErrorIconAlignment.BottomLeft=>ErrorIconAlignment.BottomRight,
        _=>value
    };

    protected override void Dispose(bool disposing){if(disposing)errors.Dispose();base.Dispose(disposing);}
}

public class RTValidationSummary:UserControl
{
    private readonly ListBox list=new(){Dock=DockStyle.Fill,IntegralHeight=false};
    private readonly RTLabel caption=new(){Dock=DockStyle.Top,Height=28,Padding=new Padding(8,0,0,0),TextAlign=ContentAlignment.MiddleLeft};
    private readonly Dictionary<string,Control> fields=new(StringComparer.Ordinal);
    private RTValidationIssue[] issues=Array.Empty<RTValidationIssue>();
    [DefaultValue(true)]public bool AutoHideWhenValid{get;set;}=true;
    public RTValidationSummary(){Height=120;Controls.Add(list);Controls.Add(caption);list.DrawMode=DrawMode.OwnerDrawFixed;list.ItemHeight=24;list.DrawItem+=DrawItem;list.DoubleClick+=(_,_)=>FocusSelected();RTThemeManager.Changed+=ThemeChanged;ApplyTheme();ShowResult(RTValidationResult.Success());}
    public void BindFields(IReadOnlyDictionary<string,Control> values){fields.Clear();foreach(var pair in values)fields[pair.Key]=pair.Value;}
    public void ShowResult(RTValidationResult result)
    {
        issues=result.Issues.ToArray();list.Items.Clear();list.Items.AddRange(issues.Cast<object>().ToArray());
        int errors=issues.Count(x=>x.Severity==RTValidationSeverity.Error),warnings=issues.Count(x=>x.Severity==RTValidationSeverity.Warning);
        caption.Text=issues.Length==0?"No validation issues":$"{errors} errors · {warnings} warnings · {issues.Length-errors-warnings} info";
        Visible=!AutoHideWhenValid||issues.Length>0;Invalidate();
    }
    private void FocusSelected(){if(list.SelectedItem is RTValidationIssue issue&&fields.TryGetValue(issue.Key,out var control)&&control.CanFocus){control.Focus();control.FindForm()?.ScrollControlIntoView(control);}}
    private void DrawItem(object? sender,DrawItemEventArgs e)
    {
        if(e.Index<0||e.Index>=issues.Length)return;var issue=issues[e.Index];var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;Color color=issue.Severity switch{RTValidationSeverity.Error=>p.Danger,RTValidationSeverity.Warning=>p.Warning,_=>p.Info};
        using var bg=new SolidBrush((e.State&DrawItemState.Selected)!=0?RTRenderer.Blend(t.Surface,t.Accent,.16):t.Surface);e.Graphics.FillRectangle(bg,e.Bounds);
        using var dot=new SolidBrush(color);e.Graphics.FillEllipse(dot,e.Bounds.X+8,e.Bounds.Y+8,8,8);
        TextRenderer.DrawText(e.Graphics,issue.Message,Font,new Rectangle(e.Bounds.X+24,e.Bounds.Y,e.Bounds.Width-28,e.Bounds.Height),t.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.Right:TextFormatFlags.Left));
    }
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=list.BackColor=caption.BackColor=t.Surface;ForeColor=list.ForeColor=caption.ForeColor=t.Text;Invalidate();}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}