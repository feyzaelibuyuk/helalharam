using BlazorApp1.Data;
using BlazorApp1.Models;
using Microsoft.EntityFrameworkCore;

namespace BlazorApp1.Services;

public static class CatalogSetup
{
    public static async Task InitializeAsync(AppDbContext db)
    {
        // SQL Server kullanıldığında tüm 12 tablo EnsureCreatedAsync ile otomatik oluşur.
        // SQLite'ta ise önceden var olan .db dosyasına yeni tablo eklemek için aşağıdaki sorgu çalışır.
        if (db.Database.IsSqlite())
        {
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TABLE IF NOT EXISTS "ProductMetadata" (
                    "ProductId" INTEGER NOT NULL PRIMARY KEY,
                    "Category" TEXT NOT NULL DEFAULT '',
                    "CountryCode" TEXT NOT NULL DEFAULT '',
                    "IngredientsLanguage" TEXT NOT NULL DEFAULT '',
                    "OriginalIngredients" TEXT NOT NULL DEFAULT '',
                    "SourceUrl" TEXT NOT NULL DEFAULT '',
                    "LastCheckedUtc" TEXT NULL,
                    "IsVerified" INTEGER NOT NULL DEFAULT 0,
                    "IsDemo" INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE CASCADE
                );
                """);
        }
        const string source = "Demo kayıt; üretici bilgisiyle doğrulanmadı.";
        var demoDefinitions = new[]
        {
            (Barcode: "8690000000011", Category: "Çikolata"),
            (Barcode: "8690000000028", Category: "Yoğurt"),
            (Barcode: "8690000000035", Category: "Kraker"),
            (Barcode: "DEMO-CHOCO-TR", Category: "Çikolata"),
            (Barcode: "DEMO-YOGURT-TR", Category: "Yoğurt")
        };
        foreach (var definition in demoDefinitions)
        {
            var product = await db.Products.FirstOrDefaultAsync(p => p.Barcode == definition.Barcode && p.Source == source);
            if (product is null && definition.Barcode.StartsWith("DEMO-"))
            {
                product = new Product
                {
                    Name = definition.Category == "Çikolata" ? "Örnek Sade Çikolata" : "Örnek Sade Yoğurt",
                    Brand = "Örnek Marka", Barcode = definition.Barcode,
                    Ingredients = definition.Category == "Çikolata" ? "Kakao kitlesi, kakao yağı, şeker." : "Süt, yoğurt kültürü.",
                    Assessment = "Yetersiz bilgi", Source = source,
                    Note = "Alternatif akışını göstermek için kurgu kayıt. Gerçek uygunluk ve sertifika bilgisi doğrulanmadı."
                };
                db.Products.Add(product);
                await db.SaveChangesAsync();
            }
            if (product is null || await db.ProductMetadata.AnyAsync(m => m.ProductId == product.Id)) continue;
            db.ProductMetadata.Add(new ProductMetadata
            {
                ProductId = product.Id, Category = definition.Category, CountryCode = "TR",
                IngredientsLanguage = "tr", OriginalIngredients = product.Ingredients, IsDemo = true
            });
            await db.SaveChangesAsync();
        }
    }
}

// Yönetici Ürün Ekleme / Güncelleme formu için veri taşıma modeli (DTO)
public sealed class ProductEditInput
{
    public string Name { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Barcode { get; set; } = "";
    public string Category { get; set; } = "";
    public string CountryCode { get; set; } = "TR";
    public string Ingredients { get; set; } = "";
    public string Assessment { get; set; } = "Bilgi bekleniyor";
    public string Note { get; set; } = "";
    public string Source { get; set; } = "Yönetici demo kaydı; resmî sertifika değildir.";
}

// ============================================================================
// OOP Soyutlama (Custom Interface): Ürün Kataloğu Sözleşmesi (CRUD)
// Bağımlılık Enjeksiyonu (DI) ile Blazor sayfaları ve REST API uç noktaları
// somut sınıf yerine bu arayüze bağımlıdır (Gevşek Bağlılık / Loose Coupling).
// ============================================================================
public interface IProductCatalog
{
    Task<List<ProductRecord>> SearchAsync(string? query, string? country = null, bool exactBarcode = false);
    Task<ProductDetail?> GetDetailAsync(int id);
    Task<int> CreateAsync(ProductEditInput input);
    Task<bool> UpdateAsync(int id, ProductEditInput input);
    Task<bool> DeleteAsync(int id);
}

// ============================================================================
// Ürün Kataloğu Servisi (Veritabanı Sorgulama ve Alternatif Öneri Mantığı)
// OOP Arayüz Uygulama: IProductCatalog sözleşmesini uygular.
// OOP Soyutlama & DI: Somut bağlantı yerine IDbContextFactory<AppDbContext> arayüzünü alır.
// ============================================================================
public sealed class ProductCatalog(IDbContextFactory<AppDbContext> factory) : IProductCatalog
{
    public static bool ValidCountry(string? country) => string.IsNullOrWhiteSpace(country) ||
        (country.Trim().Length == 2 && country.Trim().All(c => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z'));

    // SQL LEFT JOIN karşılığı: Products tablosunu ProductMetadata tablosuyla birleştirir.
    private static IQueryable<ProductRecord> Records(AppDbContext db) =>
        from p in db.Products.AsNoTracking()
        join info in db.ProductMetadata.AsNoTracking() on p.Id equals info.ProductId into metadata
        from m in metadata.DefaultIfEmpty()
        select new ProductRecord
        {
            Id = p.Id, Name = p.Name, Brand = p.Brand, Barcode = p.Barcode,
            Ingredients = p.Ingredients, Assessment = p.Assessment, Note = p.Note, Source = p.Source,
            Category = m == null ? "" : m.Category, CountryCode = m == null ? "" : m.CountryCode,
            IngredientsLanguage = m == null ? "" : m.IngredientsLanguage,
            OriginalIngredients = m == null ? "" : m.OriginalIngredients,
            SourceUrl = m == null ? "" : m.SourceUrl, LastCheckedUtc = m == null ? null : m.LastCheckedUtc,
            IsVerified = m != null && m.IsVerified, IsDemo = m != null && m.IsDemo
        };
    public async Task<List<ProductRecord>> SearchAsync(string? query, string? country = null, bool exactBarcode = false)
    {
        await using var db = await factory.CreateDbContextAsync();
        var records = Records(db);
        var term = query?.Trim() ?? "";
        var market = country?.Trim().ToUpperInvariant() ?? "";
        if (market.Length > 0) records = records.Where(p => p.CountryCode == market);
        if (term.Length > 0)
            records = exactBarcode ? records.Where(p => p.Barcode == term) :
                records.Where(p => p.Name.Contains(term) || p.Brand.Contains(term) || p.Barcode.Contains(term) || p.Ingredients.Contains(term));
        return await records.OrderBy(p => p.Name).ThenBy(p => p.Id).ToListAsync();
    }

    // Ürün detayı + aynı kategori ve ülkedeki en fazla 5 alternatif ürünü getirir.
    public async Task<ProductDetail?> GetDetailAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        var product = await Records(db).FirstOrDefaultAsync(p => p.Id == id);
        if (product is null) return null;
        var alternatives = new List<ProductAlternative>();
        if (product.Category.Length > 0 && product.CountryCode.Length > 0)
        {
            var candidates = await Records(db).Where(p => p.Id != id &&
                p.Category == product.Category && p.CountryCode == product.CountryCode).OrderBy(p => p.Name).ToListAsync();
            foreach (var candidate in candidates)
            {
                if (product.IsDemo && candidate.IsDemo && candidate.Barcode.StartsWith("DEMO-"))
                    alternatives.Add(new(candidate, "Aynı kategori ve ülke için kurgu alternatif örneği; uygunluğu doğrulanmadı."));
                else if (!product.IsDemo && !candidate.IsDemo && candidate.Assessment == "Uygun" &&
                    candidate.IsVerified && candidate.LastCheckedUtc is not null &&
                    candidate.LastCheckedUtc <= DateTime.UtcNow &&
                    Uri.TryCreate(candidate.SourceUrl, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
                    alternatives.Add(new(candidate, "Aynı kategori ve ülke; kaynaklı değerlendirmesi uygun olarak doğrulanmış."));
            }
        }
        return new(product, alternatives.Take(5).ToList(), product.IsDemo
            ? "Demo alternatifleri gerçek ürün tavsiyesi değildir. Henüz doğrulanmış katalog bağlantısı yok."
            : alternatives.Count == 0 ? "Bu kategori ve ülke için doğrulanmış uygun alternatif bulunamadı."
            : "Alternatifler seçili helal profili için kayıtlı değerlendirmelere dayanır; sertifika yerine geçmez.");
    }

    // SQL INSERT: Products ve ilişkili ProductMetadata tablolarına yeni ürün ekler.
    public async Task<int> CreateAsync(ProductEditInput input)
    {
        await using var db = await factory.CreateDbContextAsync();
        var product = new Product
        {
            Name = input.Name.Trim(),
            Brand = input.Brand.Trim(),
            Barcode = input.Barcode.Trim(),
            Ingredients = input.Ingredients.Trim(),
            Assessment = string.IsNullOrWhiteSpace(input.Assessment) ? "Bilgi bekleniyor" : input.Assessment.Trim(),
            Note = input.Note.Trim(),
            Source = string.IsNullOrWhiteSpace(input.Source) ? "Yönetici demo kaydı; resmî sertifika değildir." : input.Source.Trim()
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var country = ValidCountry(input.CountryCode) ? input.CountryCode.Trim().ToUpperInvariant() : "TR";
        db.ProductMetadata.Add(new ProductMetadata
        {
            ProductId = product.Id,
            Category = input.Category.Trim(),
            CountryCode = country.Length == 0 ? "TR" : country,
            IngredientsLanguage = "tr",
            OriginalIngredients = product.Ingredients,
            IsDemo = true
        });
        await db.SaveChangesAsync();
        return product.Id;
    }

    // SQL UPDATE: Mevcut ürün kaydını ve metadata bilgilerini günceller.
    public async Task<bool> UpdateAsync(int id, ProductEditInput input)
    {
        await using var db = await factory.CreateDbContextAsync();
        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == id);
        if (product is null) return false;

        product.Name = input.Name.Trim();
        product.Brand = input.Brand.Trim();
        product.Barcode = input.Barcode.Trim();
        product.Ingredients = input.Ingredients.Trim();
        product.Assessment = string.IsNullOrWhiteSpace(input.Assessment) ? "Bilgi bekleniyor" : input.Assessment.Trim();
        product.Note = input.Note.Trim();
        product.Source = string.IsNullOrWhiteSpace(input.Source) ? product.Source : input.Source.Trim();

        var country = ValidCountry(input.CountryCode) ? input.CountryCode.Trim().ToUpperInvariant() : "TR";
        var meta = await db.ProductMetadata.SingleOrDefaultAsync(m => m.ProductId == id);
        if (meta is null)
        {
            db.ProductMetadata.Add(new ProductMetadata
            {
                ProductId = id,
                Category = input.Category.Trim(),
                CountryCode = country.Length == 0 ? "TR" : country,
                IngredientsLanguage = "tr",
                OriginalIngredients = product.Ingredients,
                IsDemo = true
            });
        }
        else
        {
            meta.Category = input.Category.Trim();
            meta.CountryCode = country.Length == 0 ? "TR" : country;
            meta.OriginalIngredients = product.Ingredients;
        }

        await db.SaveChangesAsync();
        return true;
    }

    // SQL DELETE: Ürünü siler (ProductMetadata Foreign Key ON DELETE CASCADE ile otomatik silinir).
    public async Task<bool> DeleteAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        var product = await db.Products.SingleOrDefaultAsync(p => p.Id == id);
        if (product is null) return false;
        db.Products.Remove(product);
        await db.SaveChangesAsync();
        return true;
    }
}
