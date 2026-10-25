using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ClipClue {
    public static class AudioSecurityHelper {
        private static readonly string Subheading = "Guess the track or album from the clip!";

        private static (byte[] key, byte[] iv) GetKeyAndIv() {
            using var sha256 = SHA256.Create();
            byte[] fullHash = sha256.ComputeHash(Encoding.UTF8.GetBytes(Subheading));

            // Take the first 32 bytes for a 256-bit AES key
            byte[] key = new byte[32];
            Array.Copy(fullHash, 0, key, 0, 32);

            // Take the first 16 bytes for the 128-bit IV
            byte[] iv = new byte[16];
            Array.Copy(fullHash, 0, iv, 0, 16);

            return (key, iv);
        }

        public static byte[] Encrypt(byte[] plainBytes) {
            var (key, iv) = GetKeyAndIv();
            using var aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;

            using var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
            using var ms = new MemoryStream();
            using var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write);

            cs.Write(plainBytes, 0, plainBytes.Length);
            cs.FlushFinalBlock();
            return ms.ToArray();
        }

        public static byte[] Decrypt(byte[] cipherBytes) {
            var (key, iv) = GetKeyAndIv();
            using var aes = Aes.Create();
            aes.Key = key;
            aes.IV = iv;

            using var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
            using var ms = new MemoryStream(cipherBytes);
            using var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
            using var resultMs = new MemoryStream();

            cs.CopyTo(resultMs);
            return resultMs.ToArray();
        }
    }
}