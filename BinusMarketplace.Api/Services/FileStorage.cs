namespace BinusMarketplace.Api.Services;

/// <summary>Menyimpan gambar sebagai file fisik di wwwroot/uploads.</summary>
public class FileStorage
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png" };
    public const long MaxImageBytes = 5 * 1024 * 1024;

    private readonly string _uploadRoot;

    public FileStorage(IWebHostEnvironment env)
    {
        var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
        _uploadRoot = Path.Combine(webRoot, "uploads");
        Directory.CreateDirectory(_uploadRoot);
    }

    public static bool IsAllowedImage(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        return AllowedExtensions.Contains(ext);
    }

    public async Task<string> SaveAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var name = $"{Guid.NewGuid():N}{ext}";
        var full = Path.Combine(_uploadRoot, name);
        await using var stream = File.Create(full);
        await file.CopyToAsync(stream);
        return $"/uploads/{name}";
    }

    public void Delete(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return;
        if (relativePath.StartsWith("/uploads/seed/")) return; // aset seed tidak dihapus
        var name = Path.GetFileName(relativePath);
        var full = Path.Combine(_uploadRoot, name);
        if (File.Exists(full)) File.Delete(full);
    }
}
