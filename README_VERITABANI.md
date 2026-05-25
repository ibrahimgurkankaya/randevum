# Veritabanı Kurulumu

## Önemli: Internal Server Error Çözümü

Eğer "Internal Server Error" veya "Cannot open database" hatası alıyorsanız, aşağıdaki adımları izleyin.

## Adımlar:

### ⚠️ ÖNEMLİ: "Cannot open database" Hatası İçin

Eğer **"Cannot open database"** veya **"Login failed"** hatası alıyorsanız:

1. **ÖNCE** `fix_database.sql` dosyasını çalıştırın (kullanıcı izinlerini verir)
2. **SONRA** `database.sql` dosyasını çalıştırın (tabloları oluşturur)

### 1. SQL Server Management Studio (SSMS) veya Azure Data Studio'yu açın

### 2. Kullanıcı İzinlerini Verin (ÖNCE BUNU YAPIN!)

**`fix_database.sql` dosyasını çalıştırın:**

1. SSMS'de `fix_database.sql` dosyasını açın
2. Tüm içeriği seçin (Ctrl+A)
3. Execute (F5) tuşuna basın
4. "İşlem tamamlandı!" mesajını görmelisiniz

Bu script:
- Veritabanını oluşturur (yoksa)
- Mevcut Windows kullanıcınıza erişim izni verir
- db_owner rolü verir (tam yetki)

### 3. Veritabanını Oluşturun (Eğer fix_database.sql çalıştırmadıysanız)

```sql
CREATE DATABASE RandevumDatabase;
GO
USE RandevumDatabase;
GO
```

### 4. Tabloları Oluşturun

`database.sql` dosyasındaki tüm SQL kodlarını çalıştırın:

1. SSMS'de `database.sql` dosyasını açın
2. Tüm içeriği seçin (Ctrl+A)
3. Execute (F5) tuşuna basın

### 4. Bağlantı Kontrolü

`appsettings.json` dosyasındaki connection string'in doğru olduğundan emin olun:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=RandevumDatabase;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  }
}
```

### 5. Alternatif: SQL Server Express Kullanıyorsanız

Eğer SQL Server Express kullanıyorsanız, connection string'i şu şekilde değiştirin:

```json
"DefaultConnection": "Server=.\\SQLEXPRESS;Database=RandevumDatabase;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

### 6. Uygulamayı Yeniden Başlatın

Veritabanı tablolarını oluşturduktan sonra uygulamayı yeniden başlatın.

## Hata Mesajları ve Çözümleri

- **"Invalid object name 'randevu'"** → Tablolar oluşturulmamış. `database.sql` dosyasını çalıştırın.
- **"Cannot open database"** → Kullanıcı izinleri yok. **ÖNCE** `fix_database.sql` dosyasını çalıştırın.
- **"Login failed"** → Kullanıcı izinleri yok. `fix_database.sql` dosyasını çalıştırın.
- **"The login failed"** → Windows Authentication sorunu. `fix_database.sql` dosyasını çalıştırın.

## Test

Veritabanının doğru çalıştığını test etmek için:

```sql
USE RandevumDatabase;
SELECT * FROM kullanici;
SELECT * FROM personel;
SELECT * FROM hizmet;
SELECT * FROM randevu;
```

Bu sorgular hata vermeden çalışmalı.

