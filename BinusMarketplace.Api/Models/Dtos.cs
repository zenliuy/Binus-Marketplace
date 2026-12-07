namespace BinusMarketplace.Api.Models;

public record ApiError(string Message, Dictionary<string, string>? Errors = null);

// Auth
public record RegisterRequest(
    string? Username, string? FirstName, string? LastName,
    string? Password, string? ConfirmPassword,
    string? BirthDate, string? Gender, string? PhoneNumber, string? Address);

public record LoginRequest(string? Username, string? Password);

public record LoginResponse(string Token, DateTime ExpiresAt, ProfileDto Profile);

// Products
public record ProductListItem(int Id, string Name, decimal Price, bool IsSold, string? ThumbnailUrl);
public record PagedResult<T>(List<T> Items, int Page, int PageSize, int TotalItems, int TotalPages);
public record ImageDto(int Id, string Url);
public record SellerDto(int Id, string Name, string? AvatarUrl, DateTime LastActiveAt);
public record ProductDetailDto(
    int Id, string Name, decimal Price, string Description,
    bool IsSold, bool IsOwner, List<ImageDto> Images, SellerDto? Seller, DateTime CreatedAt);

public class ProductForm
{
    public string? Name { get; set; }
    public string? Price { get; set; }
    public string? Description { get; set; }
    public List<IFormFile>? Images { get; set; }
    public List<int>? KeepImageIds { get; set; }
}

// Comments
public record CommentRequest(string? Content);
public record CommentDto(int Id, int UserId, string UserName, bool IsSeller, string Content, DateTime CreatedAt);

// Notifications
public record NotificationDto(
    int Id, string SenderName, string? SenderAvatarUrl, string Message,
    int ProductId, string ProductName, DateTime CreatedAt, bool IsRead);
public record NotificationList(int UnreadCount, List<NotificationDto> Items);

// Profile
public record ProfileDto(
    string Username, string FirstName, string LastName,
    string PhoneNumber, string Address, string? AvatarUrl);

public class ProfileForm
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public IFormFile? Avatar { get; set; }
}

public record ChangePasswordRequest(string? CurrentPassword, string? NewPassword, string? ConfirmNewPassword);
