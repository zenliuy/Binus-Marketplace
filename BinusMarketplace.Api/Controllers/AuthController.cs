using BinusMarketplace.Api.Data;
using BinusMarketplace.Api.Models;
using BinusMarketplace.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BinusMarketplace.Api.Controllers;

[Route("api/v1/auth")]
public class AuthController : ApiControllerBase
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(5);

    private readonly AppDbContext _db;
    private readonly TokenService _tokens;

    public AuthController(AppDbContext db, TokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest r)
    {
        var errors = new Dictionary<string, string>();
        var username = r.Username?.Trim() ?? "";
        var first = r.FirstName?.Trim() ?? "";
        var last = r.LastName?.Trim() ?? "";
        var phone = r.PhoneNumber?.Trim() ?? "";
        var address = r.Address?.Trim() ?? "";
        var gender = r.Gender?.Trim() ?? "";

        if (username.Length == 0) errors["username"] = "Username wajib diisi";
        else if (username.Length > 50) errors["username"] = "Username maksimal 50 karakter";
        if (first.Length == 0) errors["firstName"] = "First name wajib diisi";
        if (last.Length == 0) errors["lastName"] = "Last name wajib diisi";

        if (string.IsNullOrEmpty(r.Password)) errors["password"] = "Password wajib diisi";
        else if (r.Password.Length < 6) errors["password"] = "Password minimal 6 karakter";
        if (string.IsNullOrEmpty(r.ConfirmPassword)) errors["confirmPassword"] = "Re-type password wajib diisi";
        else if (r.Password != r.ConfirmPassword) errors["confirmPassword"] = "Kata sandi tidak cocok";

        var dobError = Validators.ValidateBirthDate(r.BirthDate, out var birthDate);
        if (dobError != null) errors["birthDate"] = dobError;

        if (gender != "Male" && gender != "Female") errors["gender"] = "Gender tidak valid";

        if (phone.Length == 0) errors["phoneNumber"] = "Nomor telepon wajib diisi";
        else if (!Validators.IsDigitsOnly(phone)) errors["phoneNumber"] = "Nomor telepon hanya boleh angka";
        else if (phone.Length > 20) errors["phoneNumber"] = "Nomor telepon maksimal 20 digit";

        if (address.Length == 0) errors["address"] = "Alamat wajib diisi";

        if (errors.Count > 0) return Invalid("Data pendaftaran tidak valid.", errors);

        if (await _db.Users.AnyAsync(u => u.Username == username))
        {
            const string msg = "Username telah digunakan, silakan pilih yang lain";
            return Conflict(new ApiError(msg, new() { ["username"] = msg }));
        }

        _db.Users.Add(new User
        {
            Username = username,
            PasswordHash = PasswordHasher.Hash(r.Password!),
            FirstName = first,
            LastName = last,
            BirthDate = birthDate,
            Gender = gender,
            PhoneNumber = phone,
            Address = address
        });
        await _db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, new { message = "Registrasi berhasil!" });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest r)
    {
        var username = r.Username?.Trim() ?? "";
        var password = r.Password ?? "";
        if (username.Length == 0 || password.Length == 0)
            return Fail(StatusCodes.Status400BadRequest, "Username dan password wajib diisi");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);
        var now = DateTime.UtcNow;

        if (user != null && user.LockoutUntil.HasValue && user.LockoutUntil.Value > now)
            return Fail(StatusCodes.Status429TooManyRequests, "Terlalu banyak percobaan, coba lagi nanti");

        if (user == null || !PasswordHasher.Verify(password, user.PasswordHash))
        {
            if (user != null)
            {
                user.FailedLoginCount++;
                if (user.FailedLoginCount >= MaxFailedAttempts)
                {
                    user.LockoutUntil = now.Add(LockoutDuration);
                    user.FailedLoginCount = 0;
                }
                await _db.SaveChangesAsync();
            }
            return Fail(StatusCodes.Status401Unauthorized, "Username atau password salah");
        }

        user.FailedLoginCount = 0;
        user.LockoutUntil = null;
        user.LastActiveAt = now;
        await _db.SaveChangesAsync();

        var (token, expires) = _tokens.Create(user);
        var profile = new ProfileDto(user.Username, user.FirstName, user.LastName,
            user.PhoneNumber, user.Address, FileUrl(user.AvatarPath));
        return Ok(new LoginResponse(token, expires, profile));
    }
}
