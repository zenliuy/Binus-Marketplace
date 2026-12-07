using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BinusMarketplace.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace BinusMarketplace.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected int CurrentUserId =>
        int.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? throw new UnauthorizedAccessException());

    protected string? FileUrl(string? relativePath) =>
        string.IsNullOrEmpty(relativePath) ? null : $"{Request.Scheme}://{Request.Host}{relativePath}";

    protected IActionResult Invalid(string message, Dictionary<string, string> errors) =>
        BadRequest(new ApiError(message, errors));

    protected IActionResult Fail(int status, string message) =>
        StatusCode(status, new ApiError(message));
}
