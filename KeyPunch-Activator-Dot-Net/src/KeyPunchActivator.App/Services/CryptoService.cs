using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace KeyPunchActivator.App.Services
{
    public class CryptoService
    {
        private const string Salt = "KeyPunch2024SecureSalt";
        private const int Iterations = 100_000;
        private const int NonceSize = 12;
        private const int TagSize = 16;

        public string Encrypt(string plainText, string apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new ArgumentException("API key required for encryption.");
            }

            var keyBytes = DeriveKey(apiKey);
#pragma warning disable SYSLIB0053
            using var aes = new AesGcm(keyBytes);
#pragma warning restore SYSLIB0053
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var plaintextBytes = Encoding.UTF8.GetBytes(plainText);
            var cipherBytes = new byte[plaintextBytes.Length];
            var tag = new byte[TagSize];

            aes.Encrypt(nonce, plaintextBytes, cipherBytes, tag);

            using var ms = new MemoryStream();
            ms.Write(nonce);
            ms.Write(cipherBytes);
            ms.Write(tag);
            return Convert.ToBase64String(ms.ToArray());
        }

        public string Decrypt(string cipherText, string apiKey)
        {
            var keyBytes = DeriveKey(apiKey);
            var data = Convert.FromBase64String(cipherText);

            if (data.Length < NonceSize + TagSize)
            {
                throw new InvalidDataException("Ciphertext too short.");
            }

#pragma warning disable SYSLIB0053
            using var aes = new AesGcm(keyBytes);
#pragma warning restore SYSLIB0053
            var nonce = data.AsSpan(0, NonceSize).ToArray();
            var tag = data.AsSpan(data.Length - TagSize, TagSize).ToArray();
            var cipherBytes = data.AsSpan(NonceSize, data.Length - NonceSize - TagSize).ToArray();
            var plaintext = new byte[cipherBytes.Length];
            aes.Decrypt(nonce, cipherBytes, tag, plaintext);
            return Encoding.UTF8.GetString(plaintext);
        }

        private static byte[] DeriveKey(string apiKey)
        {
            var saltBytes = Encoding.UTF8.GetBytes(Salt);
            var keyDeriver = new Rfc2898DeriveBytes(apiKey, saltBytes, Iterations, HashAlgorithmName.SHA256);
            return keyDeriver.GetBytes(32);
        }
    }
}

