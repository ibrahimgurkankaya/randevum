-- Veritabanı Erişim Sorunu Çözüm Scripti
-- Bu script'i SQL Server Management Studio'da çalıştırın

-- 1. Veritabanını oluştur (eğer yoksa)
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'RandevumDatabase')
BEGIN
    CREATE DATABASE RandevumDatabase;
    PRINT 'RandevumDatabase veritabanı oluşturuldu.';
END
ELSE
BEGIN
    PRINT 'RandevumDatabase veritabanı zaten mevcut.';
END
GO

-- 2. Veritabanını kullan
USE RandevumDatabase;
GO

-- 3. Mevcut Windows kullanıcısına veritabanı erişim izni ver
DECLARE @CurrentUser NVARCHAR(128) = SUSER_SNAME();

IF NOT EXISTS (SELECT * FROM sys.database_principals WHERE name = @CurrentUser)
BEGIN
    EXEC sp_grantdbaccess @loginame = @CurrentUser, @name_in_db = @CurrentUser;
    PRINT 'Kullanıcı veritabanına eklendi: ' + @CurrentUser;
END
ELSE
BEGIN
    PRINT 'Kullanıcı zaten veritabanında mevcut: ' + @CurrentUser;
END
GO

-- 4. db_owner rolü ver (tam yetki)
DECLARE @CurrentUser NVARCHAR(128) = SUSER_SNAME();

IF NOT EXISTS (
    SELECT * FROM sys.database_role_members 
    WHERE role_principal_id = (SELECT principal_id FROM sys.database_principals WHERE name = 'db_owner')
    AND member_principal_id = (SELECT principal_id FROM sys.database_principals WHERE name = @CurrentUser)
)
BEGIN
    EXEC sp_addrolemember 'db_owner', @CurrentUser;
    PRINT 'db_owner rolü verildi: ' + @CurrentUser;
END
ELSE
BEGIN
    PRINT 'Kullanıcı zaten db_owner rolüne sahip: ' + @CurrentUser;
END
GO

-- 5. Kontrol sorgusu
USE RandevumDatabase;
SELECT 
    dp.name AS Kullanici,
    dp.type_desc AS Tip,
    ISNULL(r.name, 'Rol Yok') AS Rol
FROM sys.database_principals dp
LEFT JOIN sys.database_role_members rm ON dp.principal_id = rm.member_principal_id
LEFT JOIN sys.database_principals r ON rm.role_principal_id = r.principal_id
WHERE dp.name = SUSER_SNAME();
GO

PRINT 'İşlem tamamlandı! Artık uygulamanızı çalıştırabilirsiniz.';
GO








