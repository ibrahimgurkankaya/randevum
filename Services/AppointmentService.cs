using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Randevum.Data;
using Randevum.Models;

namespace Randevum.Services
{
    public class AppointmentService
    {
        private readonly DatabaseHelper _dbHelper;
        private readonly ServiceService? _serviceService;

        public AppointmentService(IConfiguration configuration, ServiceService? serviceService = null)
        {
            _dbHelper = new DatabaseHelper(configuration);
            _serviceService = serviceService;
        }

        /// <summary>
        /// Randevu çakışması kontrolü yapar
        /// </summary>
        /// <param name="appointmentDate">Randevu tarihi</param>
        /// <param name="appointmentTime">Randevu saati</param>
        /// <param name="personnel">Personel adı</param>
        /// <param name="serviceDurationMinutes">Hizmet süresi (dakika)</param>
        /// <returns>Çakışma varsa true, yoksa false</returns>
        public bool HasConflict(DateTime appointmentDate, TimeSpan appointmentTime, string personnel, int serviceDurationMinutes)
        {
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    
                    // Randevu bitiş saatini hesapla
                    var appointmentStart = appointmentTime;
                    var appointmentEnd = appointmentStart.Add(TimeSpan.FromMinutes(serviceDurationMinutes));
                    
                    // Aynı gün, aynı personel için mevcut randevuları getir
                    var query = @"
                        SELECT randevu_saati, 
                               CAST(randevu_saati AS TIME) as start_time,
                               DATEADD(MINUTE, 
                                   COALESCE((SELECT sure_dakika FROM hizmet WHERE ad = r.hizmet_turu), 30), 
                                   CAST(randevu_saati AS TIME)
                               ) as end_time
                        FROM randevu r
                        WHERE CAST(randevu_tarihi AS DATE) = @RandevuTarihi
                          AND personel = @Personel
                          AND durum != 'İptal Edildi'";
                    
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@RandevuTarihi", appointmentDate.Date);
                        command.Parameters.AddWithValue("@Personel", personnel);
                        
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var existingStart = reader.GetTimeSpan(reader.GetOrdinal("start_time"));
                                var existingEnd = reader.GetTimeSpan(reader.GetOrdinal("end_time"));
                                
                                // Çakışma kontrolü: Yeni randevu mevcut randevu ile çakışıyor mu?
                                // Çakışma durumları:
                                // 1. Yeni randevu başlangıcı mevcut randevu içinde
                                // 2. Yeni randevu bitişi mevcut randevu içinde
                                // 3. Yeni randevu mevcut randevuyu tamamen kapsıyor
                                if ((appointmentStart >= existingStart && appointmentStart < existingEnd) ||
                                    (appointmentEnd > existingStart && appointmentEnd <= existingEnd) ||
                                    (appointmentStart <= existingStart && appointmentEnd >= existingEnd))
                                {
                                    return true; // Çakışma var
                                }
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Çakışma kontrolü sırasında veritabanı hatası: {ex.Message}", ex);
            }
            
            return false; // Çakışma yok
        }

        /// <summary>
        /// Belirli bir tarih ve personel için müsait saatleri getirir
        /// </summary>
        public List<TimeSpan> GetAvailableTimes(DateTime appointmentDate, string personnel, int serviceDurationMinutes)
        {
            var availableTimes = new List<TimeSpan>();
            var workStart = new TimeSpan(9, 0, 0); // 09:00
            var workEnd = new TimeSpan(18, 0, 0); // 18:00
            
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    
                    // Mevcut randevuları getir
                    var query = @"
                        SELECT randevu_saati,
                               CAST(randevu_saati AS TIME) as start_time,
                               DATEADD(MINUTE, 
                                   COALESCE((SELECT sure_dakika FROM hizmet WHERE ad = r.hizmet_turu), 30), 
                                   CAST(randevu_saati AS TIME)
                               ) as end_time
                        FROM randevu r
                        WHERE CAST(randevu_tarihi AS DATE) = @RandevuTarihi
                          AND personel = @Personel
                          AND durum != 'İptal Edildi'
                        ORDER BY randevu_saati";
                    
                    var bookedSlots = new List<(TimeSpan Start, TimeSpan End)>();
                    
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@RandevuTarihi", appointmentDate.Date);
                        command.Parameters.AddWithValue("@Personel", personnel);
                        
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var start = reader.GetTimeSpan(reader.GetOrdinal("start_time"));
                                var end = reader.GetTimeSpan(reader.GetOrdinal("end_time"));
                                bookedSlots.Add((start, end));
                            }
                        }
                    }
                    
                    // 15 dakika aralıklarla müsait saatleri hesapla
                    var currentTime = workStart;
                    while (currentTime.Add(TimeSpan.FromMinutes(serviceDurationMinutes)) <= workEnd)
                    {
                        var slotEnd = currentTime.Add(TimeSpan.FromMinutes(serviceDurationMinutes));
                        bool isAvailable = true;
                        
                        // Mevcut randevularla çakışma kontrolü
                        foreach (var booked in bookedSlots)
                        {
                            if ((currentTime >= booked.Start && currentTime < booked.End) ||
                                (slotEnd > booked.Start && slotEnd <= booked.End) ||
                                (currentTime <= booked.Start && slotEnd >= booked.End))
                            {
                                isAvailable = false;
                                break;
                            }
                        }
                        
                        if (isAvailable)
                        {
                            availableTimes.Add(currentTime);
                        }
                        
                        currentTime = currentTime.Add(TimeSpan.FromMinutes(15)); // 15 dakika aralık
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Müsait saatler alınırken veritabanı hatası: {ex.Message}", ex);
            }
            
            return availableTimes;
        }

        public List<Appointment> GetAllAppointments()
        {
            var appointments = new List<Appointment>();
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT * FROM randevu ORDER BY olusturma_tarihi DESC";
                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                appointments.Add(MapToAppointment(reader));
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
            return appointments;
        }

        public Appointment? GetAppointmentById(int id)
        {
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT * FROM randevu WHERE id = @Id";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Id", id);
                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return MapToAppointment(reader);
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

        public void AddAppointment(Appointment appointment)
        {
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = @"INSERT INTO randevu (ad_soyad, telefon, email, randevu_tarihi, randevu_saati, hizmet_turu, personel, notlar, durum, olusturma_tarihi)
                                 VALUES (@AdSoyad, @Telefon, @Email, @RandevuTarihi, @RandevuSaati, @HizmetTuru, @Personel, @Notlar, @Durum, @OlusturmaTarihi)";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@AdSoyad", appointment.FullName);
                        command.Parameters.AddWithValue("@Telefon", appointment.Phone);
                        command.Parameters.AddWithValue("@Email", appointment.Email);
                        command.Parameters.AddWithValue("@RandevuTarihi", appointment.AppointmentDate);
                        command.Parameters.AddWithValue("@RandevuSaati", appointment.AppointmentTime);
                        command.Parameters.AddWithValue("@HizmetTuru", appointment.ServiceType);
                        command.Parameters.AddWithValue("@Personel", appointment.Personnel);
                        command.Parameters.AddWithValue("@Notlar", appointment.Notes ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@Durum", appointment.Status ?? "Beklemede");
                        command.Parameters.AddWithValue("@OlusturmaTarihi", DateTime.Now);
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Randevu eklenirken veritabanı hatası: {ex.Message}", ex);
            }
        }

        public void UpdateAppointmentStatus(int id, string status)
        {
            using (var connection = _dbHelper.GetConnection())
            {
                connection.Open();
                var query = "UPDATE randevu SET durum = @Durum WHERE id = @Id";
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", id);
                    command.Parameters.AddWithValue("@Durum", status);
                    command.ExecuteNonQuery();
                }
            }
        }

        public void DeleteAppointment(int id)
        {
            using (var connection = _dbHelper.GetConnection())
            {
                connection.Open();
                var query = "DELETE FROM randevu WHERE id = @Id";
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Id", id);
                    command.ExecuteNonQuery();
                }
            }
        }

        public int GetTotalCount()
        {
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT COUNT(*) FROM randevu";
                    using (var command = new SqlCommand(query, connection))
                    {
                        return (int)command.ExecuteScalar();
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Veritabanı hatası: {ex.Message}", ex);
            }
        }

        public int GetPendingCount()
        {
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT COUNT(*) FROM randevu WHERE durum = 'Beklemede'";
                    using (var command = new SqlCommand(query, connection))
                    {
                        return (int)command.ExecuteScalar();
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Veritabanı hatası: {ex.Message}", ex);
            }
        }

        public int GetApprovedCount()
        {
            try
            {
                using (var connection = _dbHelper.GetConnection())
                {
                    connection.Open();
                    var query = "SELECT COUNT(*) FROM randevu WHERE durum = 'Onaylandı'";
                    using (var command = new SqlCommand(query, connection))
                    {
                        return (int)command.ExecuteScalar();
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new Exception($"Veritabanı hatası: {ex.Message}", ex);
            }
        }

        private Appointment MapToAppointment(SqlDataReader reader)
        {
            return new Appointment
            {
                Id = reader.GetInt32(reader.GetOrdinal("id")),
                FullName = reader.GetString(reader.GetOrdinal("ad_soyad")),
                Phone = reader.GetString(reader.GetOrdinal("telefon")),
                Email = reader.GetString(reader.GetOrdinal("email")),
                AppointmentDate = reader.GetDateTime(reader.GetOrdinal("randevu_tarihi")),
                AppointmentTime = reader.GetTimeSpan(reader.GetOrdinal("randevu_saati")),
                ServiceType = reader.GetString(reader.GetOrdinal("hizmet_turu")),
                Personnel = reader.GetString(reader.GetOrdinal("personel")),
                Notes = reader.IsDBNull(reader.GetOrdinal("notlar")) ? null : reader.GetString(reader.GetOrdinal("notlar")),
                Status = reader.GetString(reader.GetOrdinal("durum")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("olusturma_tarihi"))
            };
        }

        // Hizmet türüne göre fiyat getir
        private decimal GetServicePrice(string serviceType)
        {
            // Önce ServiceService'den fiyat almaya çalış
            if (_serviceService != null)
            {
                var price = _serviceService.GetServicePrice(serviceType);
                if (price > 0)
                    return price;
            }
            
            // ServiceService yoksa varsayılan fiyatlar
            var defaultPrices = new Dictionary<string, decimal>
            {
                { "Konsültasyon", 500m },
                { "Muayene", 750m },
                { "Kontrol", 400m },
                { "Tedavi", 1200m },
                { "Danışmanlık", 600m }
            };
            return defaultPrices.ContainsKey(serviceType) ? defaultPrices[serviceType] : 0m;
        }

        // Günlük gelir hesapla
        public decimal GetDailyRevenue(DateTime date)
        {
            var appointments = GetAllAppointments().Where(a => 
                a.AppointmentDate.Date == date.Date && 
                a.Status == "Onaylandı").ToList();
            
            return appointments.Sum(a => GetServicePrice(a.ServiceType));
        }

        // Haftalık gelir hesapla
        public decimal GetWeeklyRevenue(DateTime startDate)
        {
            var endDate = startDate.AddDays(6);
            var appointments = GetAllAppointments().Where(a => 
                a.AppointmentDate.Date >= startDate.Date && 
                a.AppointmentDate.Date <= endDate.Date && 
                a.Status == "Onaylandı").ToList();
            
            return appointments.Sum(a => GetServicePrice(a.ServiceType));
        }

        // Aylık gelir hesapla
        public decimal GetMonthlyRevenue(int year, int month)
        {
            var appointments = GetAllAppointments().Where(a => 
                a.AppointmentDate.Year == year && 
                a.AppointmentDate.Month == month && 
                a.Status == "Onaylandı").ToList();
            
            return appointments.Sum(a => GetServicePrice(a.ServiceType));
        }

        // Bugünün geliri
        public decimal GetTodayRevenue()
        {
            return GetDailyRevenue(DateTime.Now);
        }

        // Bu haftanın geliri
        public decimal GetThisWeekRevenue()
        {
            var startOfWeek = DateTime.Now.AddDays(-(int)DateTime.Now.DayOfWeek);
            return GetWeeklyRevenue(startOfWeek);
        }

        // Bu ayın geliri
        public decimal GetThisMonthRevenue()
        {
            return GetMonthlyRevenue(DateTime.Now.Year, DateTime.Now.Month);
        }

        // Yıllık gelir hesapla
        public decimal GetYearlyRevenue(int year)
        {
            var appointments = GetAllAppointments().Where(a => 
                a.AppointmentDate.Year == year && 
                a.Status == "Onaylandı").ToList();
            
            return appointments.Sum(a => GetServicePrice(a.ServiceType));
        }

        // Bu yılın geliri
        public decimal GetThisYearRevenue()
        {
            return GetYearlyRevenue(DateTime.Now.Year);
        }

        // Hizmet türüne göre gelir detayları
        public Dictionary<string, decimal> GetRevenueByServiceType(DateTime? startDate = null, DateTime? endDate = null)
        {
            var appointments = GetAllAppointments().Where(a => a.Status == "Onaylandı");
            
            if (startDate.HasValue)
                appointments = appointments.Where(a => a.AppointmentDate.Date >= startDate.Value.Date);
            
            if (endDate.HasValue)
                appointments = appointments.Where(a => a.AppointmentDate.Date <= endDate.Value.Date);

            var revenueByService = new Dictionary<string, decimal>();

            foreach (var appointment in appointments)
            {
                var price = GetServicePrice(appointment.ServiceType);
                if (revenueByService.ContainsKey(appointment.ServiceType))
                {
                    revenueByService[appointment.ServiceType] += price;
                }
                else
                {
                    revenueByService[appointment.ServiceType] = price;
                }
            }

            return revenueByService;
        }

        // Personel bazlı gelir hesaplama metodları
        public decimal GetPersonnelDailyRevenue(string personnelName, DateTime date)
        {
            var appointments = GetAllAppointments().Where(a => 
                a.Personnel == personnelName &&
                a.AppointmentDate.Date == date.Date && 
                a.Status == "Onaylandı").ToList();
            
            return appointments.Sum(a => GetServicePrice(a.ServiceType));
        }

        public decimal GetPersonnelWeeklyRevenue(string personnelName, DateTime startDate)
        {
            var endDate = startDate.AddDays(6);
            var appointments = GetAllAppointments().Where(a => 
                a.Personnel == personnelName &&
                a.AppointmentDate.Date >= startDate.Date && 
                a.AppointmentDate.Date <= endDate.Date && 
                a.Status == "Onaylandı").ToList();
            
            return appointments.Sum(a => GetServicePrice(a.ServiceType));
        }

        public decimal GetPersonnelMonthlyRevenue(string personnelName, int year, int month)
        {
            var appointments = GetAllAppointments().Where(a => 
                a.Personnel == personnelName &&
                a.AppointmentDate.Year == year && 
                a.AppointmentDate.Month == month && 
                a.Status == "Onaylandı").ToList();
            
            return appointments.Sum(a => GetServicePrice(a.ServiceType));
        }

        public decimal GetPersonnelYearlyRevenue(string personnelName, int year)
        {
            var appointments = GetAllAppointments().Where(a => 
                a.Personnel == personnelName &&
                a.AppointmentDate.Year == year && 
                a.Status == "Onaylandı").ToList();
            
            return appointments.Sum(a => GetServicePrice(a.ServiceType));
        }

        // Personel bazlı detaylı gelir raporu (günlük, haftalık, aylık, yıllık)
        public Dictionary<string, decimal> GetPersonnelRevenueReport(string personnelName)
        {
            var today = DateTime.Now;
            var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
            
            var report = new Dictionary<string, decimal>
            {
                { "Günlük", GetPersonnelDailyRevenue(personnelName, today) },
                { "Haftalık", GetPersonnelWeeklyRevenue(personnelName, startOfWeek) },
                { "Aylık", GetPersonnelMonthlyRevenue(personnelName, today.Year, today.Month) },
                { "Yıllık", GetPersonnelYearlyRevenue(personnelName, today.Year) }
            };

            return report;
        }
    }
}











