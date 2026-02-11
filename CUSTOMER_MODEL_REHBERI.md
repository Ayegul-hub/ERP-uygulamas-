# Customer Model Rehberi – ERP Projesi

## 1. Customer Model Nedir?

**Customer (Müşteri)** modeli, ERP’de müşteri bilgilerini tutan **Domain Entity** sınıfıdır. Veritabanında `Customers` tablosuna karşılık gelir.

### Entity tanımı (`ERPServer.Domain/Entities/Customer.cs`)

```csharp
public sealed class Customer : Entity
{
    public string Name { get; set; }           // Müşteri adı
    public string TaxDepartment { get; set; }  // Vergi dairesi
    public string TaxNumber { get; set; }      // Vergi numarası (11 hane)
    public string City { get; set; }           // İl
    public string Town { get; set; }           // İlçe
    public string FullAddress { get; set; }    // Tam adres
}
```

- **Entity** base sınıfından türer → `Id` (Guid) otomatik gelir.
- **CustomerConfiguration** ile `TaxNumber` alanı veritabanında `varchar(11)` olarak yapılandırılmıştır.

---

## 2. Nerede Kullanılmış?

| Katman | Dosya / Yer | Kullanım |
|--------|-------------|----------|
| **Domain** | `Customer.cs` | Entity tanımı |
| **Domain** | `Order.cs` | `CustomerId`, `Customer` navigation property (Sipariş → Müşteri) |
| **Domain** | `Invoice.cs` | `CustomerId`, `Customer` navigation property (Fatura → Müşteri) |
| **Domain** | `ICustomerRepository.cs` | Müşteri veri erişim arayüzü |
| **Infrastructure** | `ApplicationDbContext.cs` | `DbSet<Customer> Customers` |
| **Infrastructure** | `CustomerConfiguration.cs` | EF Core entity konfigürasyonu |
| **Infrastructure** | `CustomerRepository.cs` | Repository implementasyonu |
| **Infrastructure** | Migrations | `Customers` tablosu ve ilişkiler |
| **Application** | `CreateCustomerCommand` / Handler | Müşteri oluşturma (CQRS) |
| **Application** | `UpdateCustomerCommand` / Handler | Müşteri güncelleme |
| **Application** | `DeleteCustomerByIdCommand` / Handler | Müşteri silme |
| **Application** | `GetAllCustomerQuery` / Handler | Tüm müşterileri listeleme |
| **Application** | `MappingProfile.cs` | CreateCustomerCommand / UpdateCustomerCommand → Customer mapping |
| **Application** | Order/Invoice handler’ları | Sipariş ve fatura listelerinde `Include(p => p.Customer)` ile müşteri bilgisi |
| **WebAPI** | `CustomersController.cs` | Müşteri CRUD API uçları |

Özet: Customer hem **tek başına** (müşteri ekleme/listeleme/güncelleme/silme) hem de **Order** ve **Invoice** ile **ilişkili** (her sipariş ve fatura bir müşteriye bağlı) kullanılıyor.

---

## 3. Neden Önemli?

1. **İş mantığının merkezinde:** Sipariş ve faturalar müşteriye bağlı; müşteri olmadan sipariş/fatura anlamlı değil.
2. **Veri bütünlüğü:** `CustomerId` foreign key ile Order ve Invoice’ta tutuluyor; ilişkiler veritabanı seviyesinde korunuyor.
3. **CQRS/MediatR:** Tüm işlemler Command/Query ve Handler’lar üzerinden yapılıyor; Controller sadece MediatR’a istek gönderiyor.
4. **Clean Architecture:** Domain’de entity, Application’da use case’ler, Infrastructure’da veritabanı ve repository ayrımı net.

---

## 4. Bilmen Gereken Komutlar

### Proje ve çalıştırma

```powershell
# Çözümü derle
dotnet build

# WebAPI projesini çalıştır (ERPServer klasöründeyken)
dotnet run --project ERPServer.WebAPI

# Belirli projeyi çalıştır
dotnet run --project c:\Users\HP\Desktop\ERP.Udemy-main\ERP.Udemy-main\ERPServer\ERPServer.WebAPI
```

### Entity Framework Core – Migration

Migration’lar **Infrastructure** projesinde olduğu için `--project` ve `--startup-project` gerekir.

```powershell
# Çalışma dizini: ERPServer (solution klasörü)
cd c:\Users\HP\Desktop\ERP.Udemy-main\ERP.Udemy-main\ERPServer

# Yeni migration ekle (Customer veya başka entity değişikliği sonrası)
dotnet ef migrations add MigrationAdi --project ERPServer.Infrastructure --startup-project ERPServer.WebAPI

# Veritabanını migration’lara göre güncelle
dotnet ef database update --project ERPServer.Infrastructure --startup-project ERPServer.WebAPI

# Migration listesini göster
dotnet ef migrations list --project ERPServer.Infrastructure --startup-project ERPServer.WebAPI

# Son migration’ı geri al (veritabanı bir önceki migration’a döner)
dotnet ef database update OncekiMigrationAdi --project ERPServer.Infrastructure --startup-project ERPServer.WebAPI

# Son migration’ı kaldır (sadece kodu siler, veritabanına dokunmaz)
dotnet ef migrations remove --project ERPServer.Infrastructure --startup-project ERPServer.WebAPI
```

### Paket ve araçlar

```powershell
# Tüm projelerde paketleri geri yükle
dotnet restore

# EF Core global tool (migrations için gerekebilir)
dotnet tool install --global dotnet-ef

# Güncellemek için
dotnet tool update --global dotnet-ef
```

### Test ve temizlik

```powershell
# Testleri çalıştır (test projesi varsa)
dotnet test

# Build çıktılarını temizle
dotnet clean
```

### Özet komut listesi (Customer/ERP için)

| Amaç | Komut |
|------|--------|
| Projeyi derle | `dotnet build` |
| API’yi çalıştır | `dotnet run --project ERPServer.WebAPI` |
| Yeni migration | `dotnet ef migrations add Adi --project ERPServer.Infrastructure --startup-project ERPServer.WebAPI` |
| DB güncelle | `dotnet ef database update --project ERPServer.Infrastructure --startup-project ERPServer.WebAPI` |
| Migration listele | `dotnet ef migrations list --project ERPServer.Infrastructure --startup-project ERPServer.WebAPI` |
| Son migration’ı kaldır | `dotnet ef migrations remove --project ERPServer.Infrastructure --startup-project ERPServer.WebAPI` |
| EF tool kur | `dotnet tool install --global dotnet-ef` |

Bu rehber, Customer modelinin ne olduğunu, nerede kullanıldığını, neden önemli olduğunu ve projede sık kullanacağın komutları tek yerde toplar.
