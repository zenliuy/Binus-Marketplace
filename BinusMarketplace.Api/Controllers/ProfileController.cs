using BinusMarketplace.Api.Data;
using BinusMarketplace.Api.Models;
using BinusMarketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BinusMarketplace.Api.Controllers;

[Authorize]
[Route("api/v1/profile")]
public class ProfileController : ApiControllerBase
{
    private const long MaxAvatarBytes = 2 * 1024 * 1024;

    private readonly AppDbContext _db;
    private readonly FileStorage _files;

    public ProfileController(AppDbContext db, FileStorage files)
    {
        _db = db;
        _files = files;
    }

    private ProfileDto ToDto(User u) =>
        new(u.Username, u.FirstName, u.LastName, u.PhoneNumber, u.Address, FileUrl(u.AvatarPath));

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var user = await _db.Users.FindAsync(CurrentUserId);
        return user == null ? Unauthorized() : Ok(ToDto(user));
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromForm] ProfileForm f)
    {
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (user == null) return Unauthorized();

        var errors = new Dictionary<string, string>();
        var first = f.FirstName?.Trim() ?? "";
        var phone = f.PhoneNumber?.Trim() ?? "";
        var address = f.Address?.Trim() ?? "";

        if (first.Length == 0) errors["firstName"] = "First name wajib diisi";
        if (phone.Length == 0) errors["phoneNumber"] = "Nomor telepon wajib diisi";
        else if (!Validators.IsDigitsOnly(phone)) errors["phoneNumber"] = "Nomor telepon hanya boleh angka";
        else if (phone.Length > 20) errors["phoneNumber"] = "Nomor telepon maksimal 20 digit";
        if (address.Length == 0) errors["address"] = "Alamat wajib diisi";

        if (f.Avatar != null)
        {
            if (!FileStorage.IsAllowedImage(f.Avatar)) errors["avatar"] = "Format foto hanya JPG atau PNG";
            else if (f.Avatar.Length > MaxAvatarBytes) errors["avatar"] = "Ukuran foto maksimal 2MB";
        }
        if (errors.Count > 0) return Invalid("Data profil tidak valid.", errors);

        user.FirstName = first;
        user.LastName = f.LastName?.Trim() ?? "";
        user.PhoneNumber = phone;
        user.Address = address;

        if (f.Avatar != null)
        {
            var old = user.AvatarPath;
            user.AvatarPath = await _files.SaveAsync(f.Avatar);
            _files.Delete(old);
        }

        await _db.SaveChangesAsync();
        return Ok(ToDto(user));
    }

    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest r)
    {
        var user = await _db.Users.FindAsync(CurrentUserId);
        if (user == null) return Unauthorized();

        var errors = new Dictionary<string, string>();
        if (string.IsNullOrEmpty(r.CurrentPassword)) errors["currentPassword"] = "Password saat ini wajib diisi";
        if (string.IsNullOrEmpty(r.NewPassword)) errors["newPassword"] = "Password baru wajib diisi";
        else if (r.NewPassword.Length < 6) errors["newPassword"] = "Password baru minimal 6 karakter";
        if (string.IsNullOrEmpty(r.ConfirmNewPassword)) errors["confirmNewPassword"] = "Konfirmasi password wajib diisi";
        else if (r.NewPassword != r.ConfirmNewPassword) errors["confirmNewPassword"] = "Sandi baru tidak cocok";
        if (errors.Count > 0) return Invalid("Data password tidak valid.", errors);

        if (!PasswordHasher.Verify(r.CurrentPassword!, user.PasswordHash))
            return Invalid("Password saat ini salah.", new() { ["currentPassword"] = "Password saat ini salah" });

        user.PasswordHash = PasswordHasher.Hash(r.NewPassword!);
        await _db.SaveChangesAsync();
        return Ok(new { message = "Password berhasil diperbarui." });
    }
}
