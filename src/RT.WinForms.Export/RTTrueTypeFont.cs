using System.Buffers.Binary;
using System.Text;

namespace RT.WinForms.Export;

internal sealed class RTTrueTypeFont
{
    private readonly byte[] data;
    private readonly Dictionary<string,(int Offset,int Length)> tables;
    private readonly int hmtxOffset;
    private readonly int numberOfHMetrics;
    private readonly int numGlyphs;
    private readonly int cmapOffset;
    private readonly int cmapFormat;
    private readonly int cmapSubtable;

    public ReadOnlyMemory<byte> Bytes=>data;
    public ushort UnitsPerEm{get;}
    public short Ascent{get;}
    public short Descent{get;}
    public short XMin{get;}
    public short YMin{get;}
    public short XMax{get;}
    public short YMax{get;}
    public ushort EmbeddingFlags{get;}
    public bool EmbeddingRestricted=>(EmbeddingFlags&0x0002)!=0;
    public bool BitmapEmbeddingOnly=>(EmbeddingFlags&0x0200)!=0;

    public RTTrueTypeFont(byte[] bytes)
    {
        data=bytes??throw new ArgumentNullException(nameof(bytes));if(data.Length<12)throw new FormatException("Invalid TrueType font.");
        ushort numTables=U16(4);tables=new Dictionary<string,(int,int)>(StringComparer.Ordinal);
        int directory=12;
        for(int i=0;i<numTables;i++)
        {
            int p=directory+i*16;if(p+16>data.Length)throw new FormatException("Invalid TrueType table directory.");
            string tag=Encoding.ASCII.GetString(data,p,4);int offset=checked((int)U32(p+8)),length=checked((int)U32(p+12));
            if(offset<0||length<0||offset+length>data.Length)throw new FormatException("Invalid TrueType table bounds.");
            tables[tag]=(offset,length);
        }
        var head=Table("head",54);UnitsPerEm=U16(head.Offset+18);if(UnitsPerEm==0)throw new FormatException("Invalid TrueType unitsPerEm.");
        XMin=S16(head.Offset+36);YMin=S16(head.Offset+38);XMax=S16(head.Offset+40);YMax=S16(head.Offset+42);
        var hhea=Table("hhea",36);Ascent=S16(hhea.Offset+4);Descent=S16(hhea.Offset+6);numberOfHMetrics=U16(hhea.Offset+34);
        if(tables.TryGetValue("OS/2",out var os2)&&os2.Length>=10)EmbeddingFlags=U16(os2.Offset+8);
        var maxp=Table("maxp",6);numGlyphs=U16(maxp.Offset+4);if(numGlyphs<1||numberOfHMetrics<1||numberOfHMetrics>numGlyphs)throw new FormatException("Invalid TrueType metrics.");
        var hmtx=Table("hmtx",numberOfHMetrics*4);hmtxOffset=hmtx.Offset;
        var cmap=Table("cmap",4);cmapOffset=cmap.Offset;(cmapFormat,cmapSubtable)=SelectCmap(cmap.Offset,cmap.Length);
    }

    public static RTTrueTypeFont Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);return new RTTrueTypeFont(File.ReadAllBytes(path));
    }

    public int GlyphIndex(int codePoint)
    {
        if(codePoint<0||codePoint>0x10FFFF)return 0;
        return cmapFormat switch{12=>GlyphFormat12(codePoint),4 when codePoint<=0xFFFF=>GlyphFormat4(codePoint),_=>0};
    }

    public int AdvanceWidth(int glyph)
    {
        if(glyph<0||glyph>=numGlyphs)glyph=0;int metric=Math.Min(glyph,numberOfHMetrics-1);return U16(hmtxOffset+metric*4);
    }

    public int Scale1000(int fontUnits)=>(int)Math.Round(fontUnits*1000d/UnitsPerEm);

    private (int Format,int Offset) SelectCmap(int offset,int length)
    {
        ushort count=U16(offset+2);int bestFormat=0,bestOffset=0,bestScore=-1;
        for(int i=0;i<count;i++)
        {
            int p=offset+4+i*8;if(p+8>offset+length)break;ushort platform=U16(p),encoding=U16(p+2);int sub=checked(offset+(int)U32(p+4));
            if(sub+2>data.Length)continue;int format=U16(sub);if(format is not (4 or 12))continue;
            int score=format==12?100:50;if(platform==3&&encoding==10)score+=20;else if(platform==3&&encoding==1)score+=10;else if(platform==0)score+=15;
            if(score>bestScore){bestScore=score;bestFormat=format;bestOffset=sub;}
        }
        if(bestScore<0)throw new NotSupportedException("The TrueType font does not contain a supported Unicode cmap (format 4 or 12).");
        return(bestFormat,bestOffset);
    }

    private int GlyphFormat12(int codePoint)
    {
        if(cmapSubtable+16>data.Length)return 0;uint groups=U32(cmapSubtable+12);int lo=0,hi=checked((int)groups-1);
        while(lo<=hi)
        {
            int mid=lo+(hi-lo)/2,p=cmapSubtable+16+mid*12;if(p+12>data.Length)return 0;
            uint start=U32(p),end=U32(p+4);if((uint)codePoint<start)hi=mid-1;else if((uint)codePoint>end)lo=mid+1;else return checked((int)(U32(p+8)+(uint)codePoint-start));
        }
        return 0;
    }

    private int GlyphFormat4(int codePoint)
    {
        int sub=cmapSubtable;if(sub+14>data.Length)return 0;int segCount=U16(sub+6)/2;if(segCount<1)return 0;
        int endStart=sub+14,startStart=endStart+segCount*2+2,deltaStart=startStart+segCount*2,rangeStart=deltaStart+segCount*2;
        for(int i=0;i<segCount;i++)
        {
            int end=U16(endStart+i*2);if(codePoint>end)continue;int start=U16(startStart+i*2);if(codePoint<start)return 0;
            short delta=S16(deltaStart+i*2);int ro=U16(rangeStart+i*2);
            if(ro==0)return (codePoint+delta)&0xFFFF;
            int glyphPos=rangeStart+i*2+ro+(codePoint-start)*2;if(glyphPos+2>data.Length)return 0;int glyph=U16(glyphPos);return glyph==0?0:(glyph+delta)&0xFFFF;
        }
        return 0;
    }

    private (int Offset,int Length) Table(string tag,int minimum)
    {
        if(!tables.TryGetValue(tag,out var table)||table.Length<minimum)throw new FormatException("Missing or invalid TrueType table: "+tag);return table;
    }

    private ushort U16(int offset){Bounds(offset,2);return BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(offset,2));}
    private short S16(int offset){Bounds(offset,2);return BinaryPrimitives.ReadInt16BigEndian(data.AsSpan(offset,2));}
    private uint U32(int offset){Bounds(offset,4);return BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset,4));}
    private void Bounds(int offset,int count){if(offset<0||count<0||offset>data.Length-count)throw new FormatException("TrueType data is truncated.");}
}
