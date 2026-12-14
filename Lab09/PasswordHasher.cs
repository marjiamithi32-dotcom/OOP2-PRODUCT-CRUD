using System.Security.Cryptography;
using System.Text;

namespace ProductCRUD_Lab09.Utils
{
    public static class PasswordHasher
    {
        public static string Hash(string password)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder result = new StringBuilder();
                foreach (byte b in bytes) result.Append(b.ToString("X2"));
                return result.ToString();
            }
        }
    }
}
