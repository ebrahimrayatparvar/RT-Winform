using System.Globalization;
using System.Text.RegularExpressions;
using RT.WinForms.Core;

namespace RT.WinForms.Spreadsheet;

public enum RTSpreadsheetValidationKind{Any,WholeNumber,Decimal,Date,Time,TextLength,List}
public sealed record RTSpreadsheetValidation(
    RTSpreadsheetValidationKind Kind=RTSpreadsheetValidationKind.Any,
    decimal? Minimum=null,
    decimal? Maximum=null,
    DateTime? MinimumDate=null,
    DateTime? MaximumDate=null,
    IReadOnlyList<string>? AllowedValues=null,
    bool AllowBlank=true,
    string? ErrorMessage=null);

public sealed class RTSpreadsheetValidationException:ArgumentException
{
    public RTCellAddress Address{get;}
    public RTSpreadsheetValidation Rule{get;}
    public RTSpreadsheetValidationException(RTCellAddress address,RTSpreadsheetValidation rule,string message):base(message){Address=address;Rule=rule;}
}

public sealed record RTSpreadsheetCellStyle(
    int? ForeColorArgb=null,
    int? BackColorArgb=null,
    bool Bold=false,
    bool Italic=false,
    bool Underline=false,
    DataGridViewContentAlignment Alignment=DataGridViewContentAlignment.NotSet,
    bool Wrap=false,
    string? NumberFormat=null,
    bool Locked=true);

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
        address=default;var m=Regex.Match((text??"").Trim(),@"^([A-Za-z]+)([1-9]\d*)$");if(!m.Success)return false;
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
    private readonly Dictionary<RTCellAddress,RTSpreadsheetCellStyle> styles=new();
    private readonly Dictionary<RTCellAddress,RTSpreadsheetValidation> validations=new();
    private readonly Dictionary<string,RTCellRange> namedRanges=new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<RTCellAddress,string> notes=new();
    private readonly Dictionary<RTCellAddress,string> hyperlinks=new();
    private readonly Stack<CellChange[]> undo=new();
    private readonly Stack<CellChange[]> redo=new();
    private List<CellChange>? batch;
    private bool applyingHistory;
    private sealed record CellState(object? Value,string? Formula,RTSpreadsheetCellStyle? Style);
    private sealed record CellChange(RTCellAddress Address,CellState Before,CellState After);

    public event EventHandler? Changed;
    public Func<string,RTCellAddress,object?>? ExternalCellResolver{get;set;}
    public Func<string,RTCellRange,IEnumerable<object?>>? ExternalRangeResolver{get;set;}
    public event EventHandler? HistoryChanged;
    public bool CanUndo=>undo.Count>0;
    public bool CanRedo=>redo.Count>0;
    public void Recalculate(){cache.Clear();Changed?.Invoke(this,EventArgs.Empty);}
    public IReadOnlyDictionary<string,RTCellRange> NamedRanges=>new Dictionary<string,RTCellRange>(namedRanges,StringComparer.OrdinalIgnoreCase);
    public int UsedRowCount=>values.Keys.Concat(formulas.Keys).Concat(styles.Keys).Concat(validations.Keys).Concat(notes.Keys).Concat(hyperlinks.Keys).Select(x=>x.Row+1).DefaultIfEmpty(0).Max();
    public int UsedColumnCount=>values.Keys.Concat(formulas.Keys).Concat(styles.Keys).Concat(validations.Keys).Concat(notes.Keys).Concat(hyperlinks.Keys).Select(x=>x.Column+1).DefaultIfEmpty(0).Max();

    public void SetValue(RTCellAddress address,object? value)
    {
        Validate(address);object? normalized=value is string s&&s.Length==0?null:value;if(!TryValidate(address,normalized,out var validationError))throw new RTSpreadsheetValidationException(address,validations[address],validationError!);var before=State(address);var after=new CellState(normalized,null,GetStyle(address));ApplyChange(new CellChange(address,before,after),true);
    }

    public void SetFormula(RTCellAddress address,string? formula)
    {
        Validate(address);string text=(formula??"").Trim();if(text.StartsWith("="))text=text[1..].Trim();
        var before=State(address);var after=new CellState(null,text.Length==0?null:text,GetStyle(address));ApplyChange(new CellChange(address,before,after),true);
    }

    public string? GetFormula(RTCellAddress address)=>formulas.TryGetValue(address,out var f)?f:null;
    public string? GetNote(RTCellAddress address)=>notes.TryGetValue(address,out var value)?value:null;
    public string? GetHyperlink(RTCellAddress address)=>hyperlinks.TryGetValue(address,out var value)?value:null;
    public void SetNote(RTCellAddress address,string? note){Validate(address);string value=(note??"").Trim();if(value.Length==0)notes.Remove(address);else notes[address]=value;Changed?.Invoke(this,EventArgs.Empty);}
    public void SetHyperlink(RTCellAddress address,string? hyperlink){Validate(address);string value=(hyperlink??"").Trim();if(value.Length==0)hyperlinks.Remove(address);else hyperlinks[address]=value;Changed?.Invoke(this,EventArgs.Empty);}
    public void DefineName(string name,RTCellRange range)
    {
        name=(name??"").Trim();if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"^[A-Za-z_][A-Za-z0-9_]*$")||RTFormulaReferences.TryParse(name,out _))throw new ArgumentException("Invalid or cell-like range name.",nameof(name));
        Validate(range.Start);Validate(range.End);namedRanges[name]=range;cache.Clear();Changed?.Invoke(this,EventArgs.Empty);
    }
    public bool RemoveName(string name){bool removed=namedRanges.Remove(name);if(removed){cache.Clear();Changed?.Invoke(this,EventArgs.Empty);}return removed;}
    public void RenameExternalSheetReferences(string oldName,string newName)
    {
        bool changed=false;foreach(var key in formulas.Keys.ToArray()){string next=RTFormulaReferences.RenameSheet(formulas[key],oldName,newName);if(next!=formulas[key]){formulas[key]=next;changed=true;}}
        if(changed){cache.Clear();Changed?.Invoke(this,EventArgs.Empty);}
    }
    public void RemoveExternalSheetReferences(string name)
    {
        bool changed=false;foreach(var key in formulas.Keys.ToArray()){string next=RTFormulaReferences.RemoveSheet(formulas[key],name);if(next!=formulas[key]){formulas[key]=next;changed=true;}}
        if(changed){cache.Clear();Changed?.Invoke(this,EventArgs.Empty);}
    }
    public bool TryGetName(string name,out RTCellRange range)=>namedRanges.TryGetValue(name,out range);
    public RTSpreadsheetCellStyle? GetStyle(RTCellAddress address)=>styles.TryGetValue(address,out var style)?style:null;
    public RTSpreadsheetValidation? GetValidation(RTCellAddress address)=>validations.TryGetValue(address,out var validation)?validation:null;
    public void SetValidation(RTCellAddress address,RTSpreadsheetValidation? validation){Validate(address);if(validation is null||validation.Kind==RTSpreadsheetValidationKind.Any)validations.Remove(address);else validations[address]=validation;Changed?.Invoke(this,EventArgs.Empty);}
    public bool TryValidate(RTCellAddress address,object? value,out string? error)
    {
        error=null;if(!validations.TryGetValue(address,out var rule)||rule.Kind==RTSpreadsheetValidationKind.Any)return true;
        if(value is null||value is string blank&&string.IsNullOrWhiteSpace(blank)){if(rule.AllowBlank)return true;error=rule.ErrorMessage??"A value is required.";return false;}
        bool valid;
        try
        {
            valid=rule.Kind switch{
                RTSpreadsheetValidationKind.WholeNumber=>Whole(value,rule),
                RTSpreadsheetValidationKind.Decimal=>Numeric(value,rule),
                RTSpreadsheetValidationKind.Date=>Date(value,rule),
                RTSpreadsheetValidationKind.Time=>Time(value,rule),
                RTSpreadsheetValidationKind.TextLength=>Length(value,rule),
                RTSpreadsheetValidationKind.List=>rule.AllowedValues?.Any(x=>string.Equals(x,Convert.ToString(value,CultureInfo.CurrentCulture),StringComparison.CurrentCultureIgnoreCase))==true,
                _=>true};
        }
        catch{valid=false;}
        if(!valid)error=rule.ErrorMessage??"The value does not satisfy the cell validation rule.";return valid;
    }
    public void SetStyle(RTCellAddress address,RTSpreadsheetCellStyle? style)
    {
        Validate(address);var before=State(address);var after=before with{Style=style};ApplyChange(new CellChange(address,before,after),true);
    }
    public void ClearStyle(RTCellAddress address)=>SetStyle(address,null);
    public object? GetRawValue(RTCellAddress address)=>values.TryGetValue(address,out var v)?v:null;
    public object? GetValue(RTCellAddress address)=>Evaluate(address,new HashSet<RTCellAddress>());

    public void Clear()
    {
        using(BeginBatch())foreach(var address in values.Keys.Concat(formulas.Keys).Distinct().ToArray())Clear(address);
    }
    public void Clear(RTCellAddress address){Validate(address);var before=State(address);ApplyChange(new CellChange(address,before,new CellState(null,null,before.Style)),true);}

    public IDisposable BeginBatch()
    {
        if(batch is not null)return new NestedBatch();
        batch=new List<CellChange>();return new BatchScope(this);
    }

    public void AcceptChanges(){undo.Clear();redo.Clear();batch=null;HistoryChanged?.Invoke(this,EventArgs.Empty);}

    public void SortRows(RTCellRange range,int keyColumn,bool descending=false,bool hasHeader=true)
    {
        Validate(range.Start);Validate(range.End);if(keyColumn<range.FirstColumn||keyColumn>range.LastColumn)throw new ArgumentOutOfRangeException(nameof(keyColumn));
        int first=range.FirstRow+(hasHeader?1:0),last=range.LastRow;if(first>=last)return;
        var rows=Enumerable.Range(first,last-first+1).Select(row=>new{Row=row,Key=GetValue(new(row,keyColumn))}).ToList();
        rows.Sort((x,y)=>{int cmp=CompareSort(x.Key,y.Key);return descending?-cmp:cmp;});
        var snapshots=new Dictionary<(int Row,int Col),(object? Value,string? Formula,RTSpreadsheetCellStyle? Style,RTSpreadsheetValidation? Validation,string? Note,string? Hyperlink)>();
        for(int r=first;r<=last;r++)for(int col=range.FirstColumn;col<=range.LastColumn;col++)
        {
            var a=new RTCellAddress(r,col);snapshots[(r,col)]=(GetRawValue(a),GetFormula(a),GetStyle(a),GetValidation(a),GetNote(a),GetHyperlink(a));
            values.Remove(a);formulas.Remove(a);styles.Remove(a);validations.Remove(a);notes.Remove(a);hyperlinks.Remove(a);
        }
        for(int target=first;target<=last;target++)
        {
            int source=rows[target-first].Row;int delta=target-source;
            for(int col=range.FirstColumn;col<=range.LastColumn;col++)
            {
                var snapshot=snapshots[(source,col)];var address=new RTCellAddress(target,col);
                if(snapshot.Formula is not null)formulas[address]=RTFormulaReferences.TranslateRelative(snapshot.Formula,delta,0);
                else if(snapshot.Value is not null)values[address]=snapshot.Value;
                if(snapshot.Style is not null)styles[address]=snapshot.Style;if(snapshot.Validation is not null)validations[address]=snapshot.Validation;if(snapshot.Note is not null)notes[address]=snapshot.Note;if(snapshot.Hyperlink is not null)hyperlinks[address]=snapshot.Hyperlink;
            }
        }
        AcceptChanges();Invalidate(false);
    }

    private static int CompareSort(object? a,object? b)
    {
        if(a is null&&b is null)return 0;if(a is null)return 1;if(b is null)return -1;
        if(a is DateTime da&&b is DateTime db)return da.CompareTo(db);if(a is DateOnly doa&&b is DateOnly dob)return doa.CompareTo(dob);
        if(a is bool ba&&b is bool bb)return ba.CompareTo(bb);
        if(IsSortNumber(a)&&IsSortNumber(b))return Convert.ToDecimal(a,CultureInfo.CurrentCulture).CompareTo(Convert.ToDecimal(b,CultureInfo.CurrentCulture));
        return StringComparer.CurrentCultureIgnoreCase.Compare(Convert.ToString(a,CultureInfo.CurrentCulture),Convert.ToString(b,CultureInfo.CurrentCulture));
    }
    private static bool IsSortNumber(object value)=>value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;

    public void InsertRows(int index,int count=1)
    {
        if(index<0||count<1)throw new ArgumentOutOfRangeException();RemapStructure(a=>a.Row>=index?new RTCellAddress(checked(a.Row+count),a.Column):a,
            f=>ShiftFormulaRows(f,index,count,false),a=>true);
    }
    public void DeleteRows(int index,int count=1)
    {
        if(index<0||count<1)throw new ArgumentOutOfRangeException();int end=checked(index+count);
        RemapStructure(a=>a.Row>=end?new RTCellAddress(a.Row-count,a.Column):a,
            f=>ShiftFormulaRows(f,index,count,true),a=>a.Row<index||a.Row>=end);
    }
    public void InsertColumns(int index,int count=1)
    {
        if(index<0||count<1)throw new ArgumentOutOfRangeException();RemapStructure(a=>a.Column>=index?new RTCellAddress(a.Row,checked(a.Column+count)):a,
            f=>ShiftFormulaColumns(f,index,count,false),a=>true);
    }
    public void DeleteColumns(int index,int count=1)
    {
        if(index<0||count<1)throw new ArgumentOutOfRangeException();int end=checked(index+count);
        RemapStructure(a=>a.Column>=end?new RTCellAddress(a.Row,a.Column-count):a,
            f=>ShiftFormulaColumns(f,index,count,true),a=>a.Column<index||a.Column>=end);
    }

    private void RemapStructure(Func<RTCellAddress,RTCellAddress> map,Func<string,string> formulaMap,Func<RTCellAddress,bool> keep)
    {
        var newValues=new Dictionary<RTCellAddress,object?>();foreach(var pair in values)if(keep(pair.Key))newValues[map(pair.Key)]=pair.Value;
        var newFormulas=new Dictionary<RTCellAddress,string>();foreach(var pair in formulas)if(keep(pair.Key))newFormulas[map(pair.Key)]=formulaMap(pair.Value);
        var newStyles=new Dictionary<RTCellAddress,RTSpreadsheetCellStyle>();foreach(var pair in styles)if(keep(pair.Key))newStyles[map(pair.Key)]=pair.Value;
        var newValidations=new Dictionary<RTCellAddress,RTSpreadsheetValidation>();foreach(var pair in validations)if(keep(pair.Key))newValidations[map(pair.Key)]=pair.Value;
        var newNotes=new Dictionary<RTCellAddress,string>();foreach(var pair in notes)if(keep(pair.Key))newNotes[map(pair.Key)]=pair.Value;
        var newLinks=new Dictionary<RTCellAddress,string>();foreach(var pair in hyperlinks)if(keep(pair.Key))newLinks[map(pair.Key)]=pair.Value;
        var newNames=new Dictionary<string,RTCellRange>(StringComparer.OrdinalIgnoreCase);
        foreach(var pair in namedRanges)
        {
            bool keepStart=keep(pair.Value.Start),keepEnd=keep(pair.Value.End);
            if(!keepStart&&!keepEnd)continue;
            RTCellAddress start=keepStart?map(pair.Value.Start):map(pair.Value.End);
            RTCellAddress end=keepEnd?map(pair.Value.End):start;
            newNames[pair.Key]=new RTCellRange(start,end);
        }
        values.Clear();foreach(var pair in newValues)values[pair.Key]=pair.Value;
        formulas.Clear();foreach(var pair in newFormulas)formulas[pair.Key]=pair.Value;
        styles.Clear();foreach(var pair in newStyles)styles[pair.Key]=pair.Value;
        validations.Clear();foreach(var pair in newValidations)validations[pair.Key]=pair.Value;
        notes.Clear();foreach(var pair in newNotes)notes[pair.Key]=pair.Value;
        hyperlinks.Clear();foreach(var pair in newLinks)hyperlinks[pair.Key]=pair.Value;
        namedRanges.Clear();foreach(var pair in newNames)namedRanges[pair.Key]=pair.Value;
        AcceptChanges();Invalidate(false);
    }

    private static string ShiftFormulaRows(string formula,int index,int count,bool deleting)=>RTFormulaReferences.ShiftRows(formula,index,count,deleting);
    private static string ShiftFormulaColumns(string formula,int index,int count,bool deleting)=>RTFormulaReferences.ShiftColumns(formula,index,count,deleting);

    public bool Undo()
    {
        if(undo.Count==0)return false;var changes=undo.Pop();applyingHistory=true;
        try{for(int i=changes.Length-1;i>=0;i--)ApplyState(changes[i].Address,changes[i].Before);}
        finally{applyingHistory=false;}redo.Push(changes);Invalidate(false);HistoryChanged?.Invoke(this,EventArgs.Empty);return true;
    }

    public bool Redo()
    {
        if(redo.Count==0)return false;var changes=redo.Pop();applyingHistory=true;
        try{foreach(var change in changes)ApplyState(change.Address,change.After);}
        finally{applyingHistory=false;}undo.Push(changes);Invalidate(false);HistoryChanged?.Invoke(this,EventArgs.Empty);return true;
    }

    public IEnumerable<(RTCellAddress Address,object? Value,string? Formula)> UsedCells()
    {
        foreach(var address in values.Keys.Concat(formulas.Keys).Concat(styles.Keys).Concat(validations.Keys).Distinct().OrderBy(x=>x.Row).ThenBy(x=>x.Column))
            yield return(address,GetValue(address),GetFormula(address));
    }

    public IEnumerable<(RTCellAddress Address,object? RawValue,string? Formula)> StoredCells()
    {
        foreach(var address in values.Keys.Concat(formulas.Keys).Concat(styles.Keys).Concat(validations.Keys).Distinct().OrderBy(x=>x.Row).ThenBy(x=>x.Column))
            yield return(address,GetRawValue(address),GetFormula(address));
    }

    private object? Evaluate(RTCellAddress address,HashSet<RTCellAddress> stack)
    {
        if(cache.TryGetValue(address,out var cached))return cached;
        if(!formulas.TryGetValue(address,out var formula))return values.TryGetValue(address,out var value)?value:null;
        if(!stack.Add(address))throw new RTCircularFormulaException("Circular reference detected at "+address+".");
        try{var parser=new FormulaParser(formula,a=>Evaluate(a,stack),Range,ResolveName,ExternalCellResolver,ExternalRangeResolver);var result=parser.Parse();cache[address]=result;return result;}
        finally{stack.Remove(address);}
    }

    private IEnumerable<RTCellAddress>? ResolveName(string name)
    {
        if(!namedRanges.TryGetValue(name,out var r))return null;return Range(r.Start,r.End);
    }

    private IEnumerable<RTCellAddress> Range(RTCellAddress a,RTCellAddress b)
    {
        int r1=Math.Min(a.Row,b.Row),r2=Math.Max(a.Row,b.Row),c1=Math.Min(a.Column,b.Column),c2=Math.Max(a.Column,b.Column);
        for(int r=r1;r<=r2;r++)for(int c=c1;c<=c2;c++)yield return new(r,c);
    }

    public IReadOnlyList<RTCellAddress> Find(string text,bool searchFormulas=false,StringComparison comparison=StringComparison.CurrentCultureIgnoreCase)
    {
        if(string.IsNullOrEmpty(text))return Array.Empty<RTCellAddress>();
        return values.Keys.Concat(formulas.Keys).Distinct().Where(address=>{
            string candidate;
            if(searchFormulas)candidate=GetFormula(address)??"";
            else{try{candidate=Convert.ToString(GetValue(address),CultureInfo.CurrentCulture)??"";}catch{candidate=GetFormula(address) is string f?"="+f:"#ERR!";}}
            return candidate.Contains(text,comparison);
        }).OrderBy(x=>x.Row).ThenBy(x=>x.Column).ToArray();
    }

    public int ReplaceAll(string find,string replace,bool formulas=false,StringComparison comparison=StringComparison.CurrentCultureIgnoreCase)
    {
        if(string.IsNullOrEmpty(find))return 0;int count=0;using(BeginBatch())
        {
            foreach(var address in values.Keys.Concat(formulas.Keys).Distinct().ToArray())
            {
                if(formulas&&GetFormula(address) is string formula&&formula.Contains(find,comparison)){SetFormula(address,Replace(formula,find,replace,comparison));count++;}
                else if(!formulas&&GetRawValue(address) is string value&&value.Contains(find,comparison)){SetValue(address,Replace(value,find,replace,comparison));count++;}
            }
        }
        return count;
    }

    private static string Replace(string source,string find,string replacement,StringComparison comparison)
    {
        int start=0;var sb=new System.Text.StringBuilder();
        while(true){int i=source.IndexOf(find,start,comparison);if(i<0){sb.Append(source,start,source.Length-start);return sb.ToString();}sb.Append(source,start,i-start);sb.Append(replacement);start=i+find.Length;}
    }

    private CellState State(RTCellAddress address)=>new(values.TryGetValue(address,out var value)?value:null,formulas.TryGetValue(address,out var formula)?formula:null,styles.TryGetValue(address,out var style)?style:null);
    private void ApplyState(RTCellAddress address,CellState state)
    {
        if(state.Formula is null)formulas.Remove(address);else formulas[address]=state.Formula;
        if(state.Formula is not null||state.Value is null)values.Remove(address);else values[address]=state.Value;
        if(state.Style is null)styles.Remove(address);else styles[address]=state.Style;
    }
    private void ApplyChange(CellChange change,bool notify)
    {
        if(Equals(change.Before,change.After))return;ApplyState(change.Address,change.After);
        if(!applyingHistory)
        {
            if(batch is not null)batch.Add(change);else{undo.Push(new[]{change});redo.Clear();HistoryChanged?.Invoke(this,EventArgs.Empty);}
        }
        if(notify)Invalidate(false);
    }
    private void EndBatch()
    {
        if(batch is null)return;var changes=batch.ToArray();batch=null;if(changes.Length>0){undo.Push(changes);redo.Clear();HistoryChanged?.Invoke(this,EventArgs.Empty);}Invalidate(false);
    }
    public IEnumerable<(RTCellAddress Address,string? Note,string? Hyperlink)> StoredMetadata()
    {
        foreach(var address in notes.Keys.Concat(hyperlinks.Keys).Distinct().OrderBy(x=>x.Row).ThenBy(x=>x.Column))
            yield return(address,GetNote(address),GetHyperlink(address));
    }

    public IEnumerable<(RTCellAddress Address,RTSpreadsheetValidation Validation)> StoredValidations()
    {
        foreach(var pair in validations.OrderBy(x=>x.Key.Row).ThenBy(x=>x.Key.Column))yield return(pair.Key,pair.Value);
    }

    private static bool Whole(object value,RTSpreadsheetValidation rule){decimal n=Convert.ToDecimal(value,CultureInfo.CurrentCulture);return decimal.Truncate(n)==n&&Bounds(n,rule.Minimum,rule.Maximum);}
    private static bool Numeric(object value,RTSpreadsheetValidation rule)=>Bounds(Convert.ToDecimal(value,CultureInfo.CurrentCulture),rule.Minimum,rule.Maximum);
    private static bool Date(object value,RTSpreadsheetValidation rule)
    {
        DateTime date=value switch{DateTime d=>d,DateOnly d=>d.ToDateTime(TimeOnly.MinValue),string s when RTCalendar.TryParse(s,out var parsed)=>parsed,_=>throw new FormatException()};
        return (rule.MinimumDate is null||date>=rule.MinimumDate.Value)&&(rule.MaximumDate is null||date<=rule.MaximumDate.Value);
    }
    private static bool Time(object value,RTSpreadsheetValidation rule)
    {
        TimeOnly time=value switch{TimeOnly t=>t,DateTime d=>TimeOnly.FromDateTime(d),string s when TimeOnly.TryParse(s,CultureInfo.CurrentCulture,DateTimeStyles.None,out var parsed)=>parsed,_=>throw new FormatException()};
        decimal minutes=time.Hour*60+time.Minute+time.Second/60m;return Bounds(minutes,rule.Minimum,rule.Maximum);
    }
    private static bool Length(object value,RTSpreadsheetValidation rule)=>Bounds((Convert.ToString(value,CultureInfo.CurrentCulture)??"").Length,rule.Minimum,rule.Maximum);
    private static bool Bounds(decimal value,decimal? min,decimal? max)=>(min is null||value>=min)&&(max is null||value<=max);

    public IEnumerable<(RTCellAddress Address,RTSpreadsheetCellStyle Style)> StoredStyles()
    {
        foreach(var pair in styles.OrderBy(x=>x.Key.Row).ThenBy(x=>x.Key.Column))yield return(pair.Key,pair.Value);
    }

    private void Invalidate(bool history=true){cache.Clear();Changed?.Invoke(this,EventArgs.Empty);}
    private sealed class BatchScope:IDisposable{private RTSpreadsheetModel? owner;public BatchScope(RTSpreadsheetModel owner)=>this.owner=owner;public void Dispose(){owner?.EndBatch();owner=null;}}
    private sealed class NestedBatch:IDisposable{public void Dispose(){}}

    private static void Validate(RTCellAddress address){if(address.Row<0||address.Column<0||address.Row>1_048_575||address.Column>16_383)throw new ArgumentOutOfRangeException(nameof(address));}

    private sealed class FormulaParser
    {
        private readonly string text;private readonly Func<RTCellAddress,object?> get;private readonly Func<RTCellAddress,RTCellAddress,IEnumerable<RTCellAddress>> range;private readonly Func<string,IEnumerable<RTCellAddress>?> resolveName;
        private readonly Func<string,RTCellAddress,object?>? externalCell;private readonly Func<string,RTCellRange,IEnumerable<object?>>? externalRange;private int pos;
        public FormulaParser(string text,Func<RTCellAddress,object?> get,Func<RTCellAddress,RTCellAddress,IEnumerable<RTCellAddress>> range,Func<string,IEnumerable<RTCellAddress>?> resolveName,Func<string,RTCellAddress,object?>? externalCell,Func<string,RTCellRange,IEnumerable<object?>>? externalRange)
        {this.text=text;this.get=get;this.range=range;this.resolveName=resolveName;this.externalCell=externalCell;this.externalRange=externalRange;}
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
            Skip();
            if(TryExternalReference(out var externalValue))return externalValue;if(Take('(')){var v=Comparison();Expect(')');return v;}
            if(Peek()=='"')return String();
            if(char.IsDigit(Peek())||Peek()=='.')return Numeric();
            string token=Identifier();if(token.Length==0)throw new FormatException("Expected value at "+pos+".");
            Skip();
            if(Take('('))return Function(token);
            if(RTFormulaReferences.TryParse(token,out var reference))return get(reference.Address);
            if(resolveName(token) is IEnumerable<RTCellAddress> named){var addresses=named.Take(2).ToArray();if(addresses.Length==1)return get(addresses[0]);throw new FormatException("Named range '"+token+"' requires a range-aware function.");}
            if(token.Equals("TRUE",StringComparison.OrdinalIgnoreCase))return true;if(token.Equals("FALSE",StringComparison.OrdinalIgnoreCase))return false;
            throw new FormatException("Unknown identifier: "+token);
        }
        private object? Function(string name)
        {
            name=name.ToUpperInvariant();
            if(name=="IF"){var condition=Comparison();Expect(',');var yes=Comparison();Expect(',');var no=Comparison();Expect(')');return Boolean(condition)?yes:no;}
            if(name=="NOT"){var value=Comparison();Expect(')');return !Boolean(value);}
            if(name is "AND" or "OR")
            {
                var bools=new List<bool>();if(!Look(')'))while(true){bools.Add(Boolean(Comparison()));Skip();if(Take(','))continue;break;}Expect(')');
                return name=="AND"?bools.All(x=>x):bools.Any(x=>x);
            }
            if(name=="TODAY"){Expect(')');return DateTime.Today;}
            if(name=="NOW"){Expect(')');return DateTime.Now;}
            var values=new List<object?>();
            if(!Look(')'))
            {
                while(true)
                {
                    Skip();
                    if(TryExternalRangeValues(out var externalValues)){values.AddRange(externalValues);Skip();if(Take(','))continue;break;}
                    int save=pos;string first=Identifier();Skip();
                    if(RTFormulaReferences.TryParse(first,out var a)&&Take(':')){string second=Identifier();if(!RTFormulaReferences.TryParse(second,out var b))throw new FormatException("Invalid range.");values.AddRange(range(a.Address,b.Address).Select(get));}
                    else if(first.Length>0&&resolveName(first) is IEnumerable<RTCellAddress> named)values.AddRange(named.Select(get));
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
                "CONCAT"=>string.Concat(values.Select(v=>Convert.ToString(v,CultureInfo.CurrentCulture))),
                "LEN"=>values.Count!=1?throw new FormatException("LEN requires one value."):(Convert.ToString(values[0],CultureInfo.CurrentCulture)??"").Length,
                "LEFT"=>TextPart(values,true),
                "RIGHT"=>TextPart(values,false),
                "MID"=>Mid(values),
                "UPPER"=>values.Count!=1?throw new FormatException("UPPER requires one value."):(Convert.ToString(values[0],CultureInfo.CurrentCulture)??"").ToUpper(CultureInfo.CurrentCulture),
                "LOWER"=>values.Count!=1?throw new FormatException("LOWER requires one value."):(Convert.ToString(values[0],CultureInfo.CurrentCulture)??"").ToLower(CultureInfo.CurrentCulture),
                "DATE"=>Date(values),
                "YEAR"=>DatePart(values,0),
                "MONTH"=>DatePart(values,1),
                "DAY"=>DatePart(values,2),
                "TEXT"=>TextFormat(values),
                _=>throw new FormatException("Unknown function: "+name)};
        }
        private static string TextPart(IReadOnlyList<object?> values,bool left)
        {
            if(values.Count is <1 or >2)throw new FormatException((left?"LEFT":"RIGHT")+" requires text and optional length.");
            string s=Convert.ToString(values[0],CultureInfo.CurrentCulture)??"";int count=values.Count==2?Math.Max(0,(int)Number(values[1])):1;count=Math.Min(count,s.Length);
            return left?s[..count]:s[(s.Length-count)..];
        }
        private static string Mid(IReadOnlyList<object?> values)
        {
            if(values.Count!=3)throw new FormatException("MID requires text, start and length.");string s=Convert.ToString(values[0],CultureInfo.CurrentCulture)??"";
            int start=Math.Max(1,(int)Number(values[1]))-1,count=Math.Max(0,(int)Number(values[2]));if(start>=s.Length)return "";return s.Substring(start,Math.Min(count,s.Length-start));
        }
        private static DateTime Date(IReadOnlyList<object?> values)
        {
            if(values.Count!=3)throw new FormatException("DATE requires year, month and day.");return new DateTime((int)Number(values[0]),(int)Number(values[1]),(int)Number(values[2]));
        }
        private static int DatePart(IReadOnlyList<object?> values,int part)
        {
            if(values.Count!=1)throw new FormatException("Date part requires one value.");DateTime d=values[0] switch{DateTime x=>x,DateOnly x=>x.ToDateTime(TimeOnly.MinValue),string s when RTCalendar.TryParse(s,out var parsed)=>parsed,_=>throw new FormatException("Expected date.")};
            return part==0?d.Year:part==1?d.Month:d.Day;
        }
        private static string TextFormat(IReadOnlyList<object?> values)
        {
            if(values.Count!=2)throw new FormatException("TEXT requires value and format.");string format=Convert.ToString(values[1],CultureInfo.CurrentCulture)??"";
            return values[0] is IFormattable formattable?formattable.ToString(format,CultureInfo.CurrentCulture)??"":Convert.ToString(values[0],CultureInfo.CurrentCulture)??"";
        }
        private bool TryExternalReference(out object? value)
        {
            value=null;int save=pos;if(!TrySheetName(out var sheet)){pos=save;return false;}
            if(!Take('!')){pos=save;return false;}string token=ReferenceToken();
            if(!RTFormulaReferences.TryParse(token,out var reference)){pos=save;return false;}
            if(externalCell is null)throw new FormatException("External sheet references require a workbook resolver.");
            value=externalCell(sheet,reference.Address);return true;
        }

        private bool TryExternalRangeValues(out IEnumerable<object?> values)
        {
            values=Array.Empty<object?>();int save=pos;if(!TrySheetName(out var sheet)){pos=save;return false;}
            if(!Take('!')){pos=save;return false;}string first=ReferenceToken();
            if(!RTFormulaReferences.TryParse(first,out var a)){pos=save;return false;}
            Skip();
            if(Take(':'))
            {
                string second=ReferenceToken();if(!RTFormulaReferences.TryParse(second,out var b)){pos=save;return false;}
                if(externalRange is null)throw new FormatException("External range references require a workbook resolver.");
                values=externalRange(sheet,new RTCellRange(a.Address,b.Address));return true;
            }
            if(externalCell is null)throw new FormatException("External sheet references require a workbook resolver.");
            values=new[]{externalCell(sheet,a.Address)};return true;
        }

        private bool TrySheetName(out string sheet)
        {
            sheet="";Skip();int save=pos;
            if(pos<text.Length&&text[pos]=='\'')
            {
                pos++;var b=new System.Text.StringBuilder();
                while(pos<text.Length)
                {
                    char ch=text[pos++];
                    if(ch=='\''){if(pos<text.Length&&text[pos]=='\''){pos++;b.Append('\'');continue;}sheet=b.ToString();return sheet.Length>0;}
                    b.Append(ch);
                }
                pos=save;sheet="";return false;
            }
            int start=pos;if(pos<text.Length&&(char.IsLetter(text[pos])||text[pos]=='_'))pos++;else return false;
            while(pos<text.Length&&(char.IsLetterOrDigit(text[pos])||text[pos]=='_'||text[pos]=='.'))pos++;
            sheet=text[start..pos];return sheet.Length>0;
        }

        private string ReferenceToken()
        {
            Skip();int start=pos;if(pos<text.Length&&text[pos]=='{int start=pos;while(pos<text.Length&&(char.IsDigit(text[pos])||text[pos]=='.'))pos++;string s=text[start..pos];return decimal.Parse(s,NumberStyles.Number,CultureInfo.InvariantCulture);}
        private string String(){Expect('"');var b=new System.Text.StringBuilder();while(pos<text.Length){char ch=text[pos++];if(ch=='"'){if(pos<text.Length&&text[pos]=='"'){pos++;b.Append('"');continue;}return b.ToString();}b.Append(ch);}throw new FormatException("Unterminated string.");}
        private string Identifier(){Skip();int start=pos;while(pos<text.Length&&(char.IsLetterOrDigit(text[pos])||text[pos] is '_' or '
        private static decimal Number(object? v)=>v switch{null=>0,decimal d=>d,byte x=>x,sbyte x=>x,short x=>x,ushort x=>x,int x=>x,uint x=>x,long x=>x,ulong x=>x,float x=>(decimal)x,double x=>(decimal)x,bool b=>b?1:0,string s when decimal.TryParse(s,NumberStyles.Number,CultureInfo.CurrentCulture,out var d)=>d,_=>Convert.ToDecimal(v,CultureInfo.CurrentCulture)};
        private static bool Boolean(object? v)=>v switch{null=>false,bool b=>b,string s=>!string.IsNullOrWhiteSpace(s),_=>Number(v)!=0};
        private void Skip(){while(pos<text.Length&&char.IsWhiteSpace(text[pos]))pos++;}
        private char Peek(){Skip();return pos<text.Length?text[pos]:' ';}
        private bool Take(char ch){Skip();if(pos<text.Length&&text[pos]==ch){pos++;return true;}return false;}
        private bool Look(char ch){Skip();return pos<text.Length&&text[pos]==ch;}
        private void Expect(char ch){if(!Take(ch))throw new FormatException("Expected '"+ch+"' at "+pos+".");}
    }
}
))pos++;return text[start..pos];}
        private static decimal Number(object? v)=>v switch{null=>0,decimal d=>d,byte x=>x,sbyte x=>x,short x=>x,ushort x=>x,int x=>x,uint x=>x,long x=>x,ulong x=>x,float x=>(decimal)x,double x=>(decimal)x,bool b=>b?1:0,string s when decimal.TryParse(s,NumberStyles.Number,CultureInfo.CurrentCulture,out var d)=>d,_=>Convert.ToDecimal(v,CultureInfo.CurrentCulture)};
        private static bool Boolean(object? v)=>v switch{null=>false,bool b=>b,string s=>!string.IsNullOrWhiteSpace(s),_=>Number(v)!=0};
        private void Skip(){while(pos<text.Length&&char.IsWhiteSpace(text[pos]))pos++;}
        private char Peek(){Skip();return pos<text.Length?text[pos]:' ';}
        private bool Take(char ch){Skip();if(pos<text.Length&&text[pos]==ch){pos++;return true;}return false;}
        private bool Look(char ch){Skip();return pos<text.Length&&text[pos]==ch;}
        private void Expect(char ch){if(!Take(ch))throw new FormatException("Expected '"+ch+"' at "+pos+".");}
    }
}
)pos++;
            int letters=pos;while(pos<text.Length&&char.IsLetter(text[pos]))pos++;if(pos==letters){pos=start;return "";}
            if(pos<text.Length&&text[pos]=='{int start=pos;while(pos<text.Length&&(char.IsDigit(text[pos])||text[pos]=='.'))pos++;string s=text[start..pos];return decimal.Parse(s,NumberStyles.Number,CultureInfo.InvariantCulture);}
        private string String(){Expect('"');var b=new System.Text.StringBuilder();while(pos<text.Length){char ch=text[pos++];if(ch=='"'){if(pos<text.Length&&text[pos]=='"'){pos++;b.Append('"');continue;}return b.ToString();}b.Append(ch);}throw new FormatException("Unterminated string.");}
        private string Identifier(){Skip();int start=pos;while(pos<text.Length&&(char.IsLetterOrDigit(text[pos])||text[pos] is '_' or '
        private static decimal Number(object? v)=>v switch{null=>0,decimal d=>d,byte x=>x,sbyte x=>x,short x=>x,ushort x=>x,int x=>x,uint x=>x,long x=>x,ulong x=>x,float x=>(decimal)x,double x=>(decimal)x,bool b=>b?1:0,string s when decimal.TryParse(s,NumberStyles.Number,CultureInfo.CurrentCulture,out var d)=>d,_=>Convert.ToDecimal(v,CultureInfo.CurrentCulture)};
        private static bool Boolean(object? v)=>v switch{null=>false,bool b=>b,string s=>!string.IsNullOrWhiteSpace(s),_=>Number(v)!=0};
        private void Skip(){while(pos<text.Length&&char.IsWhiteSpace(text[pos]))pos++;}
        private char Peek(){Skip();return pos<text.Length?text[pos]:' ';}
        private bool Take(char ch){Skip();if(pos<text.Length&&text[pos]==ch){pos++;return true;}return false;}
        private bool Look(char ch){Skip();return pos<text.Length&&text[pos]==ch;}
        private void Expect(char ch){if(!Take(ch))throw new FormatException("Expected '"+ch+"' at "+pos+".");}
    }
}
))pos++;return text[start..pos];}
        private static decimal Number(object? v)=>v switch{null=>0,decimal d=>d,byte x=>x,sbyte x=>x,short x=>x,ushort x=>x,int x=>x,uint x=>x,long x=>x,ulong x=>x,float x=>(decimal)x,double x=>(decimal)x,bool b=>b?1:0,string s when decimal.TryParse(s,NumberStyles.Number,CultureInfo.CurrentCulture,out var d)=>d,_=>Convert.ToDecimal(v,CultureInfo.CurrentCulture)};
        private static bool Boolean(object? v)=>v switch{null=>false,bool b=>b,string s=>!string.IsNullOrWhiteSpace(s),_=>Number(v)!=0};
        private void Skip(){while(pos<text.Length&&char.IsWhiteSpace(text[pos]))pos++;}
        private char Peek(){Skip();return pos<text.Length?text[pos]:' ';}
        private bool Take(char ch){Skip();if(pos<text.Length&&text[pos]==ch){pos++;return true;}return false;}
        private bool Look(char ch){Skip();return pos<text.Length&&text[pos]==ch;}
        private void Expect(char ch){if(!Take(ch))throw new FormatException("Expected '"+ch+"' at "+pos+".");}
    }
}
)pos++;
            int digits=pos;while(pos<text.Length&&char.IsDigit(text[pos]))pos++;if(pos==digits){pos=start;return "";}
            return text[start..pos];
        }

        private decimal Numeric(){int start=pos;while(pos<text.Length&&(char.IsDigit(text[pos])||text[pos]=='.'))pos++;string s=text[start..pos];return decimal.Parse(s,NumberStyles.Number,CultureInfo.InvariantCulture);}
        private string String(){Expect('"');var b=new System.Text.StringBuilder();while(pos<text.Length){char ch=text[pos++];if(ch=='"'){if(pos<text.Length&&text[pos]=='"'){pos++;b.Append('"');continue;}return b.ToString();}b.Append(ch);}throw new FormatException("Unterminated string.");}
        private string Identifier(){Skip();int start=pos;while(pos<text.Length&&(char.IsLetterOrDigit(text[pos])||text[pos] is '_' or '
        private static decimal Number(object? v)=>v switch{null=>0,decimal d=>d,byte x=>x,sbyte x=>x,short x=>x,ushort x=>x,int x=>x,uint x=>x,long x=>x,ulong x=>x,float x=>(decimal)x,double x=>(decimal)x,bool b=>b?1:0,string s when decimal.TryParse(s,NumberStyles.Number,CultureInfo.CurrentCulture,out var d)=>d,_=>Convert.ToDecimal(v,CultureInfo.CurrentCulture)};
        private static bool Boolean(object? v)=>v switch{null=>false,bool b=>b,string s=>!string.IsNullOrWhiteSpace(s),_=>Number(v)!=0};
        private void Skip(){while(pos<text.Length&&char.IsWhiteSpace(text[pos]))pos++;}
        private char Peek(){Skip();return pos<text.Length?text[pos]:' ';}
        private bool Take(char ch){Skip();if(pos<text.Length&&text[pos]==ch){pos++;return true;}return false;}
        private bool Look(char ch){Skip();return pos<text.Length&&text[pos]==ch;}
        private void Expect(char ch){if(!Take(ch))throw new FormatException("Expected '"+ch+"' at "+pos+".");}
    }
}
))pos++;return text[start..pos];}
        private static decimal Number(object? v)=>v switch{null=>0,decimal d=>d,byte x=>x,sbyte x=>x,short x=>x,ushort x=>x,int x=>x,uint x=>x,long x=>x,ulong x=>x,float x=>(decimal)x,double x=>(decimal)x,bool b=>b?1:0,string s when decimal.TryParse(s,NumberStyles.Number,CultureInfo.CurrentCulture,out var d)=>d,_=>Convert.ToDecimal(v,CultureInfo.CurrentCulture)};
        private static bool Boolean(object? v)=>v switch{null=>false,bool b=>b,string s=>!string.IsNullOrWhiteSpace(s),_=>Number(v)!=0};
        private void Skip(){while(pos<text.Length&&char.IsWhiteSpace(text[pos]))pos++;}
        private char Peek(){Skip();return pos<text.Length?text[pos]:' ';}
        private bool Take(char ch){Skip();if(pos<text.Length&&text[pos]==ch){pos++;return true;}return false;}
        private bool Look(char ch){Skip();return pos<text.Length&&text[pos]==ch;}
        private void Expect(char ch){if(!Take(ch))throw new FormatException("Expected '"+ch+"' at "+pos+".");}
    }
}
