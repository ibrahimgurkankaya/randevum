-- VERİTABANI BAĞLANTI TESTİ
-- Bu script'i çalıştırarak bağlantıyı test edin

-- 1. Mevcut kullanıcıyı göster
SELECT 
    SUSER_SNAME() AS MevcutWindowsKullanici,
    SYSTEM_USER AS SistemKullanici,
    USER_NAME() AS VeritabaniKullanici;
GO

-- 2. Veritabanının var olup olmadığını kontrol et
IF EXISTS (SELECT * FROM sys.databases WHERE name = 'RandevumDatabase')
BEGIN
    PRINT '✓ RandevumDatabase veritabanı MEVCUT';
    
    -- Veritabanını kullan
    USE RandevumDatabase;
    GO
    
    -- 3. Kullanıcının veritabanında olup olmadığını kontrol et
    DECLARE @CurrentUser NVARCHAR(128) = SUSER_SNAME();
    
    IF EXISTS (SELECT * FROM sys.database_principals WHERE name = @CurrentUser)
    BEGIN
        PRINT '✓ Kullanıcı veritabanında MEVCUT: ' + @CurrentUser;
        
        -- 4. Kullanıcının rollerini göster
        SELECT 
            dp.name AS Kullanici,
            r.name AS Rol
        FROM sys.database_principals dp
        LEFT JOIN sys.database_role_members rm ON dp.principal_id = rm.member_principal_id
        LEFT JOIN sys.database_principals r ON rm.role_principal_id = r.principal_id
        WHERE dp.name = @CurrentUser;
    END
    ELSE
    BEGIN
        PRINT '✗ Kullanıcı veritabanında YOK: ' + @CurrentUser;
        PRINT 'ÇÖZÜM: quick_fix_database.sql dosyasını çalıştırın!';
    END
    
    -- 5. Tabloları kontrol et
    IF EXISTS (SELECT * FROM sys.tables WHERE name = 'kullanici')
    BEGIN
        PRINT '✓ Tablolar mevcut';
        SELECT name AS TabloAdi FROM sys.tables ORDER BY name;
    END
    ELSE
    BEGIN
        PRINT '✗ Tablolar YOK - database.sql dosyasını çalıştırın!';
    END
END
ELSE
BEGIN
    PRINT '✗ RandevumDatabase veritabanı YOK';
    PRINT 'ÇÖZÜM: quick_fix_database.sql dosyasını çalıştırın!';
END
GO






