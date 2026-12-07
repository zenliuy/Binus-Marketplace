using BinusMarketplace.Api.Data;
using BinusMarketplace.Api.Models;
using BinusMarketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BinusMarketplace.Api.Controllers;

[Authorize]
[Route("api/v1/products")]
public class ProductsController : ApiControllerBase
{
    private const int MaxListItems = 30;     // batas data teratas pada pencarian/listing
    private const int MaxImages = 10;
    private const int MaxCommentLength = 500;
    private const int MaxDescriptionLength = 2000;

    private readonly AppDbContext _db;
    private readonly FileStorage _files;

    public ProductsController(AppDbContext db, FileStorage files)
    {
        _db = db;
        _files = files;
    }

    // ---------- LIST ----------
    // scope=mine   -> barang milik user (termasuk yang SOLD)
    // scope=market -> barang user lain yang belum SOLD
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string scope = "market", [FromQuery] string? search = null,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 8)
    {
        var uid = CurrentUserId;
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxListItems);

        IQueryable<Product> q = _db.Products.AsNoTracking();
        q = scope == "mine"
            ? q.Where(p => p.SellerId == uid)
            : q.Where(p => p.SellerId != uid && !p.IsSold);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(p => p.Name.Contains(s));
        }

        var top = await q
            .OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            .Take(MaxListItems)
            .Select(p => new
            {
                p.Id, p.Name, p.Price, p.IsSold,
                Thumb = p.Images.OrderBy(i => i.SortOrder).Select(i => i.ImagePath).FirstOrDefault()
            })
            .ToListAsync();

        var total = top.Count;
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        var items = top.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new ProductListItem(p.Id, p.Name, p.Price, p.IsSold, FileUrl(p.Thumb)))
            .ToList();

        return Ok(new PagedResult<ProductListItem>(items, page, pageSize, total, totalPages));
    }

    // ---------- DETAIL ----------
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var detail = await BuildDetail(id);
        return detail == null ? Fail(404, "Produk tidak ditemukan") : Ok(detail);
    }

    private async Task<ProductDetailDto?> BuildDetail(int id)
    {
        var uid = CurrentUserId;
        var p = await _db.Products.AsNoTracking()
            .Include(x => x.Images).Include(x => x.Seller)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return null;

        var isOwner = p.SellerId == uid;
        if (p.IsSold && !isOwner) return null; // produk SOLD tidak tampil untuk pembeli

        var images = p.Images.OrderBy(i => i.SortOrder)
            .Select(i => new ImageDto(i.Id, FileUrl(i.ImagePath)!)).ToList();
        var seller = isOwner ? null
            : new SellerDto(p.Seller.Id, p.Seller.DisplayName, FileUrl(p.Seller.AvatarPath), p.Seller.LastActiveAt);

        return new ProductDetailDto(p.Id, p.Name, p.Price, p.Description, p.IsSold, isOwner, images, seller, p.CreatedAt);
    }

    // ---------- CREATE ----------
    [HttpPost]
    public async Task<IActionResult> Create([FromForm] ProductForm f)
    {
        var files = f.Images ?? new List<IFormFile>();
        var errors = ValidateForm(f, out var price);
        var imgError = ValidateImages(files, 0);
        if (imgError != null) errors["images"] = imgError;
        if (errors.Count > 0) return Invalid("Data produk tidak valid.", errors);

        var product = new Product
        {
            SellerId = CurrentUserId,
            Name = f.Name!.Trim(),
            Price = price,
            Description = f.Description!.Trim()
        };

        var order = 0;
        foreach (var file in files)
            product.Images.Add(new ProductImage { ImagePath = await _files.SaveAsync(file), SortOrder = order++ });

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        return Created($"/api/v1/products/{product.Id}", new { id = product.Id });
    }

    // ---------- UPDATE ----------
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromForm] ProductForm f)
    {
        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id);
        if (product == null) return Fail(404, "Produk tidak ditemukan");
        if (product.SellerId != CurrentUserId) return Fail(403, "Anda tidak berhak mengubah produk ini");

        var keepIds = (f.KeepImageIds ?? new List<int>()).ToHashSet();
        var keep = product.Images.Where(i => keepIds.Contains(i.Id)).ToList();
        var remove = product.Images.Where(i => !keepIds.Contains(i.Id)).ToList();
        var newFiles = f.Images ?? new List<IFormFile>();

        var errors = ValidateForm(f, out var price);
        var imgError = ValidateImages(newFiles, keep.Count);
        if (imgError != null) errors["images"] = imgError;
        if (errors.Count > 0) return Invalid("Data produk tidak valid.", errors);

        product.Name = f.Name!.Trim();
        product.Price = price;
        product.Description = f.Description!.Trim();
        product.UpdatedAt = DateTime.UtcNow;

        foreach (var img in remove)
        {
            _files.Delete(img.ImagePath);
            _db.ProductImages.Remove(img);
        }

        var order = keep.Count == 0 ? 0 : keep.Max(i => i.SortOrder) + 1;
        foreach (var file in newFiles)
            product.Images.Add(new ProductImage { ImagePath = await _files.SaveAsync(file), SortOrder = order++ });

        await _db.SaveChangesAsync();
        return Ok(await BuildDetail(id));
    }

    // ---------- DELETE ----------
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id);
        if (product == null) return Fail(404, "Produk tidak ditemukan");
        if (product.SellerId != CurrentUserId) return Fail(403, "Anda tidak berhak menghapus produk ini");

        var paths = product.Images.Select(i => i.ImagePath).ToList();
        _db.Products.Remove(product); // gambar, komentar, notifikasi ikut terhapus (ON DELETE CASCADE)
        await _db.SaveChangesAsync();
        foreach (var p in paths) _files.Delete(p);

        return NoContent();
    }

    // ---------- MARK AS SOLD ----------
    [HttpPost("{id:int}/sold")]
    public async Task<IActionResult> MarkAsSold(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product == null) return Fail(404, "Produk tidak ditemukan");
        if (product.SellerId != CurrentUserId) return Fail(403, "Anda tidak berhak mengubah produk ini");

        product.IsSold = true;
        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- COMMENTS ----------
    [HttpGet("{id:int}/comments")]
    public async Task<IActionResult> GetComments(int id)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (product == null || (product.IsSold && product.SellerId != CurrentUserId))
            return Fail(404, "Produk tidak ditemukan");

        var rows = await _db.Comments.AsNoTracking()
            .Where(c => c.ProductId == id)
            .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)
            .Select(c => new { c.Id, c.UserId, c.User.FirstName, c.User.LastName, c.Content, c.CreatedAt })
            .ToListAsync();

        var list = rows.Select(c => new CommentDto(
            c.Id, c.UserId, $"{c.FirstName} {c.LastName}".Trim(),
            c.UserId == product.SellerId, c.Content, c.CreatedAt)).ToList();
        return Ok(list);
    }

    [HttpPost("{id:int}/comments")]
    public async Task<IActionResult> PostComment(int id, CommentRequest r)
    {
        var content = r.Content?.Trim() ?? "";
        if (content.Length == 0)
            return Invalid("Komentar tidak boleh kosong", new() { ["content"] = "Komentar tidak boleh kosong" });
        if (content.Length > MaxCommentLength)
            return Invalid("Komentar terlalu panjang", new() { ["content"] = $"Komentar maksimal {MaxCommentLength} karakter" });

        var uid = CurrentUserId;
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product == null || (product.IsSold && product.SellerId != uid))
            return Fail(404, "Produk tidak ditemukan");

        _db.Comments.Add(new Comment { ProductId = id, UserId = uid, Content = content });

        // Trigger notifikasi untuk penjual (hanya jika yang berkomentar bukan penjual sendiri)
        if (product.SellerId != uid)
        {
            _db.Notifications.Add(new Notification
            {
                RecipientId = product.SellerId,
                SenderId = uid,
                ProductId = id,
                Message = content
            });
        }

        await _db.SaveChangesAsync();
        return StatusCode(StatusCodes.Status201Created, new { message = "Komentar terkirim." });
    }

    // ---------- helpers ----------
    private static Dictionary<string, string> ValidateForm(ProductForm f, out decimal price)
    {
        var errors = new Dictionary<string, string>();
        price = 0;

        var name = f.Name?.Trim() ?? "";
        if (name.Length == 0) errors["name"] = "Nama barang wajib diisi";
        else if (name.Length > 150) errors["name"] = "Nama barang maksimal 150 karakter";

        if (string.IsNullOrWhiteSpace(f.Price)) errors["price"] = "Harga wajib diisi";
        else if (!Validators.TryParsePrice(f.Price, out price)) errors["price"] = "Harga harus berupa angka";
        else if (price <= 0) errors["price"] = "Harga harus lebih besar dari 0";
        else if (price > 9_999_999_999_999m) errors["price"] = "Harga terlalu besar";

        var desc = f.Description?.Trim() ?? "";
        if (desc.Length == 0) errors["description"] = "Deskripsi wajib diisi";
        else if (desc.Length > MaxDescriptionLength) errors["description"] = $"Deskripsi maksimal {MaxDescriptionLength} karakter";

        return errors;
    }

    private static string? ValidateImages(List<IFormFile> newFiles, int existingCount)
    {
        var total = existingCount + newFiles.Count;
        if (total < 1) return "Minimal 1 foto";
        if (total > MaxImages) return $"Maksimal {MaxImages} foto";
        foreach (var file in newFiles)
        {
            if (!FileStorage.IsAllowedImage(file)) return "Format foto hanya JPG, JPEG, atau PNG";
            if (file.Length > FileStorage.MaxImageBytes) return "Ukuran tiap foto maksimal 5MB";
        }
        return null;
    }
}
