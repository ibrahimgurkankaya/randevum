-- Randevum Veritabanı SQL Kodları
-- Basit ve anlaşılır isimlendirmeler kullanılmıştır

-- Veritabanı oluşturma ve kullanıcı izinleri
-- ÖNEMLİ: Bu script'i SQL Server Management Studio'da çalıştırın

-- Veritabanını oluştur (eğer yoksa)
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'RandevumDatabase')
BEGIN
    CREATE DATABASE RandevumDatabase;
END
GO

-- Veritabanını kullan
USE RandevumDatabase;
GO

-- Mevcut Windows kullanıcısına veritabanı erişim izni ver
-- Bu komut otomatik olarak mevcut Windows kullanıcısını ekler
EXEC sp_grantdbaccess @loginame = SUSER_SNAME(), @name_in_db = SUSER_SNAME();
GO

-- db_owner rolü ver (tam yetki)
EXEC sp_addrolemember 'db_owner', SUSER_SNAME();
GO

-- 1. KULLANICI TABLOSU
-- Kullanıcı kayıt ve giriş bilgileri için
CREATE TABLE kullanici (
    id INT PRIMARY KEY IDENTITY(1,1),
    ad NVARCHAR(50) NOT NULL,
    soyad NVARCHAR(50) NOT NULL,
    telefon NVARCHAR(15) NOT NULL,
    email NVARCHAR(100) NOT NULL UNIQUE,
    sifre NVARCHAR(255) NOT NULL,
    rol NVARCHAR(20) NOT NULL DEFAULT 'Kullanıcı', -- 'Kullanıcı' veya 'Yönetici'
    olusturma_tarihi DATETIME NOT NULL DEFAULT GETDATE()
);
GO

-- 2. PERSONEL TABLOSU
-- Personel bilgileri için
CREATE TABLE personel (
    id INT PRIMARY KEY IDENTITY(1,1),
    ad_soyad NVARCHAR(100) NOT NULL,
    unvan NVARCHAR(50) NULL,
    telefon NVARCHAR(15) NULL,
    email NVARCHAR(100) NULL,
    aktif BIT NOT NULL DEFAULT 1,
    olusturma_tarihi DATETIME NOT NULL DEFAULT GETDATE()
);
GO

-- 3. HIZMET TABLOSU
-- Hizmet türleri ve fiyatları için
CREATE TABLE hizmet (
    id INT PRIMARY KEY IDENTITY(1,1),
    ad NVARCHAR(100) NOT NULL,
    fiyat DECIMAL(10,2) NOT NULL,
    aciklama NVARCHAR(500) NULL,
    aktif BIT NOT NULL DEFAULT 1,
    olusturma_tarihi DATETIME NOT NULL DEFAULT GETDATE()
);
GO

-- 4. RANDEVU TABLOSU
-- Randevu kayıtları için
CREATE TABLE randevu (
    id INT PRIMARY KEY IDENTITY(1,1),
    ad_soyad NVARCHAR(100) NOT NULL,
    telefon NVARCHAR(15) NOT NULL,
    email NVARCHAR(100) NOT NULL,
    randevu_tarihi DATE NOT NULL,
    randevu_saati TIME NOT NULL,
    hizmet_turu NVARCHAR(100) NOT NULL,
    personel NVARCHAR(100) NOT NULL,
    notlar NVARCHAR(500) NULL,
    durum NVARCHAR(20) NOT NULL DEFAULT 'Beklemede', -- 'Beklemede', 'Onaylandı', 'İptal Edildi'
    olusturma_tarihi DATETIME NOT NULL DEFAULT GETDATE()
);
GO

-- İNDEKSLER (Performans için)
CREATE INDEX idx_kullanici_email ON kullanici(email);
CREATE INDEX idx_randevu_tarih ON randevu(randevu_tarihi);
CREATE INDEX idx_randevu_durum ON randevu(durum);
CREATE INDEX idx_personel_aktif ON personel(aktif);
CREATE INDEX idx_hizmet_aktif ON hizmet(aktif);
GO

-- ÖRNEK VERİLER (Test için)

-- Örnek Kullanıcılar
-- NOT: Şifreler hash'lenmiş olarak eklenmelidir (UserService hash'lenmiş şifre bekliyor)
-- Hash'lenmiş kullanıcıları eklemek için create_users.sql dosyasını çalıştırın
-- VEYA aşağıdaki hash'lenmiş şifreleri kullanın:

-- INSERT INTO kullanici (ad, soyad, telefon, email, sifre, rol, olusturma_tarihi) VALUES
-- ('Kullanıcı', 'Test', '05551234567', 'kullanici@randevum.com', 'jZae727K08KaOmKSgOaGzww/XVqGr/PKEgIMkjrcbJI=', 'Kullanıcı', GETDATE()),
-- ('Yönetici', 'Admin', '05559876543', 'yonetici@randevum.com', 'JAvlUY+rtJ0k22bwTusdplZ0SNfoMcCMj6gigJ90xyCg=', 'Yönetici', GETDATE());
-- GO

-- Örnek Personeller
INSERT INTO personel (ad_soyad, unvan, telefon, email) VALUES
('Ahmet Yılmaz', 'Uzman', '05551111111', 'ahmet@randevum.com'),
('Ayşe Demir', 'Uzman', '05552222222', 'ayse@randevum.com'),
('Mehmet Kaya', 'Uzman', '05553333333', 'mehmet@randevum.com');
GO

-- Örnek Hizmetler
INSERT INTO hizmet (ad, fiyat, aciklama) VALUES
('Saç Kesimi', 150.00, 'Profesyonel saç kesimi hizmeti'),
('Saç Boyama', 300.00, 'Kaliteli saç boyama hizmeti'),
('Sakal Tıraşı', 50.00, 'Geleneksel sakal tıraşı'),
('Cilt Bakımı', 400.00, 'Profesyonel cilt bakım hizmeti'),
('Masaj', 250.00, 'Rahatlama masajı');
GO

-- Örnek Randevular
INSERT INTO randevu (ad_soyad, telefon, email, randevu_tarihi, randevu_saati, hizmet_turu, personel, durum) VALUES
('Ali Veli', '05554444444', 'ali@email.com', '2024-12-20', '10:00', 'Saç Kesimi', 'Ahmet Yılmaz', 'Onaylandı'),
('Fatma Şahin', '05555555555', 'fatma@email.com', '2024-12-21', '14:30', 'Saç Boyama', 'Ayşe Demir', 'Beklemede');
GO

-- YARARLI SORGULAR

-- Tüm aktif personelleri getir
-- SELECT * FROM personel WHERE aktif = 1 ORDER BY ad_soyad;

-- Tüm aktif hizmetleri getir
-- SELECT * FROM hizmet WHERE aktif = 1 ORDER BY ad;

-- Bugünkü randevuları getir
-- SELECT * FROM randevu WHERE randevu_tarihi = CAST(GETDATE() AS DATE) ORDER BY randevu_saati;

-- Bekleyen randevuları getir
-- SELECT * FROM randevu WHERE durum = 'Beklemede' ORDER BY randevu_tarihi, randevu_saati;

-- Onaylanmış randevuların gelir toplamı (bugün)
-- SELECT SUM(h.fiyat) AS bugun_gelir
-- FROM randevu r
-- INNER JOIN hizmet h ON r.hizmet_turu = h.ad
-- WHERE r.durum = 'Onaylandı' AND r.randevu_tarihi = CAST(GETDATE() AS DATE);

-- Hizmet türüne göre randevu sayısı
-- SELECT hizmet_turu, COUNT(*) AS randevu_sayisi
-- FROM randevu
-- WHERE durum = 'Onaylandı'
-- GROUP BY hizmet_turu
-- ORDER BY randevu_sayisi DESC;

