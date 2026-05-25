-- Hizmet tablosuna süre (duration) kolonu ekleme scripti
-- Bu script'i SQL Server Management Studio'da çalıştırın

USE [rand8935_RandevumDATABASE];
GO

-- Eğer kolon yoksa ekle
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[dbo].[hizmet]') AND name = 'sure_dakika')
BEGIN
    ALTER TABLE hizmet
    ADD sure_dakika INT NOT NULL DEFAULT 30;
    
    PRINT '✓ sure_dakika kolonu eklendi (varsayılan: 30 dakika)';
END
ELSE
BEGIN
    PRINT 'ℹ sure_dakika kolonu zaten mevcut';
END
GO

-- Mevcut kayıtlar için varsayılan süre güncelle (eğer NULL ise)
UPDATE hizmet
SET sure_dakika = 30
WHERE sure_dakika IS NULL OR sure_dakika = 0;
GO

-- Örnek süre güncellemeleri (isteğe bağlı)
-- UPDATE hizmet SET sure_dakika = 30 WHERE ad LIKE '%Saç Kesimi%';
-- UPDATE hizmet SET sure_dakika = 60 WHERE ad LIKE '%Saç Boyama%';
-- UPDATE hizmet SET sure_dakika = 15 WHERE ad LIKE '%Sakal Tıraşı%';
-- UPDATE hizmet SET sure_dakika = 90 WHERE ad LIKE '%Cilt Bakımı%';
-- UPDATE hizmet SET sure_dakika = 60 WHERE ad LIKE '%Masaj%';
GO

PRINT '✓ Süre kolonu başarıyla eklendi ve güncellendi';
GO







