namespace RT.WinForms.Grid;
public abstract record RTFilterExpression
{
    public abstract bool Evaluate(Func<string,object?> value);
    public Func<T,bool> Compile<T>(IReadOnlyDictionary<string,Func<T,object?>> selectors)=>row=>Evaluate(key=>selectors[key](row));
}
public sealed record RTFilterCondition(RTFilter Filter):RTFilterExpression
{
    public override bool Evaluate(Func<string,object?> value)=>RTGridQuery.Matches(value(Filter.Column),Filter);
}
public sealed record RTFilterGroup(bool MatchAll,IReadOnlyList<RTFilterExpression> Children):RTFilterExpression
{
    public override bool Evaluate(Func<string,object?> value)=>MatchAll?Children.All(c=>c.Evaluate(value)):Children.Any(c=>c.Evaluate(value));
}
public sealed record RTFilterNot(RTFilterExpression Child):RTFilterExpression
{
    public override bool Evaluate(Func<string,object?> value)=>!Child.Evaluate(value);
}