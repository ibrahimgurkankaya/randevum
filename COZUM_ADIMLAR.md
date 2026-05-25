# Veritabanı Hatası Çözüm Adımları

## ADIM 1: Durumu Test Edin

1. SQL Server Management Studio'yu açın
2. `test_connection.sql` dosyasını çalıştırın
3. Sonuçları kontrol edin:
   - ✗ işareti varsa → O adımı yapın
   - ✓ işareti varsa → O adım tamam

## ADIM 2: LocalDB'nin Çalışıp Çalışmadığını Kontrol Edin

PowerShell veya CMD'de şu komutu çalıştırın:
```powershell
sqllocaldb info
```

Eğer LocalDB yoksa veya çalışmıyorsa:
```powershell
sqllocaldb create MSSQLLocalDB
sqllocaldb start MSSQLLocalDB
```

## ADIM 3: Connection String'i Kontrol Edin

`appsettings.json` dosyasındaki connection string'i kontrol edin.

### Eğer LocalDB çalışmıyorsa:

**SQL Server Express kullanın:**
```json
"Server=.\\SQLEXPRESS;Database=RandevumDatabase;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

**VEYA localhost kullanın:**
```json
"Server=localhost;Database=RandevumDatabase;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

## ADIM 4: Veritabanını Manuel Olarak Oluşturun

SSMS'de şu komutları çalıştırın:

```sql
-- 1. Veritabanını oluştur
CREATE DATABASE RandevumDatabase;
GO

-- 2. Veritabanını kullan
USE RandevumDatabase;
GO

-- 3. Kullanıcıya izin ver (KULLANICI_ADINIZI değiştirin)
CREATE USER [DESKTOP-U8841D4\ibrahim] FOR LOGIN [DESKTOP-U8841D4\ibrahim];
GO

-- 4. db_owner rolü ver
ALTER ROLE db_owner ADD MEMBER [DESKTOP-U8841D4\ibrahim];
GO
```

## ADIM 5: Alternatif: SQL Server Authentication Kullanın

Eğer Windows Authentication çalışmıyorsa:

1. SSMS'de SQL Server Authentication ile bağlanın (sa kullanıcısı)
2. Yeni bir SQL kullanıcısı oluşturun
3. Connection string'i güncelleyin:

```json
"Server=(localdb)\\mssqllocaldb;Database=RandevumDatabase;User Id=randevum_user;Password=YourPassword123;TrustServerCertificate=True"
```

## ADIM 6: Hata Mesajını Kontrol Edin

Tam hata mesajını paylaşın:
- "Cannot open database" → Veritabanı yok veya izin yok
- "Login failed" → Authentication sorunu
- "Server not found" → Connection string yanlış

## Hızlı Test

SSMS'de şu sorguyu çalıştırın:
```sql
SELECT @@SERVERNAME AS ServerName, DB_NAME() AS DatabaseName, SUSER_SNAME() AS CurrentUser;
```

Bu size hangi server'a bağlı olduğunuzu gösterir.






