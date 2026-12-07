using System.Globalization;
using System.Text;
using BinusMarketplace.Api.Data;
using BinusMarketplace.Api.Models;
using BinusMarketplace.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

const long MaxBody = 100L * 1024 * 1024; // upload hingga 10 foto
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = MaxBody);
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = MaxBody);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<FileStorage>();

var jwt = builder.Configuration.GetSection("Jwt");
var jwtKey = jwt["Key"];

Console.WriteLine($"PROGRAM JWT KEY: {Encoding.UTF8.GetByteCount(jwtKey ?? "")} bytes");

if (string.IsNullOrWhiteSpace(jwtKey) ||
    Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new Exception("JWT Key minimal harus 32 bytes.");
}
builder.Services    
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false; // claim "sub" tetap bernama "sub"
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddControllers().ConfigureApiBehaviorOptions(o =>
{
    o.InvalidModelStateResponseFactory = _ =>
        new BadRequestObjectResult(new ApiError("Data yang dikirim tidak valid."));
});

var app = builder.Build();

app.UseCors();
app.UseExceptionHandler(handler => handler.Run(async ctx =>
{
    ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await ctx.Response.WriteAsJsonAsync(new ApiError("Terjadi kesalahan pada server."));
}));

app.UseStaticFiles(); // melayani /uploads/*
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
