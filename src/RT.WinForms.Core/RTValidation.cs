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

public interface IRTAsyncValidator<in T>{Task<RTValidationResult> ValidateAsync(T value,CancellationToken cancellationToken=default);}
public sealed class RTDelegateAsyncValidator<T>:IRTAsyncValidator<T>
{
    private readonly Func<T,CancellationToken,Task<RTValidationResult>> validate;
    public RTDelegateAsyncValidator(Func<T,CancellationToken,Task<RTValidationResult>> validate)=>this.validate=validate??throw new ArgumentNullException(nameof(validate));
    public Task<RTValidationResult> ValidateAsync(T value,CancellationToken cancellationToken=default)=>validate(value,cancellationToken);
}
public static class RTValidationRunner
{
    public static async Task<RTValidationResult> ValidateAsync<T>(T value,IEnumerable<IRTValidator<T>>? validators=null,IEnumerable<IRTAsyncValidator<T>>? asyncValidators=null,CancellationToken cancellationToken=default)
    {
        var result=new RTValidationResult();
        if(validators is not null)foreach(var validator in validators)Merge(result,validator.Validate(value));
        if(asyncValidators is not null)foreach(var validator in asyncValidators){cancellationToken.ThrowIfCancellationRequested();Merge(result,await validator.ValidateAsync(value,cancellationToken).ConfigureAwait(false));}
        return result;
    }
    private static void Merge(RTValidationResult target,RTValidationResult source){foreach(var issue in source.Issues)target.Add(issue.Key,issue.Message,issue.Severity);}
}
