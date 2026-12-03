using System.Text;
using System.Text.RegularExpressions;

namespace RT.WinForms.Spreadsheet;

public readonly record struct RTFormulaReference(RTCellAddress Address,bool AbsoluteColumn,bool AbsoluteRow)
{
    public override string ToString()=>(AbsoluteColumn?"$":"")+RTCellAddress.ColumnName(Address.Column)+(AbsoluteRow?"$":"")+(Address.Row+1);
}

public static partial class RTFormulaReferences
{
    [GeneratedRegex(@"^\s*(\$?)([A-Za-z]+)(\$?)([1-9]\d*)\s*$",RegexOptions.CultureInvariant)]
    private static partial Regex ReferenceRegex();

    public static bool TryParse(string? text,out RTFormulaReference reference)
    {
        reference=default;var m=ReferenceRegex().Match(text??string.Empty);if(!m.Success)return false;
        int column=0;
        try{foreach(char ch in m.Groups[2].Value.ToUpperInvariant())checked{column=column*26+(ch-'A'+1);}}
        catch(OverflowException){return false;}
        if(!int.TryParse(m.Groups[4].Value,System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int row)||row<1)return false;
        reference=new(new RTCellAddress(row-1,column-1),m.Groups[1].Value=="$",m.Groups[3].Value=="$");return true;
    }

    public static string TranslateRelative(string formula,int rowDelta,int columnDelta)
        =>Transform(formula,r=>{
            int row=r.AbsoluteRow?r.Address.Row:Math.Max(0,r.Address.Row+rowDelta);
            int col=r.AbsoluteColumn?r.Address.Column:Math.Max(0,r.Address.Column+columnDelta);
            return new RTFormulaReference(new(row,col),r.AbsoluteColumn,r.AbsoluteRow).ToString();
        });

    public static string ShiftRows(string formula,int index,int count,bool deleting)
    {
        if(index<0||count<1)throw new ArgumentOutOfRangeException();
        int end=checked(index+count);
        return Transform(formula,r=>{
            int row=r.Address.Row;
            if(deleting&&row>=index&&row<end)return "#REF!";
            if(deleting&&row>=end)row-=count;else if(!deleting&&row>=index)row=checked(row+count);
            return new RTFormulaReference(new(row,r.Address.Column),r.AbsoluteColumn,r.AbsoluteRow).ToString();
        });
    }

    public static string ShiftColumns(string formula,int index,int count,bool deleting)
    {
        if(index<0||count<1)throw new ArgumentOutOfRangeException();
        int end=checked(index+count);
        return Transform(formula,r=>{
            int col=r.Address.Column;
            if(deleting&&col>=index&&col<end)return "#REF!";
            if(deleting&&col>=end)col-=count;else if(!deleting&&col>=index)col=checked(col+count);
            return new RTFormulaReference(new(r.Address.Row,col),r.AbsoluteColumn,r.AbsoluteRow).ToString();
        });
    }

    public static string Transform(string formula,Func<RTFormulaReference,string> transform)
    {
        ArgumentNullException.ThrowIfNull(formula);ArgumentNullException.ThrowIfNull(transform);
        var output=new StringBuilder(formula.Length+16);int i=0;
        while(i<formula.Length)
        {
            if(formula[i]=='"'){CopyQuotedString(formula,output,ref i);continue;}
            if(formula[i]=='\''){CopyQuotedSheetName(formula,output,ref i);continue;}

            bool boundary=i==0||!IsReferenceChar(formula[i-1]);
            if(boundary&&(formula[i]=='$'||char.IsLetter(formula[i])))
            {
                int j=i;if(formula[j]=='$')j++;
                int letters=j;while(j<formula.Length&&char.IsLetter(formula[j]))j++;
                if(j>letters)
                {
                    if(j<formula.Length&&formula[j]=='$')j++;
                    int digits=j;while(j<formula.Length&&char.IsDigit(formula[j]))j++;
                    bool endBoundary=j==formula.Length||!IsReferenceChar(formula[j]);
                    bool isSheetToken=j<formula.Length&&formula[j]=='!';
                    if(j>digits&&endBoundary&&!isSheetToken)
                    {
                        string token=formula[i..j];
                        if(TryParse(token,out var reference)){output.Append(transform(reference));i=j;continue;}
                    }
                }
            }
            output.Append(formula[i++]);
        }
        return output.ToString();
    }

    public static string RenameSheet(string formula,string oldName,string newName)=>TransformSheet(formula,oldName,newName,false);
    public static string RemoveSheet(string formula,string name)=>TransformSheet(formula,name,"#REF",true);

    private static string TransformSheet(string formula,string oldName,string replacement,bool removed)
    {
        ArgumentNullException.ThrowIfNull(formula);ArgumentException.ThrowIfNullOrWhiteSpace(oldName);
        var output=new StringBuilder(formula.Length+16);int i=0;
        while(i<formula.Length)
        {
            if(formula[i]=='"'){CopyQuotedString(formula,output,ref i);continue;}

            int save=i;string? sheet=null;
            if(formula[i]=='\'')
            {
                i++;var b=new StringBuilder();bool closed=false;
                while(i<formula.Length)
                {
                    char ch=formula[i++];
                    if(ch=='\'')
                    {
                        if(i<formula.Length&&formula[i]=='\''){b.Append('\'');i++;continue;}
                        closed=true;break;
                    }
                    b.Append(ch);
                }
                if(closed)sheet=b.ToString();else i=save;
            }
            else if(char.IsLetter(formula[i])||formula[i]=='_')
            {
                int start=i++;while(i<formula.Length&&(char.IsLetterOrDigit(formula[i])||formula[i] is '_' or '.'))i++;sheet=formula[start..i];
            }

            if(sheet is not null&&i<formula.Length&&formula[i]=='!'&&sheet.Equals(oldName,StringComparison.OrdinalIgnoreCase))
            {
                if(removed){output.Append("#REF!");i++;continue;}
                output.Append(QuoteSheetName(replacement));output.Append('!');i++;continue;
            }

            i=save;output.Append(formula[i++]);
        }
        return output.ToString();
    }

    public static string QuoteSheetName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        bool simple=(char.IsLetter(name[0])||name[0]=='_')&&name.All(ch=>char.IsLetterOrDigit(ch)||ch is '_' or '.');
        return simple?name:"'"+name.Replace("'","''",StringComparison.Ordinal)+"'";
    }

    private static void CopyQuotedString(string formula,StringBuilder output,ref int i)
    {
        output.Append('"');i++;
        while(i<formula.Length)
        {
            char ch=formula[i++];output.Append(ch);
            if(ch!='"')continue;
            if(i<formula.Length&&formula[i]=='"'){output.Append('"');i++;continue;}
            break;
        }
    }

    private static void CopyQuotedSheetName(string formula,StringBuilder output,ref int i)
    {
        output.Append('\'');i++;
        while(i<formula.Length)
        {
            char ch=formula[i++];output.Append(ch);
            if(ch!='\'')continue;
            if(i<formula.Length&&formula[i]=='\''){output.Append('\'');i++;continue;}
            break;
        }
    }

    private static bool IsReferenceChar(char ch)=>char.IsLetterOrDigit(ch)||ch is '_' or '$';
}
