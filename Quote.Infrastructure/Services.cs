using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using QuoteClean.Application.Abstractions;
using QuoteClean.Domain.Entities;
using QuoteClean.Domain.Interfaces;
using System.Drawing;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace QuoteClean.Infrastructure.Services;


// ── JWT Service ───────────────────────────────────────────────────────────────
internal sealed class JwtService : IJwtService
{
    private readonly IConfiguration _config;
    public JwtService(IConfiguration config) => _config = config;

    public (string Token, DateTime ExpiresAt) GenerateToken(
        int userId, string email, string name, string role, string? groupId)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiry = int.Parse(_config["Jwt:ExpiryMinutes"] ?? "480");
        var expiresAt = DateTime.UtcNow.AddMinutes(expiry);

        var claims = new[]
        {
           new Claim(JwtRegisteredClaimNames.Sub,   userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(JwtRegisteredClaimNames.Jti,   Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Name,               name),
            new Claim(ClaimTypes.Role,               role),   // ← ClaimTypes.Role
            new Claim("userId",                      userId.ToString()),
            new Claim("groupId",                     groupId ?? ""),
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}



// ── Password Service ──────────────────────────────────────────────────────────
internal sealed class PasswordService : IPasswordService
{
    public string Hash(string plainText) => BCrypt.Net.BCrypt.HashPassword(plainText);
    public bool Verify(string plainText, string hash) => BCrypt.Net.BCrypt.Verify(plainText, hash);
}

// ── Current User Service ──────────────────────────────────────────────────────
internal sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _http;
    public CurrentUserService(IHttpContextAccessor http) => _http = http;

    public int UserId => int.TryParse(
        _http.HttpContext?.User.FindFirstValue("userId"), out var id) ? id : 0;

    public string Role =>
        _http.HttpContext?.User.FindFirstValue("role") ?? string.Empty;

    public bool IsAuthenticated =>
        _http.HttpContext?.User.Identity?.IsAuthenticated ?? false;
}

// ── Audit Service ─────────────────────────────────────────────────────────────
internal sealed class AuditService : IAuditService
{
    private readonly IUnitOfWork _uow;
    public AuditService(IUnitOfWork uow) => _uow = uow;

    public async Task LogAsync(string entityType, int entityId, string action,
        int performedByUserId, object? oldValues = null, object? newValues = null,
        CancellationToken ct = default)
    {
        var log = AuditLog.Create(
            entityType, entityId, action, performedByUserId,
            oldValues is null ? null : JsonSerializer.Serialize(oldValues),
            newValues is null ? null : JsonSerializer.Serialize(newValues));

        await _uow.AuditLogs.AddAsync(log, ct);
        await _uow.CommitAsync(ct);
    }
}

// ── Excel Export Service ──────────────────────────────────────────────────────
internal sealed class ExcelExportService : IExportService
{
    public byte[] ExportQuoteToExcel(ExportQuoteData data)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Quote");

        void SetHeader(IXLCell cell, string text)
        {
            cell.Value = text;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E79");
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        // Title
        ws.Cell("A1").Value = $"QUOTE: {data.QuoteId}  |  Version: V{data.VersionNumber}";
        ws.Cell("A1").Style.Font.Bold = true;
        ws.Cell("A1").Style.Font.FontSize = 14;
        ws.Range("A1:F1").Merge();

        int row = 3;
        ws.Cell(row, 1).Value = "Customer Details"; ws.Cell(row, 1).Style.Font.Bold = true; row++;
        ws.Cell(row, 1).Value = "Name:"; ws.Cell(row, 2).Value = data.CustomerName; row++;
        ws.Cell(row, 1).Value = "Address:"; ws.Cell(row, 2).Value = data.CustomerAddress; row++;
        ws.Cell(row, 1).Value = "Contact:"; ws.Cell(row, 2).Value = data.CustomerContact; row++;
        ws.Cell(row, 1).Value = "Date:"; ws.Cell(row, 2).Value = data.QuoteDate.ToString("yyyy-MM-dd"); row++;
        ws.Cell(row, 1).Value = "Status:"; ws.Cell(row, 2).Value = data.Status; row += 2;

        ws.Cell(row, 1).Value = "Cost Breakdown"; ws.Cell(row, 1).Style.Font.Bold = true; row++;
        SetHeader(ws.Cell(row, 1), "#");
        SetHeader(ws.Cell(row, 2), "Component Type");
        SetHeader(ws.Cell(row, 3), "Description");
        SetHeader(ws.Cell(row, 4), "Cost ($)");
        row++;

        int i = 1;
        foreach (var li in data.LineItems)
        {
            ws.Cell(row, 1).Value = i++;
            ws.Cell(row, 2).Value = li.ComponentType;
            ws.Cell(row, 3).Value = li.Description;
            ws.Cell(row, 4).Value = li.Cost;
            ws.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00";
            row++;
        }

        row++;
        ws.Cell(row, 3).Value = "Total Cost:"; ws.Cell(row, 3).Style.Font.Bold = true;
        ws.Cell(row, 4).Value = data.TotalCost; ws.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00"; row++;

        ws.Cell(row, 3).Value = $"Margin ({data.MarginLevel}):"; ws.Cell(row, 3).Style.Font.Bold = true;
        ws.Cell(row, 4).Value = $"{data.MarginPercent}%"; row++;

        ws.Cell(row, 3).Value = "Final Price:"; ws.Cell(row, 3).Style.Font.Bold = true;
        ws.Cell(row, 4).Value = data.FinalPrice; ws.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00";
        ws.Cell(row, 3).Style.Fill.BackgroundColor = XLColor.LightGreen;
        ws.Cell(row, 4).Style.Fill.BackgroundColor = XLColor.LightGreen;

        ws.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
