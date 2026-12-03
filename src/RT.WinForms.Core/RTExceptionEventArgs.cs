namespace RT.WinForms.Core;

public sealed class RTExceptionEventArgs:EventArgs
{
    public Exception Exception{get;}
    public string Message=>Exception.Message;
    public RTExceptionEventArgs(Exception exception)=>Exception=exception??throw new ArgumentNullException(nameof(exception));
}
