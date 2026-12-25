namespace BlazorApp1.Models;

// OOP Entity (Varlık) Sınıfı: Veritabanındaki "Products" tablosunun her bir satırını temsil eder.
// sealed anahtar kelimesi gereksiz kalıtımı önler; özellikler (Properties) kapsülleme sağlar.
public sealed class Product
{
    public int Id { get; set; }                          // Birincil Anahtar (Primary Key, otomatik artan)
    public string Name { get; set; } = "";               // Ürün adı
    public string Brand { get; set; } = "";              // Marka adı
    public string Barcode { get; set; } = "";            // EAN/UPC barkod numarası
    public string Ingredients { get; set; } = "";        // İçindekiler metni
    public string Assessment { get; set; } = "Bilgi bekleniyor"; // Ön değerlendirme durumu
    public string Note { get; set; } = "";               // Açıklama / risk notu
    public string Source { get; set; } = "";             // Bilginin kaynağı (Demo / Üretici beyanı)
}
