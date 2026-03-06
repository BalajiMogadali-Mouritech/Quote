using QuoteClean.Application.DTOs;
using QuoteClean.Domain.Entities;


namespace QuoteClean.Application.Common
{
    /// <summary>
    /// Static mapping helpers — keeps mapping logic in one place without AutoMapper.
    /// </summary>
    public static class Mapper
    {
        public static UserDto ToDto(User u) =>
            new(u.Id, u.Name, u.Email, u.Role.ToString(),
                u.GroupId, u.IsActive, u.CreatedAt);

        public static CustomerDto ToDto(Customer c) =>
            new(c.Id, c.Name, c.Address, c.ContactNo,
                c.IsExisting, c.ContractDetails);

        public static LineItemDto ToDto(QuoteLineItem li) =>
            new(li.Id, li.ComponentType, li.Description,
                li.Cost, li.MasterComponentId);

        public static MasterComponentDto ToDto(MasterComponent mc) =>
            new(mc.Id, mc.ComponentType, mc.Name,
                mc.Description, mc.DefaultCost, mc.IsActive);

        public static MarginConfigDto ToDto(MarginConfig mc) =>
            new(mc.Id, mc.Level.ToString(), mc.GroupId,
                mc.UserId, mc.MarginPercent);

        public static QuoteDto ToDto(Quote q) =>
            new(q.Id, q.QuoteId, q.QuoteName,
                ToDto(q.Customer),
                q.CreatedBy.Name, q.QuoteDate,
                q.VersionNumber, q.IsFinal,
                q.TotalCost, q.MarginPercent,
                q.MarginLevel.ToString(), q.FinalPrice,
                q.Status.ToString(),
                q.ApprovalNotes, q.ApprovedBy?.Name, q.ApprovedAt,
                q.LineItems.Select(ToDto).ToList(),
                q.CreatedAt);

        public static QuoteSummaryDto ToSummaryDto(Quote q) =>
            new(q.Id, q.QuoteId, q.QuoteName,
                q.Customer.Name, q.VersionNumber, q.IsFinal,
                q.TotalCost, q.MarginPercent, q.FinalPrice,
                q.Status.ToString(), q.CreatedBy.Name, q.CreatedAt);

        public static VersionSummaryDto ToVersionDto(Quote q) =>
            new(q.Id, q.QuoteId, q.VersionNumber,
                q.TotalCost, q.MarginPercent,
                q.MarginLevel.ToString(), q.FinalPrice,
                q.IsFinal, q.Status.ToString());
    }
}
