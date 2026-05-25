using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Randevum.Data;
using Randevum.Models;

namespace Randevum.Services
{
    public class PersonnelService
    {
        private readonly DatabaseHelper _dbHelper;

        public PersonnelService(IConfiguration configuration)
        {
            _dbHelper = new DatabaseHelper(configuration);
        }

        public List<Personnel> GetAllPersonnel()
        {
            var personnelList = new List<Personnel>();
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT * FROM personel ORDER BY ad_soyad";
                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                personnelList.Add(MapToPersonnel(reader));
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                // Veritabanı hatası - tablolar oluşturulmamış olabilir
                throw new Exception($"Veritabanı hatası: {ex.Message}. Lütfen database.sql dosyasını çalıştırarak tabloları oluşturun.", ex);
            }
            return personnelList;
        }

        public List<Personnel> GetActivePersonnel()
        {
            var personnelList = new List<Personnel>();
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT * FROM personel WHERE aktif = 1 ORDER BY ad_soyad";
                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                personnelList.Add(MapToPersonnel(reader));
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                // Veritabanı hatası - tablolar oluşturulmamış olabilir
                throw new Exception($"Veritabanı hatası: {ex.Message}. Lütfen database.sql dosyasını çalıştırarak tabloları oluşturun.", ex);
            }
            return personnelList;
        }

        public Personnel? GetPersonnelById(int id)
        {
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT * FROM personel WHERE id = @Id";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Id", id);
                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return MapToPersonnel(reader);
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Veritabanı hatası: {ex.Message}", ex);
            }
            return null;
        }

        public void AddPersonnel(Personnel personnel)
        {
            using (var connection = _dbHelper.GetConnection())
            {
                connection.Open();
                var query = @"INSERT INTO personel (ad_soyad, unvan, telefon, email, aktif, olusturma_tarihi)
                             VALUES (@AdSoyad, @Unvan, @Telefon, @Email, @Aktif, @OlusturmaTarihi)";
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@AdSoyad", personnel.FullName);
                    command.Parameters.AddWithValue("@Unvan", personnel.Title ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@Telefon", personnel.Phone ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@Email", personnel.Email ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@Aktif", personnel.IsActive);
                    command.Parameters.AddWithValue("@OlusturmaTarihi", DateTime.Now);
                    command.ExecuteNonQuery();
                }
            }
        }

        public void UpdatePersonnel(Personnel personnel)
        {
            using (var connection = _dbHelper.GetConnection())
            {
                connection.Open();
                var query = @"UPDATE personel SET ad_soyad = @AdSoyad, unvan = @Unvan, telefon = @Telefon, 
                             email = @Email, aktif = @Aktif WHERE id = @Id";
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", personnel.Id);
                    command.Parameters.AddWithValue("@AdSoyad", personnel.FullName);
                    command.Parameters.AddWithValue("@Unvan", personnel.Title ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@Telefon", personnel.Phone ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@Email", personnel.Email ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@Aktif", personnel.IsActive);
                    command.ExecuteNonQuery();
                }
            }
        }

        public void DeletePersonnel(int id)
        {
            using (var connection = _dbHelper.GetConnection())
            {
                connection.Open();
                var query = "DELETE FROM personel WHERE id = @Id";
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", id);
                    command.ExecuteNonQuery();
                }
            }
        }

        private Personnel MapToPersonnel(SqlDataReader reader)
        {
            return new Personnel
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                FullName = reader.GetString(reader.GetOrdinal("ad_soyad")),
                Title = reader.IsDBNull(reader.GetOrdinal("unvan")) ? null : reader.GetString(reader.GetOrdinal("unvan")),
                Phone = reader.IsDBNull(reader.GetOrdinal("telefon")) ? null : reader.GetString(reader.GetOrdinal("telefon")),
                Email = reader.IsDBNull(reader.GetOrdinal("email")) ? null : reader.GetString(reader.GetOrdinal("email")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("aktif")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("olusturma_tarihi"))
            };
        }
    }
}








