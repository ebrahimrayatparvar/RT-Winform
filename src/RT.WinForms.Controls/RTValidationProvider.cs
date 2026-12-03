using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTValidationProvider:Component
{
    private readonly ErrorProvider errors=new();
    private readonly Dictionary<Control,Func<RTValidationIssue?>> rules=new();
    public RTValidationProvider(){}
    public RTValidationProvider(IContainer container){container.Add(this);}
    public void Attach(ContainerControl owner){errors.ContainerControl=owner;}
    public void SetRule(Control control,Func<RTValidationIssue?> rule,bool validateOnLeave=true)
    {
        ArgumentNullException.ThrowIfNull(control);ArgumentNullException.ThrowIfNull(rule);
        rules[control]=rule;if(validateOnLeave)control.Validating+=ControlValidating;
    }
    public void ClearRule(Control control){if(rules.Remove(control))control.Validating-=ControlValidating;errors.SetError(control,"");}
    public bool ValidateAll()
    {
        bool ok=true;foreach(var pair in rules){var issue=pair.Value();errors.SetError(pair.Key,issue?.Message??"");if(issue?.Severity==RTValidationSeverity.Error)ok=false;}return ok;
    }
    private void ControlValidating(object? sender,CancelEventArgs e)
    {
        if(sender is not Control control||!rules.TryGetValue(control,out var rule))return;var issue=rule();errors.SetError(control,issue?.Message??"");if(issue?.Severity==RTValidationSeverity.Error)e.Cancel=true;
    }
    protected override void Dispose(bool disposing){if(disposing){foreach(var c in rules.Keys)c.Validating-=ControlValidating;rules.Clear();errors.Dispose();}base.Dispose(disposing);}
}