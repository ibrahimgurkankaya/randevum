using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Randevum.Data;
using Randevum.Models;

namespace Randevum.Services
{
    public class ServiceService
    {
        private readonly DatabaseHelper _dbHelper;

        public ServiceService(IConfiguration configuration)
        {
            _dbHelper = new DatabaseHelper(configuration);
        }

        public List<Service> GetAllServices()
        {
            var services = new List<Service>();
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT * FROM hizmet ORDER BY ad";
                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                services.Add(MapToService(reader));
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Veritabanı hatası: {ex.Message}. Lütfen database.sql dosyasını çalıştırarak tabloları oluşturun.", ex);
            }
            return services;
        }

        public List<Service> GetActiveServices()
        {
            var services = new List<Service>();
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT * FROM hizmet WHERE aktif = 1 ORDER BY ad";
                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                services.Add(MapToService(reader));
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
            return services;
        }

        public Service? GetServiceById(int id)
        {
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT * FROM hizmet WHERE id = @Id";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Id", id);
                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return MapToService(reader);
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

        public Service? GetServiceByName(string name)
        {
            using (var connection = _dbHelper.GetConnection())
            {
                connection.Open();
                var query = "SELECT * FROM hizmet WHERE ad = @Ad";
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Ad", name);
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return MapToService(reader);
                        }
                    }
                }
            }
            return null;
        }

        public void AddService(Service service)
        {
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = @"INSERT INTO hizmet (ad, fiyat, sure_dakika, aciklama, aktif, olusturma_tarihi)
                                 VALUES (@Ad, @Fiyat, @SureDakika, @Aciklama, @Aktif, @OlusturmaTarihi)";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Ad", service.Name);
                        command.Parameters.AddWithValue("@Fiyat", service.Price);
                        command.Parameters.AddWithValue("@SureDakika", service.DurationMinutes);
                        command.Parameters.AddWithValue("@Aciklama", service.Description ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@Aktif", service.IsActive);
                        command.Parameters.AddWithValue("@OlusturmaTarihi", DateTime.Now);
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Hizmet eklenirken veritabanı hatası: {ex.Message}", ex);
            }
        }

        public void UpdateService(Service service)
        {
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = @"UPDATE hizmet SET ad = @Ad, fiyat = @Fiyat, sure_dakika = @SureDakika, aciklama = @Aciklama, 
                                 aktif = @Aktif WHERE id = @Id";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Id", service.Id);
                        command.Parameters.AddWithValue("@Ad", service.Name);
                        command.Parameters.AddWithValue("@Fiyat", service.Price);
                        command.Parameters.AddWithValue("@SureDakika", service.DurationMinutes);
                        command.Parameters.AddWithValue("@Aciklama", service.Description ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@Aktif", service.IsActive);
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Hizmet güncellenirken veritabanı hatası: {ex.Message}", ex);
            }
        }

        public void DeleteService(int id)
        {
            using (var connection = _dbHelper.GetConnection())
            {
                connection.Open();
                var query = "DELETE FROM hizmet WHERE id = @Id";
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", id);
                    command.ExecuteNonQuery();
                }
            }
        }

        public decimal GetServicePrice(string serviceName)
        {
            var service = GetServiceByName(serviceName);
            return service?.Price ?? 0m;
        }

        private Service MapToService(SqlDataReader reader)
        {
            // Eğer sure_dakika kolonu yoksa (eski veritabanı), varsayılan 30 dakika kullan
            int durationMinutes = 30;
            try
            {
                var durationOrdinal = reader.GetOrdinal("sure_dakika");
                if (!reader.IsDBNull(durationOrdinal))
                {
                    durationMinutes = reader.GetInt32(durationOrdinal);
                }
            }
            catch
            {
                // Kolon yoksa varsayılan değer kullanılacak
            }

            return new Service
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                Name = reader.GetString(reader.GetOrdinal("ad")),
                Price = reader.GetDecimal(reader.GetOrdinal("fiyat")),
                DurationMinutes = durationMinutes,
                Description = reader.IsDBNull(reader.GetOrdinal("aciklama")) ? null : reader.GetString(reader.GetOrdinal("aciklama")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("aktif")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("olusturma_tarihi"))
            };
        }

        public int GetServiceDuration(string serviceName)
        {
            var service = GetServiceByName(serviceName);
            return service?.DurationMinutes ?? 30; // Varsayılan 30 dakika
        }
    }
}








