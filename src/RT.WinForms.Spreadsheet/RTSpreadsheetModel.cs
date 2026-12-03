using System.Globalization;
using System.Text.RegularExpressions;

namespace RT.WinForms.Spreadsheet;

public readonly record struct RTCellAddress(int Row,int Column)
{
    public override string ToString()=>ColumnName(Column)+(Row+1).ToString(CultureInfo.InvariantCulture);
    public static string ColumnName(int column)
    {
        if(column<0)throw new ArgumentOutOfRangeException(nameof(column));var s="";
        for(int n=column+1;n>0;n=(n-1)/26)s=(char)('A'+(n-1)%26)+s;
        return s;
    }
    public static bool TryParse(string text,out RTCellAddress address)
    {
        address=default;var m=Regex.Match((text??"").Trim(),@"^([A-Za-z]+)([1-9]d*)$");if(!m.Success)return false;
        int col=0;foreach(char ch in m.Groups[1].Value.ToUpperInvariant()){checked{col=col*26+(ch-'A'+1);}}
        if(!int.TryParse(m.Groups[2].Value,NumberStyles.None,CultureInfo.InvariantCulture,out int row))return false;
        address=new(row-1,col-1);return true;
    }
}

public sealed class RTCircularFormulaException:InvalidOperationException
{
    public RTCircularFormulaException(string message):base(message){}
}

public sealed class RTSpreadsheetModel
{
    private readonly Dictionary<RTCellAddress,object?> values=new();
    private readonly Dictionary<RTCellAddress,string> formulas=new();
    private readonly Dictionary<RTCellAddress,object?> cache=new();

    public event EventHandler? Changed;
    public int UsedRowCount=>values.Keys.Concat(formulas.Keys).Select(x=>x.Row+1).DefaultIfEmpty(0).Max();
    public int UsedColumnCount=>values.Keys.Concat(formulas.Keys).Select(x=>x.Column+1).DefaultIfEmpty(0).Max();

    public void SetValue(RTCellAddress address,object? value)
    {
        Validate(address);formulas.Remove(address);
        if(value is null||value is string s&&s.Length==0)values.Remove(address);else values[address]=value;
        Invalidate();
    }

    public void SetFormula(RTCellAddress address,string? formula)
    {
        Validate(address);string text=(formula??"").Trim();
        if(text.StartsWith("="))text=text[1..].Trim();
        values.Remove(address);
        if(text.Length==0)formulas.Remove(address);else formulas[address]=text;
        Invalidate();
    }

    public string? GetFormula(RTCellAddress address)=>formulas.TryGetValue(address,out var f)?f:null;
    public object? GetRawValue(RTCellAddress address)=>values.TryGetValue(address,out var v)?v:null;
    public object? GetValue(RTCellAddress address)=>Evaluate(address,new HashSet<RTCellAddress>());

    public void Clear(){values.Clear();formulas.Clear();Invalidate();}
    public void Clear(RTCellAddress address){values.Remove(address);formulas.Remove(address);Invalidate();}

    public IEnumerable<(RTCellAddress Address,object? Value,string? Formula)> UsedCells()
    {
        foreach(var address in values.Keys.Concat(formulas.Keys).Distinct().OrderBy(x=>x.Row).ThenBy(x=>x.Column))
            yield return(address,GetValue(address),GetFormula(address));
    }

    public IEnumerable<(RTCellAddress Address,object? RawValue,string? Formula)> StoredCells()
    {
        foreach(var address in values.Keys.Concat(formulas.Keys).Distinct().OrderBy(x=>x.Row).ThenBy(x=>x.Column))
            yield return(address,GetRawValue(address),GetFormula(address));
    }

    private object? Evaluate(RTCellAddress address,HashSet<RTCellAddress> stack)
    {
        if(cache.TryGetValue(address,out var cached))return cached;
        if(!formulas.TryGetValue(address,out var formula))return values.TryGetValue(address,out var value)?value:null;
        if(!stack.Add(address))throw new RTCircularFormulaException("Circular reference detected at "+address+".");
        try{var parser=new FormulaParser(formula,a=>Evaluate(a,stack),Range);var result=parser.Parse();cache[address]=result;return result;}
        finally{stack.Remove(address);}
    }

    private IEnumerable<RTCellAddress> Range(RTCellAddress a,RTCellAddress b)
    {
        int r1=Math.Min(a.Row,b.Row),r2=Math.Max(a.Row,b.Row),c1=Math.Min(a.Column,b.Column),c2=Math.Max(a.Column,b.Column);
        for(int r=r1;r<=r2;r++)for(int c=c1;c<=c2;c++)yield return new(r,c);
    }

    private void Invalidate(){cache.Clear();Changed?.Invoke(this,EventArgs.Empty);}
    private static void Validate(RTCellAddress address){if(address.Row<0||address.Column<0||address.Row>1_048_575||address.Column>16_383)throw new ArgumentOutOfRangeException(nameof(address));}

    private sealed class FormulaParser
    {
        private readonly string text;private readonly Func<RTCellAddress,object?> get;private readonly Func<RTCellAddress,RTCellAddress,IEnumerable<RTCellAddress>> range;private int pos;
        public FormulaParser(string text,Func<RTCellAddress,object?> get,Func<RTCellAddress,RTCellAddress,IEnumerable<RTCellAddress>> range){this.text=text;this.get=get;this.range=range;}
        public object? Parse(){var value=Comparison();Skip();if(pos!=text.Length)throw new FormatException("Unexpected token at "+pos+".");return value;}
        private object? Comparison()
        {
            object? left=Expression();Skip();
            string? op=null;
            foreach(var candidate in new[]{">=","<=","<>","=",">","<"})if(text.AsSpan(pos).StartsWith(candidate,StringComparison.Ordinal)){op=candidate;pos+=candidate.Length;break;}
            if(op is null)return left;object? right=Expression();int cmp=Compare(left,right);
            return op switch{"="=>cmp==0,"<>"=>cmp!=0,">"=>cmp>0,"<"=>cmp<0,">="=>cmp>=0,"<="=>cmp<=0,_=>false};
        }
        private static int Compare(object? a,object? b)
        {
            if(a is null&&b is null)return 0;if(a is null)return -1;if(b is null)return 1;
            if(IsNumeric(a)&&IsNumeric(b))return Number(a).CompareTo(Number(b));
            if(a is DateTime da&&b is DateTime db)return da.CompareTo(db);
            if(a is bool ba&&b is bool bb)return ba.CompareTo(bb);
            return StringComparer.CurrentCultureIgnoreCase.Compare(Convert.ToString(a,CultureInfo.CurrentCulture),Convert.ToString(b,CultureInfo.CurrentCulture));
        }
        private static bool IsNumeric(object v)=>v is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;
        private object? Expression(){object? left=Term();while(true){Skip();if(Take('+'))left=Number(left)+Number(Term());else if(Take('-'))left=Number(left)-Number(Term());else return left;}}
        private object? Term(){object? left=Power();while(true){Skip();if(Take('*'))left=Number(left)*Number(Power());else if(Take('/')){decimal d=Number(Power());if(d==0)throw new DivideByZeroException();left=Number(left)/d;}else return left;}}
        private object? Power(){object? left=Unary();Skip();if(Take('^'))return (decimal)Math.Pow((double)Number(left),(double)Number(Power()));return left;}
        private object? Unary(){Skip();if(Take('+'))return Number(Unary());if(Take('-'))return -Number(Unary());return Primary();}
        private object? Primary()
        {
            Skip();if(Take('(')){var v=Comparison();Expect(')');return v;}
            if(Peek()=='"')return String();
            if(char.IsDigit(Peek())||Peek()=='.')return Numeric();
            string token=Identifier();if(token.Length==0)throw new FormatException("Expected value at "+pos+".");
            Skip();
            if(Take('('))return Function(token);
            if(RTCellAddress.TryParse(token,out var address))return get(address);
            if(token.Equals("TRUE",StringComparison.OrdinalIgnoreCase))return true;if(token.Equals("FALSE",StringComparison.OrdinalIgnoreCase))return false;
            throw new FormatException("Unknown identifier: "+token);
        }
        private object? Function(string name)
        {
            name=name.ToUpperInvariant();
            if(name=="IF"){var condition=Comparison();Expect(',');var yes=Comparison();Expect(',');var no=Comparison();Expect(')');return Boolean(condition)?yes:no;}
            var values=new List<object?>();
            if(!Look(')'))
            {
                while(true)
                {
                    Skip();int save=pos;string first=Identifier();Skip();
                    if(RTCellAddress.TryParse(first,out var a)&&Take(':')){string second=Identifier();if(!RTCellAddress.TryParse(second,out var b))throw new FormatException("Invalid range.");values.AddRange(range(a,b).Select(get));}
                    else{pos=save;values.Add(Comparison());}
                    Skip();if(Take(','))continue;break;
                }
            }
            Expect(')');
            var nums=values.Where(v=>v is not null&&v is not string).Select(Number).ToArray();
            return name switch{
                "SUM"=>nums.Sum(),
                "AVERAGE"=>nums.Length==0?0:nums.Average(),
                "MIN"=>nums.Length==0?0:nums.Min(),
                "MAX"=>nums.Length==0?0:nums.Max(),
                "COUNT"=>nums.Length,
                "ROUND"=>values.Count<2?throw new FormatException("ROUND requires value and digits."):Math.Round(Number(values[0]),(int)Number(values[1])),
                "ABS"=>values.Count!=1?throw new FormatException("ABS requires one value."):Math.Abs(Number(values[0])),
                _=>throw new FormatException("Unknown function: "+name)};
        }
        private decimal Numeric(){int start=pos;while(pos<text.Length&&(char.IsDigit(text[pos])||text[pos]=='.'))pos++;string s=text[start..pos];return decimal.Parse(s,NumberStyles.Number,CultureInfo.InvariantCulture);}
        private string String(){Expect('"');var b=new System.Text.StringBuilder();while(pos<text.Length){char ch=text[pos++];if(ch=='"'){if(pos<text.Length&&text[pos]=='"'){pos++;b.Append('"');continue;}return b.ToString();}b.Append(ch);}throw new FormatException("Unterminated string.");}
        private string Identifier(){Skip();int start=pos;while(pos<text.Length&&(char.IsLetterOrDigit(text[pos])||text[pos]=='_'))pos++;return text[start..pos];}
        private static decimal Number(object? v)=>v switch{null=>0,decimal d=>d,byte x=>x,sbyte x=>x,short x=>x,ushort x=>x,int x=>x,uint x=>x,long x=>x,ulong x=>x,float x=>(decimal)x,double x=>(decimal)x,bool b=>b?1:0,string s when decimal.TryParse(s,NumberStyles.Number,CultureInfo.CurrentCulture,out var d)=>d,_=>Convert.ToDecimal(v,CultureInfo.CurrentCulture)};
        private static bool Boolean(object? v)=>v switch{null=>false,bool b=>b,string s=>!string.IsNullOrWhiteSpace(s),_=>Number(v)!=0};
        private void Skip(){while(pos<text.Length&&char.IsWhiteSpace(text[pos]))pos++;}
        private char Peek(){Skip();return pos<text.Length?text[pos]:' ';}
        private bool Take(char ch){Skip();if(pos<text.Length&&text[pos]==ch){pos++;return true;}return false;}
        private bool Look(char ch){Skip();return pos<text.Length&&text[pos]==ch;}
        private void Expect(char ch){if(!Take(ch))throw new FormatException("Expected '"+ch+"' at "+pos+".");}
    }
}
