using System.Security.Cryptography;
using System.Text;

namespace Shared
{
    public static class Signer
    {
        private static readonly string Secret = "HMACSuperSecretKey";
        public static string Sign(string payload)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(Secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            return Convert.ToBase64String(hash);
        }

        public static bool Verify(string payload, string signature)
        {
            return Sign(payload) == signature;
        }
    }
}
