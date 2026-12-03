namespace RT.WinForms.Core;
public sealed record RTValidationIssue(string Key,string Message,RTValidationSeverity Severity=RTValidationSeverity.Error);
public enum RTValidationSeverity{Info,Warning,Error}
public sealed class RTValidationResult
{
    private readonly List<RTValidationIssue> issues=new();
    public IReadOnlyList<RTValidationIssue> Issues=>issues;
    public bool IsValid=>issues.All(x=>x.Severity!=RTValidationSeverity.Error);
    public RTValidationResult Add(string key,string message,RTValidationSeverity severity=RTValidationSeverity.Error){issues.Add(new(key,message,severity));return this;}
    public static RTValidationResult Success()=>new();
}
public interface IRTValidator<in T>{RTValidationResult Validate(T value);}
public sealed class RTDelegateValidator<T>:IRTValidator<T>
{
    private readonly Func<T,RTValidationResult> validate;
    public RTDelegateValidator(Func<T,RTValidationResult> validate)=>this.validate=validate??throw new ArgumentNullException(nameof(validate));
    public RTValidationResult Validate(T value)=>validate(value);
}
