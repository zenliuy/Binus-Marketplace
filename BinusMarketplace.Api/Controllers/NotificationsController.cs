using BinusMarketplace.Api.Data;
using BinusMarketplace.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BinusMarketplace.Api.Controllers;

[Authorize]
[Route("api/v1/notifications")]
public class NotificationsController : ApiControllerBase
{
    private readonly AppDbContext _db;
    public NotificationsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var uid = CurrentUserId;
        var unread = await _db.Notifications.CountAsync(n => n.RecipientId == uid && !n.IsRead);

        var rows = await _db.Notifications.AsNoTracking()
            .Where(n => n.RecipientId == uid)
            .OrderByDescending(n => n.CreatedAt)
            .Take(20)
            .Select(n => new
            {
                n.Id,
                n.Message,
                n.ProductId,
                ProductName = n.Product.Name,
                n.CreatedAt,
                n.IsRead,
                n.Sender.FirstName,
                n.Sender.LastName,
                n.Sender.AvatarPath
            })
            .ToListAsync();

        var items = rows.Select(n => new NotificationDto(
            n.Id, $"{n.FirstName} {n.LastName}".Trim(), FileUrl(n.AvatarPath),
            n.Message, n.ProductId, n.ProductName, n.CreatedAt, n.IsRead)).ToList();

        return Ok(new NotificationList(unread, items));
    }

    [HttpPost("read")]
    public async Task<IActionResult> MarkAllRead()
    {
        var uid = CurrentUserId;
        await _db.Notifications
            .Where(n => n.RecipientId == uid && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        return NoContent();
    }
}
