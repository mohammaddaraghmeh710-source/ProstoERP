using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace ProstoERP.Framework.StringUtils.Utilities
{
    public class SignHashHelper
    {
        public static string CreateSha256Base64FromText(string data)
        {
            if (string.IsNullOrWhiteSpace(data))
                throw new ArgumentException("Data cannot be null or empty.", nameof(data));

            byte[] bytes = Encoding.UTF8.GetBytes(data);
            byte[] hash = SHA256.HashData(bytes);

            return Convert.ToBase64String(hash);
        }

        public static string CreateSha256Base64(byte[] data)
        {
            if (data == null || data.Length == 0)
                throw new ArgumentException("Data cannot be null or empty.", nameof(data));

            byte[] hash = SHA256.HashData(data);
            return Convert.ToBase64String(hash);
        }

        public static string CreateSha256Base64FromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

            if (!File.Exists(filePath))
                throw new FileNotFoundException("File not found.", filePath);

            byte[] fileBytes = File.ReadAllBytes(filePath);
            byte[] hash = SHA256.HashData(fileBytes);

            return Convert.ToBase64String(hash);
        }
    }
}
