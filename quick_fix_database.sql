-- HIZLI VERİTABANI ERİŞİM DÜZELTME SCRIPTİ
-- Bu script'i SQL Server Management Studio'da çalıştırın
-- Tüm komutları seçip F5 tuşuna basın

USE master;
GO

-- 1. Veritabanını oluştur (eğer yoksa)
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'RandevumDatabase')
BEGIN
    CREATE DATABASE RandevumDatabase;
    PRINT '✓ RandevumDatabase veritabanı oluşturuldu.';
END
ELSE
BEGIN
    PRINT '✓ RandevumDatabase veritabanı zaten mevcut.';
END
GO

-- 2. Veritabanını kullan
USE RandevumDatabase;
GO

-- 3. Mevcut Windows kullanıcısına erişim izni ver
DECLARE @CurrentUser NVARCHAR(128) = SUSER_SNAME();
DECLARE @UserName NVARCHAR(128) = @CurrentUser;

PRINT 'Mevcut kullanıcı: ' + @CurrentUser;
GO

-- Kullanıcıyı veritabanına ekle (eğer yoksa)
USE RandevumDatabase;
GO

DECLARE @CurrentUser NVARCHAR(128) = SUSER_SNAME();

IF NOT EXISTS (SELECT * FROM sys.database_principals WHERE name = @CurrentUser)
BEGIN
    EXEC sp_grantdbaccess @loginame = @CurrentUser, @name_in_db = @CurrentUser;
    PRINT '✓ Kullanıcı veritabanına eklendi: ' + @CurrentUser;
END
ELSE
BEGIN
    PRINT '✓ Kullanıcı zaten veritabanında mevcut: ' + @CurrentUser;
END
GO

-- 4. db_owner rolü ver (tam yetki)
USE RandevumDatabase;
GO

DECLARE @CurrentUser NVARCHAR(128) = SUSER_SNAME();

IF NOT EXISTS (
    SELECT * FROM sys.database_role_members 
    WHERE role_principal_id = (SELECT principal_id FROM sys.database_principals WHERE name = 'db_owner')
    AND member_principal_id = (SELECT principal_id FROM sys.database_principals WHERE name = @CurrentUser)
)
BEGIN
    EXEC sp_addrolemember 'db_owner', @CurrentUser;
    PRINT '✓ db_owner rolü verildi: ' + @CurrentUser;
END
ELSE
BEGIN
    PRINT '✓ Kullanıcı zaten db_owner rolüne sahip: ' + @CurrentUser;
END
GO

-- 5. Kontrol sorgusu
USE RandevumDatabase;
GO

DECLARE @CurrentUser NVARCHAR(128) = SUSER_SNAME();

SELECT 
    dp.name AS Kullanici,
    dp.type_desc AS Tip,
    ISNULL(r.name, 'Rol Yok') AS Rol
FROM sys.database_principals dp
LEFT JOIN sys.database_role_members rm ON dp.principal_id = rm.member_principal_id
LEFT JOIN sys.database_principals r ON rm.role_principal_id = r.principal_id
WHERE dp.name = @CurrentUser;
GO

PRINT '';
PRINT '========================================';
PRINT 'İŞLEM TAMAMLANDI!';
PRINT 'Artık uygulamanızı çalıştırabilirsiniz.';
PRINT '========================================';
GO






