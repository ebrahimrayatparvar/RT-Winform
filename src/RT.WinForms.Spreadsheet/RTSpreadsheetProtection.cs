using System.Security.Cryptography;
using System.Text;

namespace RT.WinForms.Spreadsheet;

public sealed record RTSpreadsheetProtectionState(
    bool Enabled=false,
    string? SaltBase64=null,
    string? PasswordHashBase64=null,
    bool AllowFormatCells=false,
    bool AllowStructure=false)
{
    public bool HasPassword=>!string.IsNullOrEmpty(SaltBase64)&&!string.IsNullOrEmpty(PasswordHashBase64);

    public static RTSpreadsheetProtectionState Create(string? password,bool allowFormatCells=false,bool allowStructure=false)
    {
        if(string.IsNullOrEmpty(password))return new(true,null,null,allowFormatCells,allowStructure);
        byte[] salt=RandomNumberGenerator.GetBytes(16);
        byte[] hash=Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password),salt,120_000,HashAlgorithmName.SHA256,32);
        return new(true,Convert.ToBase64String(salt),Convert.ToBase64String(hash),allowFormatCells,allowStructure);
    }

    public bool Verify(string? password)
    {
        if(!Enabled)return true;
        if(!HasPassword)return true;
        if(string.IsNullOrEmpty(password))return false;
        try
        {
            byte[] salt=Convert.FromBase64String(SaltBase64!);byte[] expected=Convert.FromBase64String(PasswordHashBase64!);
            byte[] actual=Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password),salt,120_000,HashAlgorithmName.SHA256,expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual,expected);
        }
        catch(FormatException){return false;}
    }
}
