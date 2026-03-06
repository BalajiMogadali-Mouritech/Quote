using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Application.Abstractions
{
    // ── Current User (populated from JWT claims by the API layer) ─────────────────
    public interface ICurrentUserService
    {
        int UserId { get; }
        string Role { get; }
        bool IsAuthenticated { get; }
    }

    // ── JWT ───────────────────────────────────────────────────────────────────────
    public interface IJwtService
    {
        (string Token, DateTime ExpiresAt) GenerateToken(
            int userId, string email, string name, string role, string? groupId);
    }

    // ── Password ──────────────────────────────────────────────────────────────────
    public interface IPasswordService
    {
        string Hash(string plainText);
        bool Verify(string plainText, string hash);
    }

    // ── Excel Export ──────────────────────────────────────────────────────────────
    public interface IExportService
    {
        byte[] ExportQuoteToExcel(ExportQuoteData data);
    }

    public sealed record ExportQuoteData(
        string QuoteId,
        int VersionNumber,
        string QuoteName,
        string CustomerName,
        string CustomerAddress,
        string CustomerContact,
        DateTime QuoteDate,
        string Status,
        decimal TotalCost,
        decimal MarginPercent,
        string MarginLevel,
        decimal FinalPrice,
        IReadOnlyList<ExportLineItemData> LineItems);

    public sealed record ExportLineItemData(
        string ComponentType,
        string Description,
        decimal Cost);

    // ── Audit ─────────────────────────────────────────────────────────────────────
    public interface IAuditService
    {
        Task LogAsync(string entityType, int entityId, string action,
            int performedByUserId, object? oldValues = null, object? newValues = null,
            CancellationToken ct = default);
    }

}
