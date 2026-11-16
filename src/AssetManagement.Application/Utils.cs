using System.Security.Cryptography;

namespace AssetManagement.Application
{
    public class Utils
    {
        private const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        public static string GenerateBase62Id(int length = 9)
        {
            char[] result = new char[length];
            byte[] buffer = new byte[length];

            RandomNumberGenerator.Fill(buffer);

            for (int i = 0; i < length; i++)
            {
                result[i] = Chars[buffer[i] % Chars.Length];
            }

            return new string(result);
        }
    }
}
