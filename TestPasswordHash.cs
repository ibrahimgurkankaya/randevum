// Bu dosya şifre hash'lerini hesaplamak için yardımcı bir sınıf içerir
// NOT: Bu dosya projeye dahil edilmiştir ancak Main metodu yoktur
// Eğer hash hesaplamak isterseniz, bu sınıfı kullanabilirsiniz

using System.Security.Cryptography;
using System.Text;

namespace Randevum.Tools
{
    /// <summary>
    /// Şifre hash'lerini hesaplamak için yardımcı sınıf
    /// </summary>
    public static class PasswordHashCalculator
    {
        /// <summary>
        /// SHA256 + Base64 ile şifre hash'i hesaplar (UserService ile aynı algoritma)
        /// </summary>
        public static string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBytes);
            }
        }
        
        /// <summary>
        /// Örnek kullanıcılar için hash'leri hesaplar ve konsola yazdırır
        /// </summary>
        public static void CalculateExampleHashes()
        {
            Console.WriteLine("Şifre Hash Hesaplayıcı");
            Console.WriteLine("=====================");
            
            // 123456 için hash
            string password1 = "123456";
            string hash1 = HashPassword(password1);
            Console.WriteLine($"Şifre: {password1}");
            Console.WriteLine($"Hash:  {hash1}");
            Console.WriteLine();
            
            // admin123 için hash
            string password2 = "admin123";
            string hash2 = HashPassword(password2);
            Console.WriteLine($"Şifre: {password2}");
            Console.WriteLine($"Hash:  {hash2}");
            Console.WriteLine();
            
            Console.WriteLine("SQL INSERT komutu için:");
            Console.WriteLine($"INSERT INTO kullanici (ad, soyad, telefon, email, sifre, rol, olusturma_tarihi) VALUES");
            Console.WriteLine($"('Kullanıcı', 'Test', '05551234567', 'kullanici@randevum.com', '{hash1}', 'Kullanıcı', GETDATE()),");
            Console.WriteLine($"('Yönetici', 'Admin', '05559876543', 'yonetici@randevum.com', '{hash2}', 'Yönetici', GETDATE());");
        }
    }
}


