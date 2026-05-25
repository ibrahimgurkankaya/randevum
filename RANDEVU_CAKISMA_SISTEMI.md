# Randevu Çakışma Sistemi Dokümantasyonu

## Özellikler

### 1. Hizmet Süre Yönetimi
- Her hizmet için süre (dakika) tanımlanabilir
- Varsayılan süre: 30 dakika
- Minimum süre: 5 dakika
- Maksimum süre: 480 dakika (8 saat)

### 2. Otomatik Çakışma Kontrolü
- Aynı gün, aynı personel için çakışma kontrolü
- Randevu saatleri çakıştığında uyarı gösterilir
- Çakışma durumunda randevu oluşturulamaz

### 3. Kullanıcı Bildirimleri
- Çakışma durumunda açıklayıcı hata mesajı
- Hizmet süresi bilgisi gösterilir
- Randevu başlangıç ve bitiş saati gösterilir

## Yapılan Değişiklikler

### 1. Model Güncellemeleri

#### Service Model
- `DurationMinutes` (int) alanı eklendi
- Validation: 5-480 dakika arası

### 2. Veritabanı Değişiklikleri

#### SQL Script: `add_duration_column.sql`
```sql
ALTER TABLE hizmet
ADD sure_dakika INT NOT NULL DEFAULT 30;
```

**ÖNEMLİ:** Bu script'i SQL Server Management Studio'da çalıştırın!

### 3. Service Katmanı Güncellemeleri

#### ServiceService
- `GetServiceDuration(string serviceName)`: Hizmet süresini getirir
- `MapToService()`: Süre bilgisini okur (geriye dönük uyumluluk için varsayılan 30 dakika)
- `AddService()` ve `UpdateService()`: Süre bilgisini kaydeder

#### AppointmentService
- `HasConflict()`: Çakışma kontrolü yapar
- `GetAvailableTimes()`: Müsait saatleri getirir (gelecekte kullanılabilir)

### 4. Controller Güncellemeleri

#### HomeController
- `CreateAppointment` POST metodunda çakışma kontrolü eklendi
- Hizmet süresi alınarak çakışma kontrolü yapılıyor
- Çakışma durumunda kullanıcıya detaylı hata mesajı gösteriliyor

### 5. View Güncellemeleri

#### CreateService.cshtml
- Süre (dakika) input alanı eklendi
- Row layout ile fiyat ve süre yan yana gösteriliyor

#### EditService.cshtml
- Süre alanı eklendi (CreateService ile aynı)

#### CreateAppointment.cshtml
- Hizmet seçildiğinde süre bilgisi gösteriliyor
- JavaScript ile dinamik süre gösterimi
- Hizmet listesinde süre bilgisi gösteriliyor: "Hizmet Adı - Fiyat (30 dk)"

## Kullanım

### 1. Veritabanı Güncellemesi

**ADIM 1:** SQL Server Management Studio'yu açın

**ADIM 2:** `add_duration_column.sql` dosyasını çalıştırın

**ADIM 3:** Mevcut hizmetlerin sürelerini güncelleyin (isteğe bağlı):
```sql
UPDATE hizmet SET sure_dakika = 30 WHERE ad LIKE '%Saç Kesimi%';
UPDATE hizmet SET sure_dakika = 60 WHERE ad LIKE '%Saç Boyama%';
UPDATE hizmet SET sure_dakika = 15 WHERE ad LIKE '%Sakal Tıraşı%';
```

### 2. Yeni Hizmet Ekleme

1. Admin Panel → Hizmet Yönetimi → Yeni Hizmet Ekle
2. Hizmet adı, fiyat ve **süre (dakika)** girin
3. Kaydet

### 3. Randevu Oluşturma

1. Kullanıcı randevu oluşturma sayfasına gider
2. Hizmet seçer (süre bilgisi otomatik gösterilir)
3. Tarih, saat ve personel seçer
4. Sistem otomatik olarak çakışma kontrolü yapar:
   - **Çakışma yoksa:** Randevu oluşturulur
   - **Çakışma varsa:** Hata mesajı gösterilir, randevu oluşturulamaz

## Çakışma Kontrolü Mantığı

### Çakışma Durumları

Bir randevu aşağıdaki durumlarda çakışma sayılır:

1. **Yeni randevu başlangıcı mevcut randevu içinde:**
   - Mevcut: 15:00-15:30
   - Yeni: 15:15-15:45 → **ÇAKIŞMA**

2. **Yeni randevu bitişi mevcut randevu içinde:**
   - Mevcut: 15:00-15:30
   - Yeni: 14:45-15:15 → **ÇAKIŞMA**

3. **Yeni randevu mevcut randevuyu tamamen kapsıyor:**
   - Mevcut: 15:00-15:30
   - Yeni: 14:30-16:00 → **ÇAKIŞMA**

### Örnek Senaryolar

#### Senaryo 1: Başarılı Randevu
- Mevcut randevu: 15:00-15:30 (30 dk)
- Yeni randevu: 15:30-16:00 (30 dk)
- **Sonuç:** ✅ Çakışma yok, randevu oluşturulabilir

#### Senaryo 2: Çakışma
- Mevcut randevu: 15:00-15:30 (30 dk)
- Yeni randevu: 15:15-15:45 (30 dk)
- **Sonuç:** ❌ Çakışma var, randevu oluşturulamaz

#### Senaryo 3: Farklı Personel
- Personel A: 15:00-15:30 randevusu var
- Personel B: 15:00-15:30 randevu almak istiyor
- **Sonuç:** ✅ Çakışma yok (farklı personel)

## Hata Mesajları

### Çakışma Hatası
```
Seçilen saatte (15:15 - 15:45) bu personel için başka bir randevu mevcut. 
Lütfen farklı bir saat seçiniz.
```

### Başarılı Randevu
```
Randevunuz başarıyla oluşturuldu! 
Tarih: 20.12.2024 Saat: 15:00 - 15:30
```

## Teknik Detaylar

### SQL Sorgusu
Çakışma kontrolü için kullanılan SQL sorgusu:
```sql
SELECT randevu_saati, 
       CAST(randevu_saati AS TIME) as start_time,
       DATEADD(MINUTE, 
           COALESCE((SELECT sure_dakika FROM hizmet WHERE ad = r.hizmet_turu), 30), 
           CAST(randevu_saati AS TIME)
       ) as end_time
FROM randevu r
WHERE CAST(randevu_tarihi AS DATE) = @RandevuTarihi
  AND personel = @Personel
  AND durum != 'İptal Edildi'
```

### Performans
- İndeksler: `randevu_tarihi`, `personel`, `durum` kolonlarında
- Subquery: Hizmet süresini almak için (COALESCE ile varsayılan 30 dakika)

## Gelecek İyileştirmeler

1. **Müsait Saat Gösterimi:** Kullanıcıya müsait saatleri gösterme
2. **15 Dakika Aralık:** Randevu saatlerini 15 dakika aralıklarla sınırlama
3. **Çalışma Saatleri:** Personel bazlı çalışma saatleri tanımlama
4. **Öğle Arası:** Öğle arası saatlerini hariç tutma

## Test Senaryoları

1. ✅ Aynı gün, aynı personel, çakışan saat → Hata
2. ✅ Aynı gün, aynı personel, çakışmayan saat → Başarılı
3. ✅ Farklı personel, aynı saat → Başarılı
4. ✅ Farklı gün, aynı personel, aynı saat → Başarılı
5. ✅ İptal edilmiş randevu ile çakışma → Başarılı (çakışma sayılmaz)

## Sorun Giderme

### Sorun: "sure_dakika kolonu bulunamadı"
**Çözüm:** `add_duration_column.sql` script'ini çalıştırın

### Sorun: Çakışma kontrolü çalışmıyor
**Kontrol:**
1. Veritabanında `sure_dakika` kolonu var mı?
2. Hizmet kayıtlarında süre bilgisi var mı?
3. SQL Server loglarını kontrol edin

### Sorun: Eski hizmetlerde süre gösterilmiyor
**Çözüm:** Hizmetleri düzenleyip süre bilgisi ekleyin







