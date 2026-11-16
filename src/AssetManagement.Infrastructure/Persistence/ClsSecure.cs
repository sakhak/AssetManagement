using System.Security.Cryptography;
using System.Text;
namespace AssetManagement.Infrastructure.Persistence;
public static class ClsSecure
{
    private static readonly string _key = "fgruterkbgfhdskffdfjdfhfgkjfgfkjgss";
    private static readonly string _Iv = "jgfhgi984ffhg385";
    public static string Encrypt(string plainText)
    {
        byte[] keyBytes = Encoding.UTF8.GetBytes(To32Chars(_key));
        byte[] ivBytes = Encoding.UTF8.GetBytes(To16Chars(_Iv));

        using var aes = Aes.Create();
        aes.Key = keyBytes;
        aes.IV = ivBytes;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
        byte[] encryptedBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        return Convert.ToBase64String(encryptedBytes);
    }
    public static string Decrypt(string cipherText)
    {
        byte[] keyBytes = Encoding.UTF8.GetBytes(To32Chars(_key));
        byte[] ivBytes = Encoding.UTF8.GetBytes(To16Chars(_Iv));

        using var aes = Aes.Create();
        aes.Key = keyBytes;
        aes.IV = ivBytes;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
        byte[] cipherBytes = Convert.FromBase64String(cipherText);
        byte[] decryptedBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);

        return Encoding.UTF8.GetString(decryptedBytes);
    }
    // Ensure key is 32 chars for AES-256
    private static string To32Chars(string input)
    {
        if (input.Length > 32) return input.Substring(0, 32);
        return input.PadRight(32, 'X');
    }
    // Ensure IV is 16 chars for AES
    private static string To16Chars(string input)
    {
        if (input.Length > 16) return input.Substring(0, 16);
        return input.PadRight(16, 'X');
    }
    public static string EncodeToBase64(string plainText)
    {
        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
        return Convert.ToBase64String(plainBytes);
    }
    public static string DecodeFromBase64(string base64Text)
    {
        byte[] base64Bytes = Convert.FromBase64String(base64Text);
        return Encoding.UTF8.GetString(base64Bytes);
    }
}