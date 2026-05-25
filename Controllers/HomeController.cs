using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Randevum.Models;
using Randevum.Services;
using System.Diagnostics;
using OfficeOpenXml;
using System.Security.Claims;

namespace Randevum.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppointmentService _appointmentService;
        private readonly PersonnelService _personnelService;
        private readonly ServiceService _serviceService;
        private readonly UserService _userService;

        public HomeController(ILogger<HomeController> logger, AppointmentService appointmentService, PersonnelService personnelService, ServiceService serviceService, UserService userService)
        {
            _logger = logger;
            _appointmentService = appointmentService;
            _personnelService = personnelService;
            _serviceService = serviceService;
            _userService = userService;
        }

        public IActionResult Index()
        {
            try
            {
                var viewModel = new AppointmentViewModel();
                ViewBag.PersonnelList = _personnelService.GetActivePersonnel();
                ViewBag.ServiceList = _serviceService.GetActiveServices();
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Index sayfası yüklenirken hata oluştu");
                TempData["ErrorMessage"] = $"Veritabanı hatası: {ex.Message}";
                // Boş listelerle devam et
                ViewBag.PersonnelList = new List<Personnel>();
                ViewBag.ServiceList = new List<Service>();
                return View(new AppointmentViewModel());
            }
        }

        [Authorize]
        [HttpGet]
        public IActionResult CreateAppointment()
        {
            var viewModel = new AppointmentViewModel();
            ViewBag.PersonnelList = _personnelService.GetActivePersonnel();
            ViewBag.ServiceList = _serviceService.GetActiveServices();
            return View(viewModel);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateAppointment(AppointmentViewModel model)
        {
            // AJAX request kontrolü - daha güvenilir kontrol
            bool isAjaxRequest = false;
            if (Request.Headers.ContainsKey("X-Requested-With"))
            {
                var headerValue = Request.Headers["X-Requested-With"].ToString();
                isAjaxRequest = headerValue.Contains("XMLHttpRequest");
            }
            
            if (!ModelState.IsValid)
            {
                if (isAjaxRequest)
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).ToList();
                    return Json(new { success = false, message = string.Join("\n", errors) });
                }
                
                ViewBag.PersonnelList = _personnelService.GetActivePersonnel();
                ViewBag.ServiceList = _serviceService.GetActiveServices();
                return View(model);
            }

            // Gelecek tarih kontrolü
            if (model.AppointmentDate.HasValue && model.AppointmentDate.Value.Date < DateTime.Now.Date)
            {
                var errorMsg = "Randevu tarihi bugünden önce olamaz!";
                ModelState.AddModelError("AppointmentDate", errorMsg);
                
                if (isAjaxRequest)
                {
                    return Json(new { success = false, message = errorMsg });
                }
                
                ViewBag.PersonnelList = _personnelService.GetActivePersonnel();
                ViewBag.ServiceList = _serviceService.GetActiveServices();
                return View(model);
            }

            // Hizmet süresini al
            int serviceDuration = 30; // Varsayılan 30 dakika
            if (!string.IsNullOrEmpty(model.ServiceType))
            {
                serviceDuration = _serviceService.GetServiceDuration(model.ServiceType);
            }

            // Randevu çakışma kontrolü
            if (model.AppointmentDate.HasValue && model.AppointmentTime.HasValue && !string.IsNullOrEmpty(model.Personnel))
            {
                bool hasConflict = _appointmentService.HasConflict(
                    model.AppointmentDate.Value,
                    model.AppointmentTime.Value,
                    model.Personnel,
                    serviceDuration
                );

                if (hasConflict)
                {
                    var appointmentEnd = model.AppointmentTime.Value.Add(TimeSpan.FromMinutes(serviceDuration));
                    var errorMsg = $"Seçilen saatte ({model.AppointmentTime.Value.ToString(@"hh\:mm")} - {appointmentEnd.ToString(@"hh\:mm")}) bu personel için başka bir randevu mevcut. Lütfen farklı bir saat seçiniz.";
                    
                    ModelState.AddModelError("AppointmentTime", errorMsg);
                    
                    if (isAjaxRequest)
                    {
                        return Json(new { success = false, message = errorMsg });
                    }
                    
                    ViewBag.PersonnelList = _personnelService.GetActivePersonnel();
                    ViewBag.ServiceList = _serviceService.GetActiveServices();
                    ViewBag.SelectedServiceDuration = serviceDuration;
                    TempData["ErrorMessage"] = $"Seçilen saatte ({model.AppointmentTime.Value.ToString(@"hh\:mm")} - {appointmentEnd.ToString(@"hh\:mm")}) bu personel için başka bir randevu mevcut!";
                    return View(model);
                }
            }

            // Randevu kayıt işlemi
            var appointment = new Appointment
            {
                FullName = model.FullName,
                Phone = model.Phone,
                Email = model.Email,
                AppointmentDate = model.AppointmentDate ?? DateTime.Now,
                AppointmentTime = model.AppointmentTime ?? TimeSpan.Zero,
                ServiceType = model.ServiceType,
                Personnel = model.Personnel,
                Notes = model.Notes
            };

            try
            {
                _appointmentService.AddAppointment(appointment);
                
                var appointmentEndTime = (model.AppointmentTime ?? TimeSpan.Zero).Add(TimeSpan.FromMinutes(serviceDuration));
                var successMessage = $"Randevunuz başarıyla oluşturuldu! Tarih: {model.AppointmentDate?.ToString("dd.MM.yyyy")} Saat: {model.AppointmentTime?.ToString(@"hh\:mm")} - {appointmentEndTime.ToString(@"hh\:mm")}";
                
                // AJAX request ise JSON döndür
                if (isAjaxRequest)
                {
                    Response.ContentType = "application/json";
                    return Json(new { success = true, message = successMessage });
                }
                
                // Normal request ise redirect yap (JSON görünmeyecek)
                TempData["SuccessMessage"] = successMessage;
                return RedirectToAction("CreateAppointment");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Randevu oluşturulurken hata oluştu");
                var errorMessage = $"Randevu oluşturulurken bir hata oluştu: {ex.Message}";
                
                // AJAX request ise JSON döndür
                if (isAjaxRequest)
                {
                    return Json(new { success = false, message = errorMessage });
                }
                
                // Normal request ise view döndür
                ModelState.AddModelError(string.Empty, errorMessage);
                ViewBag.PersonnelList = _personnelService.GetActivePersonnel();
                ViewBag.ServiceList = _serviceService.GetActiveServices();
                return View(model);
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult AdminPanel()
        {
            var appointments = _appointmentService.GetAllAppointments();
            ViewBag.TotalCount = _appointmentService.GetTotalCount();
            ViewBag.PendingCount = _appointmentService.GetPendingCount();
            ViewBag.ApprovedCount = _appointmentService.GetApprovedCount();
            ViewBag.ServiceList = _serviceService.GetAllServices();
            return View(appointments);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public IActionResult UpdateAppointmentStatus(int id, string status)
        {
            _appointmentService.UpdateAppointmentStatus(id, status);
            TempData["SuccessMessage"] = "Randevu durumu güncellendi.";
            return RedirectToAction("AdminPanel");
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public IActionResult DeleteAppointment(int id)
        {
            _appointmentService.DeleteAppointment(id);
            TempData["SuccessMessage"] = "Randevu silindi.";
            return RedirectToAction("AdminPanel");
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult RevenueReport()
        {
            var today = DateTime.Now;
            var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
            
            ViewBag.TodayRevenue = _appointmentService.GetTodayRevenue();
            ViewBag.ThisWeekRevenue = _appointmentService.GetThisWeekRevenue();
            ViewBag.ThisMonthRevenue = _appointmentService.GetThisMonthRevenue();
            ViewBag.ThisYearRevenue = _appointmentService.GetThisYearRevenue();
            
            // Hizmet türüne göre gelir detayları
            ViewBag.TodayRevenueByService = _appointmentService.GetRevenueByServiceType(today.Date, today.Date);
            ViewBag.WeekRevenueByService = _appointmentService.GetRevenueByServiceType(startOfWeek.Date, startOfWeek.AddDays(6).Date);
            ViewBag.MonthRevenueByService = _appointmentService.GetRevenueByServiceType(
                new DateTime(today.Year, today.Month, 1), 
                new DateTime(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month)));
            ViewBag.YearRevenueByService = _appointmentService.GetRevenueByServiceType(
                new DateTime(today.Year, 1, 1), 
                new DateTime(today.Year, 12, 31));
            
            // Randevu sayılarını hesapla
            var allAppointments = _appointmentService.GetAllAppointments().Where(a => a.Status == "Onaylandı").ToList();
            var todayAppointments = allAppointments.Where(a => a.AppointmentDate.Date == today.Date).ToList();
            var weekAppointments = allAppointments.Where(a => a.AppointmentDate.Date >= startOfWeek.Date && a.AppointmentDate.Date <= startOfWeek.AddDays(6).Date).ToList();
            var monthAppointments = allAppointments.Where(a => a.AppointmentDate.Year == today.Year && a.AppointmentDate.Month == today.Month).ToList();
            var yearAppointments = allAppointments.Where(a => a.AppointmentDate.Year == today.Year).ToList();
            
            ViewBag.TodayAppointmentsByService = todayAppointments.GroupBy(a => a.ServiceType).ToDictionary(g => g.Key, g => g.Count());
            ViewBag.WeekAppointmentsByService = weekAppointments.GroupBy(a => a.ServiceType).ToDictionary(g => g.Key, g => g.Count());
            ViewBag.MonthAppointmentsByService = monthAppointments.GroupBy(a => a.ServiceType).ToDictionary(g => g.Key, g => g.Count());
            ViewBag.YearAppointmentsByService = yearAppointments.GroupBy(a => a.ServiceType).ToDictionary(g => g.Key, g => g.Count());
            
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult PersonnelRevenueReport(string? personnelName = null)
        {
            var personnelList = _personnelService.GetActivePersonnel();
            ViewBag.PersonnelList = personnelList;

            if (string.IsNullOrEmpty(personnelName) && personnelList.Any())
            {
                personnelName = personnelList.First().FullName;
            }

            if (!string.IsNullOrEmpty(personnelName))
            {
                var revenueReport = _appointmentService.GetPersonnelRevenueReport(personnelName);
                ViewBag.SelectedPersonnel = personnelName;
                ViewBag.RevenueReport = revenueReport;
                ViewBag.DailyRevenue = revenueReport["Günlük"];
                ViewBag.WeeklyRevenue = revenueReport["Haftalık"];
                ViewBag.MonthlyRevenue = revenueReport["Aylık"];
                ViewBag.YearlyRevenue = revenueReport["Yıllık"];
            }

            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult ExportPersonnelRevenueToExcel(string? personnelName = null)
        {
            if (string.IsNullOrEmpty(personnelName))
            {
                return BadRequest("Personel adı belirtilmedi.");
            }

            try
            {
                var revenueReport = _appointmentService.GetPersonnelRevenueReport(personnelName);
                var dailyRevenue = revenueReport["Günlük"];
                var weeklyRevenue = revenueReport["Haftalık"];
                var monthlyRevenue = revenueReport["Aylık"];
                var yearlyRevenue = revenueReport["Yıllık"];

                // EPPlus için lisans ayarı (non-commercial use için ücretsiz)
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                using (var package = new ExcelPackage())
                {
                    var worksheet = package.Workbook.Worksheets.Add("Personel Gelir Raporu");

                    // Başlık
                    worksheet.Cells[1, 1].Value = "PERSONEL GELİR RAPORU";
                    worksheet.Cells[1, 1, 1, 3].Merge = true;
                    worksheet.Cells[1, 1].Style.Font.Size = 16;
                    worksheet.Cells[1, 1].Style.Font.Bold = true;
                    worksheet.Cells[1, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                    // Personel adı
                    worksheet.Cells[2, 1].Value = "Personel:";
                    worksheet.Cells[2, 1].Style.Font.Bold = true;
                    worksheet.Cells[2, 2].Value = personnelName;

                    // Tarih
                    worksheet.Cells[3, 1].Value = "Rapor Tarihi:";
                    worksheet.Cells[3, 1].Style.Font.Bold = true;
                    worksheet.Cells[3, 2].Value = DateTime.Now.ToString("dd.MM.yyyy HH:mm");

                    // Boş satır
                    worksheet.Cells[4, 1].Value = "";

                    // Özet başlığı
                    worksheet.Cells[5, 1].Value = "GELİR ÖZETİ";
                    worksheet.Cells[5, 1].Style.Font.Size = 14;
                    worksheet.Cells[5, 1].Style.Font.Bold = true;

                    // Özet tablo başlıkları
                    worksheet.Cells[6, 1].Value = "Dönem";
                    worksheet.Cells[6, 2].Value = "Tarih/Periyot";
                    worksheet.Cells[6, 3].Value = "Toplam Gelir (₺)";
                    worksheet.Cells[6, 1, 6, 3].Style.Font.Bold = true;
                    worksheet.Cells[6, 1, 6, 3].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    worksheet.Cells[6, 1, 6, 3].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                    worksheet.Cells[6, 1, 6, 3].Style.Border.BorderAround(OfficeOpenXml.Style.ExcelBorderStyle.Thin);

                    // Özet veriler
                    int row = 7;
                    worksheet.Cells[row, 1].Value = "Günlük";
                    worksheet.Cells[row, 2].Value = DateTime.Now.ToString("dd.MM.yyyy");
                    worksheet.Cells[row, 3].Value = dailyRevenue;
                    worksheet.Cells[row, 3].Style.Numberformat.Format = "#,##0.00";
                    row++;

                    worksheet.Cells[row, 1].Value = "Haftalık";
                    worksheet.Cells[row, 2].Value = "Bu Hafta";
                    worksheet.Cells[row, 3].Value = weeklyRevenue;
                    worksheet.Cells[row, 3].Style.Numberformat.Format = "#,##0.00";
                    row++;

                    worksheet.Cells[row, 1].Value = "Aylık";
                    worksheet.Cells[row, 2].Value = DateTime.Now.ToString("MMMM yyyy", new System.Globalization.CultureInfo("tr-TR"));
                    worksheet.Cells[row, 3].Value = monthlyRevenue;
                    worksheet.Cells[row, 3].Style.Numberformat.Format = "#,##0.00";
                    row++;

                    worksheet.Cells[row, 1].Value = "Yıllık";
                    worksheet.Cells[row, 2].Value = DateTime.Now.Year.ToString();
                    worksheet.Cells[row, 3].Value = yearlyRevenue;
                    worksheet.Cells[row, 3].Style.Numberformat.Format = "#,##0.00";
                    worksheet.Cells[row, 1, row, 3].Style.Font.Bold = true;
                    worksheet.Cells[row, 1, row, 3].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    worksheet.Cells[row, 1, row, 3].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightBlue);
                    row++;

                    // Tablo kenarlıkları
                    for (int i = 6; i <= row - 1; i++)
                    {
                        worksheet.Cells[i, 1, i, 3].Style.Border.BorderAround(OfficeOpenXml.Style.ExcelBorderStyle.Thin);
                    }

                    // Sütun genişliklerini ayarla
                    worksheet.Column(1).Width = 15;
                    worksheet.Column(2).Width = 25;
                    worksheet.Column(3).Width = 20;

                    // Dosya adı
                    var fileName = $"Personel_Gelir_Raporu_{personnelName.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    var contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

                    var stream = new MemoryStream();
                    package.SaveAs(stream);
                    stream.Position = 0;

                    return File(stream, contentType, fileName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Excel export hatası: {Message}", ex.Message);
                return BadRequest($"Excel dosyası oluşturulurken hata oluştu: {ex.Message}");
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult PersonnelManagement()
        {
            var personnel = _personnelService.GetAllPersonnel();
            return View(personnel);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult CreatePersonnel()
        {
            return View(new Personnel());
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreatePersonnel(Personnel personnel)
        {
            if (!ModelState.IsValid)
            {
                return View(personnel);
            }

            _personnelService.AddPersonnel(personnel);
            TempData["SuccessMessage"] = "Personel başarıyla eklendi.";
            return RedirectToAction("PersonnelManagement");
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult EditPersonnel(int id)
        {
            var personnel = _personnelService.GetPersonnelById(id);
            if (personnel == null)
            {
                TempData["ErrorMessage"] = "Personel bulunamadı.";
                return RedirectToAction("PersonnelManagement");
            }
            return View(personnel);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditPersonnel(Personnel personnel)
        {
            if (!ModelState.IsValid)
            {
                return View(personnel);
            }

            _personnelService.UpdatePersonnel(personnel);
            TempData["SuccessMessage"] = "Personel başarıyla güncellendi.";
            return RedirectToAction("PersonnelManagement");
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public IActionResult DeletePersonnel(int id)
        {
            _personnelService.DeletePersonnel(id);
            TempData["SuccessMessage"] = "Personel başarıyla silindi.";
            return RedirectToAction("PersonnelManagement");
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult ServiceManagement()
        {
            var services = _serviceService.GetAllServices();
            return View(services);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult CreateService()
        {
            return View(new Service());
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateService(Service service)
        {
            if (!ModelState.IsValid)
            {
                return View(service);
            }

            _serviceService.AddService(service);
            TempData["SuccessMessage"] = "Hizmet başarıyla eklendi.";
            return RedirectToAction("ServiceManagement");
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult EditService(int id)
        {
            var service = _serviceService.GetServiceById(id);
            if (service == null)
            {
                TempData["ErrorMessage"] = "Hizmet bulunamadı.";
                return RedirectToAction("ServiceManagement");
            }
            return View(service);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditService(Service service)
        {
            if (!ModelState.IsValid)
            {
                return View(service);
            }

            _serviceService.UpdateService(service);
            TempData["SuccessMessage"] = "Hizmet başarıyla güncellendi.";
            return RedirectToAction("ServiceManagement");
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public IActionResult DeleteService(int id)
        {
            _serviceService.DeleteService(id);
            TempData["SuccessMessage"] = "Hizmet başarıyla silindi.";
            return RedirectToAction("ServiceManagement");
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Login()
        {
            // Eğer zaten giriş yapılmışsa rolüne göre yönlendir
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Admin"))
                {
                    return RedirectToAction("AdminPanel");
                }
                return RedirectToAction("CreateAppointment");
            }
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Veritabanından kullanıcı doğrulama
            bool isValid = false;
            string userName = string.Empty;
            string userRole = string.Empty;

            try
            {
                isValid = _userService.ValidateUser(model.Email, model.Password, model.UserType);

                if (isValid)
                {
                    var userInfo = _userService.GetUserInfo(model.Email);
                    if (userInfo.HasValue)
                    {
                        userName = userInfo.Value.Name;
                        userRole = userInfo.Value.Role == "Yönetici" ? "Admin" : "User";
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Kullanıcı girişi sırasında hata oluştu");
                TempData["ErrorMessage"] = $"Giriş hatası: {ex.Message}";
                ModelState.AddModelError(string.Empty, "Giriş işlemi sırasında bir hata oluştu.");
                return View(model);
            }

            if (isValid)
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Email, model.Email),
                    new Claim(ClaimTypes.Name, userName),
                    new Claim(ClaimTypes.Role, userRole),
                    new Claim("UserType", model.UserType)
                };

                var claimsIdentity = new ClaimsIdentity(claims, "CookieAuthentication");
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(30) : DateTimeOffset.UtcNow.AddHours(1)
                };

                await HttpContext.SignInAsync(
                    "CookieAuthentication",
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                TempData["SuccessMessage"] = $"Hoş geldiniz {userName}!";
                
                // Yönetici ise Admin Panel'e, kullanıcı ise Randevu Oluşturma sayfasına yönlendir
                if (userRole == "Admin")
                {
                    return RedirectToAction("AdminPanel");
                }
                return RedirectToAction("CreateAppointment");
            }
            else
            {
                TempData["ErrorMessage"] = "E-posta veya şifre hatalı! Lütfen bilgilerinizi kontrol edin.";
                ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı!");
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult Register()
        {
            // Eğer zaten giriş yapılmışsa ana sayfaya yönlendir
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index");
            }
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // E-posta zaten kullanılıyor mu kontrolü
            if (_userService.EmailExists(model.Email))
            {
                TempData["ErrorMessage"] = "Bu e-posta adresi zaten kullanılıyor!";
                ModelState.AddModelError("Email", "Bu e-posta adresi zaten kullanılıyor!");
                return View(model);
            }

            // Kullanıcıyı veritabanına kaydet
            _userService.RegisterUser(model.FirstName, model.LastName, model.Phone, model.Email, model.Password);

            // Kayıt başarılı olduğunda kullanıcıyı otomatik giriş yaptır
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Email, model.Email),
                new Claim(ClaimTypes.Name, $"{model.FirstName} {model.LastName}"),
                new Claim(ClaimTypes.Role, "User"),
                new Claim("UserType", "Kullanıcı"),
                new Claim("Phone", model.Phone)
            };

            var claimsIdentity = new ClaimsIdentity(claims, "CookieAuthentication");
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = false,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(1)
            };

            await HttpContext.SignInAsync(
                "CookieAuthentication",
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            TempData["SuccessMessage"] = $"Hoş geldiniz {model.FirstName}! Kayıt işleminiz başarıyla tamamlandı.";
            return RedirectToAction("CreateAppointment");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CookieAuthentication");
            TempData["SuccessMessage"] = "Başarıyla çıkış yaptınız.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult TestDatabase()
        {
            try
            {
                var dbConnectionService = HttpContext.RequestServices.GetRequiredService<Randevum.Services.DatabaseConnectionService>();
                var connectionTest = dbConnectionService.TestConnection();
                var tableTest = dbConnectionService.TestTables();
                var connectionInfo = dbConnectionService.GetConnectionInfo();

                ViewBag.ConnectionInfo = connectionInfo;
                ViewBag.ConnectionTest = connectionTest;
                ViewBag.TableTest = tableTest;

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Veritabanı testi sırasında hata oluştu");
                ViewBag.Error = $"Test sırasında hata: {ex.Message}";
                return View();
            }
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
