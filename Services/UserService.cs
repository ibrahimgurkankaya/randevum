using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Randevum.Data;
using System.Security.Cryptography;
using System.Text;

namespace Randevum.Services
{
    public class UserService
    {
        private readonly DatabaseHelper _dbHelper;

        public UserService(IConfiguration configuration)
        {
            _dbHelper = new DatabaseHelper(configuration);
        }

        public bool ValidateUser(string email, string password, string userType)
        {
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT * FROM kullanici WHERE email = @Email AND rol = @Rol";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Email", email);
                        command.Parameters.AddWithValue("@Rol", userType == "Yönetici" ? "Yönetici" : "Kullanıcı");
                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                var hashedPassword = reader.GetString(reader.GetOrdinal("sifre"));
                                return VerifyPassword(password, hashedPassword);
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Veritabanı hatası: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                throw new Exception($"Kullanıcı doğrulama hatası: {ex.Message}", ex);
            }
            return false;
        }

        public bool EmailExists(string email)
        {
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT COUNT(*) FROM kullanici WHERE email = @Email";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Email", email);
                        var count = (int)command.ExecuteScalar();
                        return count > 0;
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Veritabanı hatası: {ex.Message}", ex);
            }
        }

        public void RegisterUser(string firstName, string lastName, string phone, string email, string password)
        {
            try
            {
                var hashedPassword = HashPassword(password);
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = @"INSERT INTO kullanici (ad, soyad, telefon, email, sifre, rol, olusturma_tarihi)
                                 VALUES (@Ad, @Soyad, @Telefon, @Email, @Sifre, @Rol, @OlusturmaTarihi)";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Ad", firstName);
                        command.Parameters.AddWithValue("@Soyad", lastName);
                        command.Parameters.AddWithValue("@Telefon", phone);
                        command.Parameters.AddWithValue("@Email", email);
                        command.Parameters.AddWithValue("@Sifre", hashedPassword);
                        command.Parameters.AddWithValue("@Rol", "Kullanıcı");
                        command.Parameters.AddWithValue("@OlusturmaTarihi", DateTime.Now);
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Kullanıcı kaydı sırasında veritabanı hatası: {ex.Message}", ex);
            }
        }

        public (string Name, string Role)? GetUserInfo(string email)
        {
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT ad, soyad, rol FROM kullanici WHERE email = @Email";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Email", email);
                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                var firstName = reader.GetString(reader.GetOrdinal("ad"));
                                var lastName = reader.GetString(reader.GetOrdinal("soyad"));
                                var role = reader.GetString(reader.GetOrdinal("rol"));
                                return ($"{firstName} {lastName}", role);
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Veritabanı hatası: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                throw new Exception($"Kullanıcı bilgisi alınamadı: {ex.Message}", ex);
            }
            return null;
        }

        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBytes);
            }
        }

        private bool VerifyPassword(string password, string hashedPassword)
        {
            var hashOfInput = HashPassword(password);
            return hashOfInput == hashedPassword;
        }
    }
}

