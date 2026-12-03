using System.Text;

namespace RT.WinForms.Export;

internal readonly record struct RTPdfGlyphToken(int DisplayCodePoint,int LogicalCodePoint,bool RightToLeft);

internal static class RTArabicTextShaper
{
    private sealed record Forms(int Isolated,int Final,int Initial,int Medial,bool JoinPrevious,bool JoinNext);
    private sealed record Cluster(List<RTPdfGlyphToken> Glyphs,bool Rtl);

    private static readonly IReadOnlyDictionary<int,Forms> FormsMap=new Dictionary<int,Forms>
    {
        [0x0621]=new(0xFE80,0xFE80,0xFE80,0xFE80,false,false),
        [0x0622]=Right(0xFE81,0xFE82),[0x0623]=Right(0xFE83,0xFE84),[0x0624]=Right(0xFE85,0xFE86),
        [0x0625]=Right(0xFE87,0xFE88),[0x0626]=Dual(0xFE89,0xFE8A,0xFE8B,0xFE8C),
        [0x0627]=Right(0xFE8D,0xFE8E),[0x0628]=Dual(0xFE8F,0xFE90,0xFE91,0xFE92),
        [0x0629]=Right(0xFE93,0xFE94),[0x062A]=Dual(0xFE95,0xFE96,0xFE97,0xFE98),
        [0x062B]=Dual(0xFE99,0xFE9A,0xFE9B,0xFE9C),[0x062C]=Dual(0xFE9D,0xFE9E,0xFE9F,0xFEA0),
        [0x062D]=Dual(0xFEA1,0xFEA2,0xFEA3,0xFEA4),[0x062E]=Dual(0xFEA5,0xFEA6,0xFEA7,0xFEA8),
        [0x062F]=Right(0xFEA9,0xFEAA),[0x0630]=Right(0xFEAB,0xFEAC),[0x0631]=Right(0xFEAD,0xFEAE),
        [0x0632]=Right(0xFEAF,0xFEB0),[0x0633]=Dual(0xFEB1,0xFEB2,0xFEB3,0xFEB4),
        [0x0634]=Dual(0xFEB5,0xFEB6,0xFEB7,0xFEB8),[0x0635]=Dual(0xFEB9,0xFEBA,0xFEBB,0xFEBC),
        [0x0636]=Dual(0xFEBD,0xFEBE,0xFEBF,0xFEC0),[0x0637]=Dual(0xFEC1,0xFEC2,0xFEC3,0xFEC4),
        [0x0638]=Dual(0xFEC5,0xFEC6,0xFEC7,0xFEC8),[0x0639]=Dual(0xFEC9,0xFECA,0xFECB,0xFECC),
        [0x063A]=Dual(0xFECD,0xFECE,0xFECF,0xFED0),[0x0641]=Dual(0xFED1,0xFED2,0xFED3,0xFED4),
        [0x0642]=Dual(0xFED5,0xFED6,0xFED7,0xFED8),[0x0643]=Dual(0xFED9,0xFEDA,0xFEDB,0xFEDC),
        [0x0644]=Dual(0xFEDD,0xFEDE,0xFEDF,0xFEE0),[0x0645]=Dual(0xFEE1,0xFEE2,0xFEE3,0xFEE4),
        [0x0646]=Dual(0xFEE5,0xFEE6,0xFEE7,0xFEE8),[0x0647]=Dual(0xFEE9,0xFEEA,0xFEEB,0xFEEC),
        [0x0648]=Right(0xFEED,0xFEEE),[0x0649]=Right(0xFEEF,0xFEF0),[0x064A]=Dual(0xFEF1,0xFEF2,0xFEF3,0xFEF4),
        [0x067E]=Dual(0xFB56,0xFB57,0xFB58,0xFB59),[0x0686]=Dual(0xFB7A,0xFB7B,0xFB7C,0xFB7D),
        [0x0698]=Right(0xFB8A,0xFB8B),[0x06A9]=Dual(0xFB8E,0xFB8F,0xFB90,0xFB91),
        [0x06AF]=Dual(0xFB92,0xFB93,0xFB94,0xFB95),[0x06CC]=Dual(0xFBFC,0xFBFD,0xFBFE,0xFBFF),
        [0x06C0]=Right(0xFBA4,0xFBA5),[0x06C1]=Dual(0xFBA6,0xFBA7,0xFBA8,0xFBA9)
    };

    public static IReadOnlyList<RTPdfGlyphToken> Shape(string text,bool paragraphRtl,RTTrueTypeFont font)
    {
        ArgumentNullException.ThrowIfNull(text);ArgumentNullException.ThrowIfNull(font);
        var logical=text.EnumerateRunes().Select(r=>r.Value).ToArray();if(logical.Length==0)return Array.Empty<RTPdfGlyphToken>();
        var shaped=new RTPdfGlyphToken[logical.Length];
        for(int i=0;i<logical.Length;i++)
        {
            int cp=logical[i];bool rtl=IsArabic(cp);
            if(!FormsMap.TryGetValue(cp,out var forms)){shaped[i]=new(cp,cp,rtl);continue;}
            int previous=PreviousBase(logical,i),next=NextBase(logical,i);
            bool joinPrevious=previous>=0&&FormsMap.TryGetValue(previous,out var pf)&&pf.JoinNext&&forms.JoinPrevious;
            bool joinNext=next>=0&&FormsMap.TryGetValue(next,out var nf)&&forms.JoinNext&&nf.JoinPrevious;
            int display=joinPrevious&&joinNext?forms.Medial:joinPrevious?forms.Final:joinNext?forms.Initial:forms.Isolated;
            if(font.GlyphIndex(display)==0)display=cp;
            shaped[i]=new(display,cp,true);
        }

        var clusters=Clusters(logical,shaped);var runs=new List<List<Cluster>>();
        foreach(var cluster in clusters)
        {
            bool rtl=cluster.Rtl;
            if(IsNeutral(cluster.Glyphs[0].LogicalCodePoint)&&runs.Count>0)rtl=runs[^1][0].Rtl;
            if(runs.Count==0||runs[^1][0].Rtl!=rtl)runs.Add(new List<Cluster>());
            runs[^1].Add(cluster with{Rtl=rtl});
        }

        if(paragraphRtl)runs.Reverse();
        var result=new List<RTPdfGlyphToken>(shaped.Length);
        foreach(var run in runs)
        {
            bool rtl=run.Count>0&&run[0].Rtl;if(rtl)run.Reverse();
            foreach(var cluster in run)result.AddRange(cluster.Glyphs);
        }
        return result;
    }

    private static List<Cluster> Clusters(int[] logical,RTPdfGlyphToken[] shaped)
    {
        var result=new List<Cluster>();int i=0;
        while(i<logical.Length)
        {
            var glyphs=new List<RTPdfGlyphToken>{shaped[i]};bool rtl=shaped[i].RightToLeft;i++;
            while(i<logical.Length&&IsCombining(logical[i])){glyphs.Add(shaped[i]);i++;}
            result.Add(new Cluster(glyphs,rtl));
        }
        return result;
    }

    private static int PreviousBase(int[] codePoints,int index)
    {
        for(int i=index-1;i>=0;i--){if(IsCombining(codePoints[i]))continue;return IsJoinBoundary(codePoints[i])?-1:codePoints[i];}return -1;
    }
    private static int NextBase(int[] codePoints,int index)
    {
        for(int i=index+1;i<codePoints.Length;i++){if(IsCombining(codePoints[i]))continue;return IsJoinBoundary(codePoints[i])?-1:codePoints[i];}return -1;
    }

    private static bool IsArabic(int cp)=>cp is >=0x0600 and <=0x06FF or >=0x0750 and <=0x077F or >=0x08A0 and <=0x08FF or >=0xFB50 and <=0xFDFF or >=0xFE70 and <=0xFEFF;
    private static bool IsCombining(int cp)=>cp is >=0x064B and <=0x065F or 0x0670 or >=0x06D6 and <=0x06ED;
    private static bool IsNeutral(int cp)=>char.IsWhiteSpace((char)Math.Min(cp,char.MaxValue))||cp is ',' or '.' or ':' or ';' or '-' or '/' or '\\' or '(' or ')' or '[' or ']';
    private static bool IsJoinBoundary(int cp)=>char.IsWhiteSpace((char)Math.Min(cp,char.MaxValue))||!IsArabic(cp)&&!IsCombining(cp);
    private static Forms Right(int isolated,int final)=>new(isolated,final,isolated,final,true,false);
    private static Forms Dual(int isolated,int final,int initial,int medial)=>new(isolated,final,initial,medial,true,true);
}
