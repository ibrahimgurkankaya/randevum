# Alternatif Connection String'ler

Eğer hala "Cannot open database" hatası alıyorsanız, connection string'inizi değiştirmeyi deneyin.

## Mevcut Connection String
```json
"Server=(localdb)\\mssqllocaldb;Database=RandevumDatabase;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

## Alternatif 1: SQL Server Express (Eğer LocalDB çalışmıyorsa)
```json
"Server=.\\SQLEXPRESS;Database=RandevumDatabase;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

## Alternatif 2: Local Server (Default Instance)
```json
"Server=localhost;Database=RandevumDatabase;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

## Alternatif 3: SQL Server Authentication (Kullanıcı adı/şifre ile)
```json
"Server=(localdb)\\mssqllocaldb;Database=RandevumDatabase;User Id=sa;Password=YourPassword;TrustServerCertificate=True"
```

## Alternatif 4: Integrated Security (Açıkça belirtilmiş)
```json
"Server=(localdb)\\mssqllocaldb;Database=RandevumDatabase;Integrated Security=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

## Hangi Connection String'i Kullanmalıyım?

1. **LocalDB kullanıyorsanız:** Mevcut connection string doğru
2. **SQL Server Express kullanıyorsanız:** Alternatif 1'i kullanın
3. **SQL Server kullanıyorsanız:** Alternatif 2'yi kullanın
4. **Hala çalışmıyorsa:** `test_connection.sql` dosyasını çalıştırıp sonuçları kontrol edin

## Connection String'i Değiştirme

1. `appsettings.json` dosyasını açın
2. `DefaultConnection` değerini yukarıdaki alternatiflerden biriyle değiştirin
3. `appsettings.Development.json` dosyasını da aynı şekilde güncelleyin
4. Uygulamayı yeniden başlatın






