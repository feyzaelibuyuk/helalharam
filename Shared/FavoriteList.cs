using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace HelalRehber.Shared;

public sealed record FavoriteItem(string Kind, string Id, string Name, string Brand, string ListTag = FavoriteList.TagSafe)
{
    [JsonIgnore]
    public string Key => Kind + ":" + Id;
    [JsonIgnore]
    public string Url => Kind == "catalog" ? "/products/" + Id : "/off?barcode=" + Id;
}

public static class FavoriteList
{
    public const int Limit = 20;
    public const string TagSafe = "safe";
    public const string TagUncertain = "uncertain";

    public static string NormalizeTag(string? tag) => (tag ?? "").Trim().ToLowerInvariant() == TagUncertain
        ? TagUncertain
        : TagSafe;

    public static string NormalizeFilter(string? filter) => (filter ?? "").Trim().ToLowerInvariant() switch
    {
        TagSafe => TagSafe,
        TagUncertain => TagUncertain,
        _ => ""
    };

    public static bool Valid(string kind, string id) => kind == "catalog"
        ? int.TryParse(id, out var number) && number > 0 && number.ToString() == id
        : kind == "off" && Regex.IsMatch(id, "\\A(?:[0-9]{8}|[0-9]{12}|[0-9]{13}|[0-9]{14})\\z");

    public static List<FavoriteItem> Read(string? json)
    {
        try
        {
            return (JsonSerializer.Deserialize<List<FavoriteItem>>(json ?? "[]") ?? [])
                .Where(x => x is not null && x.Kind is not null && x.Id is not null && Valid(x.Kind, x.Id))
                .Select(Clean).DistinctBy(x => x.Key).Take(Limit).ToList();
        }
        catch (JsonException) { return []; }
    }

    public static FavoriteItem Clean(FavoriteItem item) => item with
    {
        Name = Trim(item.Name, 70),
        Brand = Trim(item.Brand, 40),
        ListTag = NormalizeTag(item.ListTag)
    };

    private static string Trim(string? value, int length) => (value ?? "").Length > length ? value![..length] : value ?? "";

    public static bool Add(List<FavoriteItem> items, FavoriteItem item)
    {
        if (!Valid(item.Kind, item.Id)) return false;
        var clean = Clean(item);
        var index = items.FindIndex(x => x.Key == clean.Key);
        if (index >= 0)
        {
            var updated = new List<FavoriteItem>(items) { [index] = clean };
            if (JsonSerializer.Serialize(updated).Length > 4000) return false;
            items[index] = clean;
            return true;
        }
        if (items.Count >= Limit) return false;
        var candidate = new List<FavoriteItem>(items);
        candidate.Insert(0, clean);
        if (JsonSerializer.Serialize(candidate).Length > 4000) return false;
        items.Insert(0, clean);
        return true;
    }

    public static bool SetTag(List<FavoriteItem> items, string kind, string id, string tag)
    {
        if (!Valid(kind, id)) return false;
        var index = items.FindIndex(x => x.Kind == kind && x.Id == id);
        if (index < 0) return false;
        var clean = items[index] with { ListTag = NormalizeTag(tag) };
        var candidate = new List<FavoriteItem>(items) { [index] = clean };
        if (JsonSerializer.Serialize(candidate).Length > 4000) return false;
        items[index] = clean;
        return true;
    }

    public static List<FavoriteItem> Filter(IEnumerable<FavoriteItem> items, string? filter)
    {
        var normalized = NormalizeFilter(filter);
        return normalized.Length == 0 ? items.ToList() : items.Where(x => NormalizeTag(x.ListTag) == normalized).ToList();
    }
}
