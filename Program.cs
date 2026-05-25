var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add database connection test service
builder.Services.AddSingleton<Randevum.Services.DatabaseConnectionService>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var logger = sp.GetService<ILogger<Randevum.Services.DatabaseConnectionService>>();
    return new Randevum.Services.DatabaseConnectionService(configuration, logger);
});

// Add service service first (needed by AppointmentService)
builder.Services.AddSingleton<Randevum.Services.ServiceService>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    return new Randevum.Services.ServiceService(configuration);
});

// Add personnel service
builder.Services.AddSingleton<Randevum.Services.PersonnelService>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    return new Randevum.Services.PersonnelService(configuration);
});

// Add appointment service (depends on ServiceService)
builder.Services.AddSingleton<Randevum.Services.AppointmentService>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var serviceService = sp.GetRequiredService<Randevum.Services.ServiceService>();
    return new Randevum.Services.AppointmentService(configuration, serviceService);
});

// Add user service
builder.Services.AddSingleton<Randevum.Services.UserService>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    return new Randevum.Services.UserService(configuration);
});

// Add authentication services
builder.Services.AddAuthentication("CookieAuthentication")
    .AddCookie("CookieAuthentication", options =>
    {
        options.LoginPath = "/Home/Login";
        options.LogoutPath = "/Home/Logout";
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
    });

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseSession();

// Test database connection on startup
try
{
    using (var scope = app.Services.CreateScope())
    {
        var dbConnectionService = scope.ServiceProvider.GetRequiredService<Randevum.Services.DatabaseConnectionService>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        
        logger.LogInformation("Veritabanı bağlantısı test ediliyor...");
        logger.LogInformation($"Bağlantı bilgisi: {dbConnectionService.GetConnectionInfo()}");
        
        var connectionTest = dbConnectionService.TestConnection();
        if (connectionTest.Success)
        {
            logger.LogInformation($"✓ {connectionTest.Message}");
            
            var tableTest = dbConnectionService.TestTables();
            if (tableTest.Success)
            {
                logger.LogInformation($"✓ {tableTest.Message}");
            }
            else
            {
                logger.LogWarning($"⚠ {tableTest.Message}");
            }
        }
        else
        {
            logger.LogError($"✗ {connectionTest.Message}");
            logger.LogError("UYGULAMA ÇALIŞABİLİR AMA VERİTABANI BAĞLANTISI BAŞARISIZ!");
        }
    }
}
catch (Exception ex)
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogError(ex, "Başlangıçta veritabanı kontrolü sırasında hata oluştu");
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
