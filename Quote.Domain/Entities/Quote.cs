using QuoteClean.Domain.Enums;
using QuoteClean.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Domain.Entities
{
    public class Quote : BaseEntity
    {
        public string QuoteId { get; private set; } = string.Empty;
        public string QuoteName { get; private set; } = string.Empty;
        public int CustomerId { get; private set; }
        public int CreatedByUserId { get; private set; }
        public DateTime QuoteDate { get; private set; }

        // Versioning
        public int ParentQuoteId { get; private set; } = 0;
        public int VersionNumber { get; private set; } = 1;
        public bool IsFinal { get; private set; }

        // Pricing
        public decimal TotalCost { get; private set; }
        public decimal MarginPercent { get; private set; }
        public MarginLevel MarginLevel { get; private set; }
        public decimal FinalPrice { get; private set; }

        // Status
        public QuoteStatus Status { get; private set; } = QuoteStatus.Draft;
        public string? ApprovalNotes { get; private set; }
        public int? ApprovedByUserId { get; private set; }
        public DateTime? ApprovedAt { get; private set; }

        // Navigation
        public Customer Customer { get; private set; } = null!;
        public User CreatedBy { get; private set; } = null!;
        public User? ApprovedBy { get; private set; }
        public ICollection<QuoteLineItem> LineItems { get; private set; } = new List<QuoteLineItem>();

        private Quote() { }

        public static Quote Create(string quoteId, string quoteName, int customerId,
            int createdByUserId, DateTime quoteDate, decimal marginPercent,
            MarginLevel marginLevel, int parentQuoteId = 0, int versionNumber = 1)
        {
            return new Quote
            {
                QuoteId = quoteId,
                QuoteName = quoteName,
                CustomerId = customerId,
                CreatedByUserId = createdByUserId,
                QuoteDate = quoteDate,
                ParentQuoteId = parentQuoteId,
                VersionNumber = versionNumber,
                Status = QuoteStatus.Draft,
                MarginPercent = marginPercent,
                MarginLevel = marginLevel,
                TotalCost = 0,
                FinalPrice = 0,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }

        // ── Domain Behaviour ──────────────────────────────────────────────────────

        public void RecalculatePricing()
        {
            TotalCost = LineItems.Sum(li => li.Cost);
            if (MarginPercent >= 100)
                throw new DomainException("Margin cannot be 100% or more.");
            var factor = 1m - (MarginPercent / 100m);
            FinalPrice = factor == 0 ? 0 : Math.Round(TotalCost / factor, 2);
            Touch();
        }

        public QuoteLineItem AddLineItem(string componentType, string description,
            decimal cost, int? masterComponentId)
        {
            GuardEditable();
            var item = QuoteLineItem.Create(Id, componentType, description, cost, masterComponentId);
            LineItems.Add(item);
            RecalculatePricing();
            return item;
        }

        public void RemoveLineItem(int lineItemId)
        {
            GuardEditable();
            var item = LineItems.FirstOrDefault(li => li.Id == lineItemId)
                ?? throw new NotFoundException(nameof(QuoteLineItem), lineItemId);
            LineItems.Remove(item);
            RecalculatePricing();
        }

        public void MarkAsFinal()
        {
            if (Status is QuoteStatus.Submitted or QuoteStatus.Approved or QuoteStatus.Finalized)
                throw new DomainException($"Cannot finalize a quote in '{Status}' status.");
            IsFinal = true;
            Touch();
        }

        public void UnmarkFinal() { IsFinal = false; Touch(); }

        public void Submit()
        {
            if (Status != QuoteStatus.Draft)
                throw new DomainException("Only Draft quotes can be submitted.");
            if (!IsFinal)
                throw new DomainException("Please mark a version as Final before submitting.");
            if (!LineItems.Any())
                throw new DomainException("Add at least one cost component before submitting.");
            Status = QuoteStatus.Submitted;
            Touch();
        }

        public void Approve(int approvedByUserId, string? notes)
        {
            if (Status != QuoteStatus.Submitted)
                throw new DomainException("Only Submitted quotes can be approved.");
            Status = QuoteStatus.Approved;
            ApprovedByUserId = approvedByUserId;
            ApprovalNotes = notes;
            ApprovedAt = DateTime.UtcNow;
            Touch();
        }

        public void Reject(int rejectedByUserId, string? notes)
        {
            if (Status != QuoteStatus.Submitted)
                throw new DomainException("Only Submitted quotes can be rejected.");
            Status = QuoteStatus.Rejected;
            ApprovedByUserId = rejectedByUserId;
            ApprovalNotes = notes;
            ApprovedAt = DateTime.UtcNow;
            Touch();
        }

        private void GuardEditable()
        {
            if (Status is QuoteStatus.Submitted or QuoteStatus.Approved or QuoteStatus.Finalized)
                throw new DomainException($"Cannot edit a quote in '{Status}' status.");
        }
    }
}
