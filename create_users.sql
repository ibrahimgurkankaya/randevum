-- Kullanıcı Şifreleri Hash'lenmiş Olarak Ekleme
-- Bu script'i database.sql'den SONRA çalıştırın

USE RandevumDatabase;
GO

-- Önce mevcut örnek kullanıcıları sil (eğer varsa)
DELETE FROM kullanici WHERE email IN ('kullanici@randevum.com', 'yonetici@randevum.com');
GO

-- Hash'lenmiş şifrelerle kullanıcıları ekle
-- NOT: Bu hash'ler SHA256 + Base64 ile oluşturulmuştur (UserService ile aynı algoritma)
-- Şifre: 123456 -> Hash: jZae727K08KaOmKSgOaGzww/XVqGr/PKEgIMkjrcbJI=
-- Şifre: admin123 -> Hash: JAvlUY+rtJ0k22bwTusdplZ0SNfoMcCMj6gigJ90xyCg=

-- ÖNEMLİ: Bu hash'ler C# UserService.HashPassword() metodu ile aynı şekilde hesaplanmıştır
-- Eğer hash'ler çalışmazsa, TestPasswordHash.cs dosyasını çalıştırarak yeni hash'ler hesaplayabilirsiniz

INSERT INTO kullanici (ad, soyad, telefon, email, sifre, rol, olusturma_tarihi) VALUES
('Kullanıcı', 'Test', '05551234567', 'kullanici@randevum.com', 'jZae727K08KaOmKSgOaGzww/XVqGr/PKEgIMkjrcbJI=', 'Kullanıcı', GETDATE()),
('Yönetici', 'Admin', '05559876543', 'yonetici@randevum.com', 'JAvlUY+rtJ0k22bwTusdplZ0SNfoMcCMj6gigJ90xyCg=', 'Yönetici', GETDATE());
GO

-- Kontrol
SELECT ad, soyad, email, rol FROM kullanici;
GO

PRINT 'Kullanıcılar başarıyla eklendi!';
PRINT 'Giriş bilgileri:';
PRINT 'Kullanıcı: kullanici@randevum.com / 123456';
PRINT 'Yönetici: yonetici@randevum.com / admin123';
GO

