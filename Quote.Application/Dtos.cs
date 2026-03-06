using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Application.DTOs
{
    // ── Auth ──────────────────────────────────────────────────────────────────────
    public sealed record LoginRequest(string Email, string Password);

    public sealed record LoginResponse(
        string Token, string Name, string Email,
        string Role, int UserId, DateTime ExpiresAt);

    // ── Users ─────────────────────────────────────────────────────────────────────
    public sealed record CreateUserRequest(
        string Name, string Email, string Password,
        string Role, string? GroupId);

    public sealed record UpdateUserRequest(
        string Name, string? Role, string? GroupId, bool IsActive);

    public sealed record UserDto(
        int Id, string Name, string Email, string Role,
        string? GroupId, bool IsActive, DateTime CreatedAt);

    // ── Customers ─────────────────────────────────────────────────────────────────
    public sealed record CustomerDto(
        int Id, string Name, string Address,
        string ContactNo, bool IsExisting, string? ContractDetails);

    public sealed record CreateCustomerRequest(
        string Name, string Address, string ContactNo,
        bool IsExisting, string? ContractDetails);

    // ── Quotes ────────────────────────────────────────────────────────────────────
    public sealed record CreateQuoteRequest(
        string QuoteName,
        DateTime QuoteDate,
        int CustomerId,
        CreateCustomerRequest? NewCustomer);

    public sealed record AddLineItemRequest(
        string ComponentType, string Description,
        decimal Cost, int? MasterComponentId);

    public sealed record ApprovalRequest(string Action, string? Notes);

    public sealed record QuoteDto(
        int Id, string QuoteId, string QuoteName,
        CustomerDto Customer, string CreatedByName,
        DateTime QuoteDate, int VersionNumber, bool IsFinal,
        decimal TotalCost, decimal MarginPercent, string MarginLevel,
        decimal FinalPrice, string Status,
        string? ApprovalNotes, string? ApprovedByName, DateTime? ApprovedAt,
        IReadOnlyList<LineItemDto> LineItems, DateTime CreatedAt);

    public sealed record QuoteSummaryDto(
        int Id, string QuoteId, string QuoteName, string CustomerName,
        int VersionNumber, bool IsFinal, decimal TotalCost,
        decimal MarginPercent, decimal FinalPrice,
        string Status, string CreatedByName, DateTime CreatedAt);

    public sealed record LineItemDto(
        int Id, string ComponentType, string Description,
        decimal Cost, int? MasterComponentId);

    public sealed record VersionSummaryDto(
        int Id, string QuoteId, int VersionNumber,
        decimal TotalCost, decimal MarginPercent, string MarginLevel,
        decimal FinalPrice, bool IsFinal, string Status);

    public sealed record VersionCompareDto(IReadOnlyList<VersionSummaryDto> Versions);

    public sealed record MarginInfoDto(
        decimal MarginPercent, string Level, decimal FinalPrice);

    // ── Master Components ─────────────────────────────────────────────────────────
    public sealed record CreateMasterComponentRequest(
        string ComponentType, string Name,
        string Description, decimal DefaultCost);

    public sealed record UpdateMasterComponentRequest(
        string Name, string Description,
        decimal DefaultCost, bool IsActive);

    public sealed record MasterComponentDto(
        int Id, string ComponentType, string Name,
        string Description, decimal DefaultCost, bool IsActive);

    // ── Margin Config ─────────────────────────────────────────────────────────────
    public sealed record SetMarginRequest(
        string Level, string? GroupId, int? UserId, decimal MarginPercent);

    public sealed record MarginConfigDto(
        int Id, string Level, string? GroupId, int? UserId, decimal MarginPercent);
}
