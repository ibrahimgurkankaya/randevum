using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Randevum.Services
{
    public class DatabaseConnectionService
    {
        private readonly string _connectionString;
        private readonly ILogger<DatabaseConnectionService>? _logger;

        public DatabaseConnectionService(IConfiguration configuration, ILogger<DatabaseConnectionService>? logger = null)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
            _logger = logger;
        }

        public (bool Success, string Message) TestConnection()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    var serverVersion = connection.ServerVersion;
                    var databaseName = connection.Database;
                    
                    _logger?.LogInformation($"Database connection successful. Server: {serverVersion}, Database: {databaseName}");
                    
                    // Test if we can query the database
                    using (var command = new SqlCommand("SELECT 1", connection))
                    {
                        command.ExecuteScalar();
                    }
                    
                    return (true, $"Bağlantı başarılı! Veritabanı: {databaseName}");
                }
            }
            catch (SqlException ex)
            {
                var errorMessage = $"SQL Server hatası: {ex.Message}";
                _logger?.LogError(ex, errorMessage);
                return (false, errorMessage);
            }
            catch (Exception ex)
            {
                var errorMessage = $"Bağlantı hatası: {ex.Message}";
                _logger?.LogError(ex, errorMessage);
                return (false, errorMessage);
            }
        }

        public (bool Success, string Message) TestTables()
        {
            var requiredTables = new[] { "kullanici", "personel", "hizmet", "randevu" };
            var missingTables = new List<string>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    
                    foreach (var table in requiredTables)
                    {
                        var query = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = @TableName";
                        using (var command = new SqlCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@TableName", table);
                            var count = (int)command.ExecuteScalar();
                            if (count == 0)
                            {
                                missingTables.Add(table);
                            }
                        }
                    }

                    if (missingTables.Any())
                    {
                        return (false, $"Eksik tablolar: {string.Join(", ", missingTables)}. Lütfen database.sql dosyasını çalıştırın.");
                    }

                    return (true, "Tüm tablolar mevcut.");
                }
            }
            catch (SqlException ex)
            {
                var errorMessage = $"Tablo kontrolü hatası: {ex.Message}";
                _logger?.LogError(ex, errorMessage);
                return (false, errorMessage);
            }
            catch (Exception ex)
            {
                var errorMessage = $"Tablo kontrolü hatası: {ex.Message}";
                _logger?.LogError(ex, errorMessage);
                return (false, errorMessage);
            }
        }

        public string GetConnectionInfo()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    var builder = new SqlConnectionStringBuilder(_connectionString);
                    return $"Server: {builder.DataSource}, Database: {builder.InitialCatalog}, User: {builder.UserID ?? "Windows Auth"}";
                }
            }
            catch
            {
                return "Bağlantı bilgisi alınamadı.";
            }
        }
    }
}











