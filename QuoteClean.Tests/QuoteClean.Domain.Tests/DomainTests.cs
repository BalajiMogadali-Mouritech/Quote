// ══════════════════════════════════════════════════════════════════════════════
//  QuotingPOC — Complete Unit Test Suite
//  Framework  : NUnit 4.x
//  Mocking    : NSubstitute 5.x
//
//  Coverage:
//    Part A  — Domain Entities  (Quote, User, Customer, MarginConfig,
//                                MasterComponent, AuditLog, QuoteLineItem)
//    Part B  — Application Handlers (all handlers registered in
//                                ApplicationServiceRegistration)
//    Part C  — MarginResolver
//    Part D  — DI Registration
// ══════════════════════════════════════════════════════════════════════════════

using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ReturnsExtensions;
using NUnit.Framework;
using QuoteClean.Application;
using QuoteClean.Application.Abstractions;
using QuoteClean.Application.Common;
using QuoteClean.Application.DTOs;
using QuoteClean.Application.Features.Auth.Commands;
using QuoteClean.Application.Features.Customers.Queries;
using QuoteClean.Application.Features.MasterComponents;
using QuoteClean.Application.Features.Margins;
using QuoteClean.Application.Features.Quotes.Commands;
using QuoteClean.Application.Features.Quotes.Queries;
using QuoteClean.Application.Features.Users;
using QuoteClean.Domain.Entities;
using QuoteClean.Domain.Enums;
using QuoteClean.Domain.Exceptions;
using QuoteClean.Domain.Interfaces;

namespace QuoteClean.Domain.Tests;

// ══════════════════════════════════════════════════════════════════════════════
// PART A — DOMAIN ENTITY TESTS
// Pure unit tests; no mocks needed — all business logic is self-contained.
// ══════════════════════════════════════════════════════════════════════════════

// ─────────────────────────────────────────────────────────────────────────────
// A1. Quote
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Domain.Quote")]
public class QuoteTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Creates a Quote in Draft status with no line items.</summary>
    private static QuoteClean.Domain.Entities.Quote NewDraftQuote(
        decimal marginPercent = 20m,
        MarginLevel marginLevel = MarginLevel.Standard) =>
        QuoteClean.Domain.Entities.Quote.Create("Q-001", "Test Quote", customerId: 1,
            createdByUserId: 1, DateTime.Today,
            marginPercent, marginLevel);

    /// <summary>
    /// Returns a Draft quote that has one line item and IsFinal = true,
    /// satisfying all Submit() preconditions.
    /// </summary>
    private static QuoteClean.Domain.Entities.Quote ReadyToSubmitQuote()
    {
        var q = NewDraftQuote();
        q.AddLineItem("Equipment", "Widget", 500m, null);
        q.MarkAsFinal();
        return q;
    }

    /// <summary>Advances a quote all the way to Submitted status.</summary>
    private static QuoteClean.Domain.Entities.Quote SubmittedQuote()
    {
        var q = ReadyToSubmitQuote();
        q.Submit();
        return q;
    }

    // ── Quote.Create ──────────────────────────────────────────────────────────

    [Test]
    public void Create_SetsAllPropertiesCorrectly()
    {
        var date = new DateTime(2025, 6, 1);
        var quote = QuoteClean.Domain.Entities.Quote.Create("Q-001", "My Quote", 5, 10,
            date, 15m, MarginLevel.Group);

        Assert.Multiple(() =>
        {
            Assert.That(quote.QuoteId, Is.EqualTo("Q-001"));
            Assert.That(quote.QuoteName, Is.EqualTo("My Quote"));
            Assert.That(quote.CustomerId, Is.EqualTo(5));
            Assert.That(quote.CreatedByUserId, Is.EqualTo(10));
            Assert.That(quote.QuoteDate, Is.EqualTo(date));
            Assert.That(quote.MarginPercent, Is.EqualTo(15m));
            Assert.That(quote.MarginLevel, Is.EqualTo(MarginLevel.Group));
            Assert.That(quote.Status, Is.EqualTo(QuoteStatus.Draft));
            Assert.That(quote.IsFinal, Is.False);
            Assert.That(quote.TotalCost, Is.EqualTo(0m));
            Assert.That(quote.FinalPrice, Is.EqualTo(0m));
            Assert.That(quote.VersionNumber, Is.EqualTo(1));
            Assert.That(quote.ParentQuoteId, Is.EqualTo(0));
        });
    }

    [Test]
    public void Create_WithExplicitVersionAndParent_SetsVersioningFields()
    {
        var quote = QuoteClean.Domain.Entities.Quote.Create("Q-002", "V2", 1, 1,
            DateTime.Today, 10m, MarginLevel.Global,
            parentQuoteId: 3, versionNumber: 2);

        Assert.Multiple(() =>
        {
            Assert.That(quote.ParentQuoteId, Is.EqualTo(3));
            Assert.That(quote.VersionNumber, Is.EqualTo(2));
        });
    }

    // ── AddLineItem ───────────────────────────────────────────────────────────

    [Test]
    public void AddLineItem_AddsItemToCollection()
    {
        var quote = NewDraftQuote();

        quote.AddLineItem("Equipment", "Server", 1000m, null);

        Assert.That(quote.LineItems, Has.Count.EqualTo(1));
    }

    [Test]
    public void AddLineItem_RecalculatesTotalCost()
    {
        var quote = NewDraftQuote(marginPercent: 0m);

        quote.AddLineItem("Equipment", "Item A", 300m, null);
        quote.AddLineItem("Labour", "Item B", 200m, null);

        Assert.That(quote.TotalCost, Is.EqualTo(500m));
    }

    [Test]
    public void AddLineItem_CalculatesFinalPrice_CorrectlyWithMargin()
    {
        // margin = 20% → factor = 0.8 → FinalPrice = 800 / 0.8 = 1000
        var quote = NewDraftQuote(marginPercent: 20m);

        quote.AddLineItem("Equipment", "Item", 800m, null);

        Assert.That(quote.FinalPrice, Is.EqualTo(1000m));
    }

    [Test]
    public void AddLineItem_ReturnsCreatedLineItem()
    {
        var quote = NewDraftQuote();

        var item = quote.AddLineItem("Labour", "Install", 150m, masterComponentId: 7);

        Assert.Multiple(() =>
        {
            Assert.That(item.ComponentType, Is.EqualTo("Labour"));
            Assert.That(item.Description, Is.EqualTo("Install"));
            Assert.That(item.Cost, Is.EqualTo(150m));
            Assert.That(item.MasterComponentId, Is.EqualTo(7));
        });
    }

    [Test]
    public void AddLineItem_OnSubmittedQuote_ThrowsDomainException()
    {
        var quote = SubmittedQuote();

        Assert.Throws<DomainException>(() =>
            quote.AddLineItem("Equipment", "X", 100m, null));
    }

    [Test]
    public void AddLineItem_OnApprovedQuote_ThrowsDomainException()
    {
        var quote = SubmittedQuote();
        quote.Approve(approvedByUserId: 2, notes: null);

        Assert.Throws<DomainException>(() =>
            quote.AddLineItem("Equipment", "X", 100m, null));
    }

    [Test]
    public void AddLineItem_MultipleItems_AccumulatesTotalCost()
    {
        var quote = NewDraftQuote(marginPercent: 0m);

        for (int i = 1; i <= 5; i++)
            quote.AddLineItem("Equipment", $"Item {i}", 100m * i, null);

        // 100 + 200 + 300 + 400 + 500 = 1500
        Assert.That(quote.TotalCost, Is.EqualTo(1500m));
    }

    // ── RemoveLineItem ────────────────────────────────────────────────────────

    [Test]
    public void RemoveLineItem_RemovesItemFromCollection()
    {
        var quote = NewDraftQuote(marginPercent: 0m);
        var item = quote.AddLineItem("Equipment", "Widget", 200m, null);
        var itemId = item.Id; // may be 0 for in-memory; test uses the actual object reference

        // Use the Id from the returned item — for in-memory tests Id defaults to 0
        // We'll get the first item's Id from the collection instead
        int firstId = quote.LineItems.First().Id;
        quote.RemoveLineItem(firstId);

        Assert.That(quote.LineItems, Is.Empty);
    }

   

    [Test]
    public void RemoveLineItem_NonExistentId_ThrowsNotFoundException()
    {
        var quote = NewDraftQuote();
        quote.AddLineItem("Equipment", "A", 100m, null);

        Assert.Throws<NotFoundException>(() => quote.RemoveLineItem(9999));
    }

    [Test]
    public void RemoveLineItem_OnSubmittedQuote_ThrowsDomainException()
    {
        var quote = SubmittedQuote();

        Assert.Throws<DomainException>(() => quote.RemoveLineItem(1));
    }

    // ── MarkAsFinal / UnmarkFinal ─────────────────────────────────────────────

    [Test]
    public void MarkAsFinal_OnDraftQuote_SetsIsFinalTrue()
    {
        var quote = NewDraftQuote();

        quote.MarkAsFinal();

        Assert.That(quote.IsFinal, Is.True);
    }

    [Test]
    public void MarkAsFinal_OnSubmittedQuote_ThrowsDomainException()
    {
        var quote = SubmittedQuote();

        Assert.Throws<DomainException>(() => quote.MarkAsFinal());
    }

    [Test]
    public void MarkAsFinal_OnApprovedQuote_ThrowsDomainException()
    {
        var quote = SubmittedQuote();
        quote.Approve(1, null);

        Assert.Throws<DomainException>(() => quote.MarkAsFinal());
    }

    [Test]
    public void UnmarkFinal_SetsIsFinalFalse()
    {
        var quote = NewDraftQuote();
        quote.MarkAsFinal();

        quote.UnmarkFinal();

        Assert.That(quote.IsFinal, Is.False);
    }

    // ── Submit ────────────────────────────────────────────────────────────────

    [Test]
    public void Submit_ValidPreconditions_ChangesStatusToSubmitted()
    {
        var quote = ReadyToSubmitQuote();

        quote.Submit();

        Assert.That(quote.Status, Is.EqualTo(QuoteStatus.Submitted));
    }

    [Test]
    public void Submit_NotDraftStatus_ThrowsDomainException()
    {
        var quote = SubmittedQuote(); // already Submitted

        Assert.Throws<DomainException>(() => quote.Submit());
    }

    [Test]
    public void Submit_NotFinal_ThrowsDomainException()
    {
        var quote = NewDraftQuote();
        quote.AddLineItem("Equipment", "A", 100m, null);
        // IsFinal deliberately NOT set

        Assert.Throws<DomainException>(() => quote.Submit());
    }

    [Test]
    public void Submit_NoLineItems_ThrowsDomainException()
    {
        var quote = NewDraftQuote();
        quote.MarkAsFinal(); // Final but no line items

        Assert.Throws<DomainException>(() => quote.Submit());
    }

    // ── Approve ───────────────────────────────────────────────────────────────

    [Test]
    public void Approve_OnSubmittedQuote_ChangesStatusToApproved()
    {
        var quote = SubmittedQuote();

        quote.Approve(approvedByUserId: 5, notes: "Approved");

        Assert.That(quote.Status, Is.EqualTo(QuoteStatus.Approved));
    }

    [Test]
    public void Approve_SetsApproverAndNotes()
    {
        var quote = SubmittedQuote();

        quote.Approve(approvedByUserId: 5, notes: "Looks good");

        Assert.Multiple(() =>
        {
            Assert.That(quote.ApprovedByUserId, Is.EqualTo(5));
            Assert.That(quote.ApprovalNotes, Is.EqualTo("Looks good"));
            Assert.That(quote.ApprovedAt, Is.Not.Null);
        });
    }

    [Test]
    public void Approve_OnDraftQuote_ThrowsDomainException()
    {
        var quote = NewDraftQuote();

        Assert.Throws<DomainException>(() => quote.Approve(1, null));
    }

    [Test]
    public void Approve_OnAlreadyApprovedQuote_ThrowsDomainException()
    {
        var quote = SubmittedQuote();
        quote.Approve(1, null);

        Assert.Throws<DomainException>(() => quote.Approve(1, null));
    }

    // ── Reject ────────────────────────────────────────────────────────────────

    [Test]
    public void Reject_OnSubmittedQuote_ChangesStatusToRejected()
    {
        var quote = SubmittedQuote();

        quote.Reject(rejectedByUserId: 3, notes: "Too expensive");

        Assert.That(quote.Status, Is.EqualTo(QuoteStatus.Rejected));
    }

    [Test]
    public void Reject_SetsRejectorAndNotes()
    {
        var quote = SubmittedQuote();

        quote.Reject(rejectedByUserId: 3, notes: "Too expensive");

        Assert.Multiple(() =>
        {
            Assert.That(quote.ApprovedByUserId, Is.EqualTo(3));
            Assert.That(quote.ApprovalNotes, Is.EqualTo("Too expensive"));
            Assert.That(quote.ApprovedAt, Is.Not.Null);
        });
    }

    [Test]
    public void Reject_OnDraftQuote_ThrowsDomainException()
    {
        var quote = NewDraftQuote();

        Assert.Throws<DomainException>(() => quote.Reject(1, null));
    }

    [Test]
    public void Reject_OnApprovedQuote_ThrowsDomainException()
    {
        var quote = SubmittedQuote();
        quote.Approve(1, null);

        Assert.Throws<DomainException>(() => quote.Reject(1, null));
    }

    // ── RecalculatePricing ────────────────────────────────────────────────────

    [Test]
    public void RecalculatePricing_ZeroMargin_FinalPriceEqualsTotalCost()
    {
        var quote = NewDraftQuote(marginPercent: 0m);
        quote.AddLineItem("Equipment", "X", 500m, null);

        // With 0% margin → factor = 1 → FinalPrice = 500
        Assert.That(quote.FinalPrice, Is.EqualTo(500m));
    }

    [Test]
    public void RecalculatePricing_50PercentMargin_DoublesTheCost()
    {
        // margin=50 → factor=0.5 → FinalPrice = 400/0.5 = 800
        var quote = NewDraftQuote(marginPercent: 50m);
        quote.AddLineItem("Equipment", "X", 400m, null);

        Assert.That(quote.FinalPrice, Is.EqualTo(800m));
    }

    [Test]
    public void RecalculatePricing_100PercentMargin_ThrowsDomainException()
    {
        var quote = NewDraftQuote(marginPercent: 100m);

        Assert.Throws<DomainException>(() =>
            quote.AddLineItem("Equipment", "X", 100m, null));
    }

    [Test]
    public void RecalculatePricing_RoundsTo2DecimalPlaces()
    {
        // margin=33 → factor=0.67 → 100/0.67 = 149.2537… rounds to 149.25
        var quote = NewDraftQuote(marginPercent: 33m);
        quote.AddLineItem("Equipment", "X", 100m, null);

        Assert.That(quote.FinalPrice, Is.EqualTo(Math.Round(100m / 0.67m, 2)));
    }
}


// ─────────────────────────────────────────────────────────────────────────────
// A2. User
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Domain.User")]
public class UserEntityTests
{
    // ── Create ────────────────────────────────────────────────────────────────

    [Test]
    public void Create_ValidParams_SetsAllProperties()
    {
        var user = User.Create("Alice", "Alice@Test.COM", "hashed",
                               UserRole.SalesRep, groupId: "G1");

        Assert.Multiple(() =>
        {
            Assert.That(user.Name, Is.EqualTo("Alice"));
            Assert.That(user.Email, Is.EqualTo("alice@test.com")); // lowercased
            Assert.That(user.PasswordHash, Is.EqualTo("hashed"));
            Assert.That(user.Role, Is.EqualTo(UserRole.SalesRep));
            Assert.That(user.GroupId, Is.EqualTo("G1"));
            Assert.That(user.IsActive, Is.True);
        });
    }

    [Test]
    public void Create_TrimsNameWhitespace()
    {
        var user = User.Create("  Bob  ", "b@b.com", "h", UserRole.Admin);

        Assert.That(user.Name, Is.EqualTo("Bob"));
    }

    [Test]
    public void Create_NormalizesEmailToLowercase()
    {
        var user = User.Create("X", "UPPER@CASE.COM", "h", UserRole.Admin);

        Assert.That(user.Email, Is.EqualTo("upper@case.com"));
    }

    [Test]
    public void Create_EmptyName_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            User.Create("", "x@x.com", "h", UserRole.Admin));
    }

    [Test]
    public void Create_WhitespaceName_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            User.Create("   ", "x@x.com", "h", UserRole.Admin));
    }

    [Test]
    public void Create_EmptyEmail_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            User.Create("Bob", "", "h", UserRole.Admin));
    }

    [Test]
    public void Create_NullGroupId_IsAllowed()
    {
        var user = User.Create("Bob", "b@b.com", "h", UserRole.Admin, groupId: null);

        Assert.That(user.GroupId, Is.Null);
    }

    // ── Update ────────────────────────────────────────────────────────────────

    [Test]
    public void Update_ChangesNameAndRole()
    {
        var user = User.Create("Alice", "a@a.com", "h", UserRole.SalesRep);

        user.Update("Alice Smith", UserRole.SalesManager, "G2", isActive: true);

        Assert.Multiple(() =>
        {
            Assert.That(user.Name, Is.EqualTo("Alice Smith"));
            Assert.That(user.Role, Is.EqualTo(UserRole.SalesManager));
            Assert.That(user.GroupId, Is.EqualTo("G2"));
        });
    }

    [Test]
    public void Update_NullRole_DoesNotChangeRole()
    {
        var user = User.Create("Alice", "a@a.com", "h", UserRole.Admin);

        user.Update("Alice", role: null, groupId: null, isActive: true);

        Assert.That(user.Role, Is.EqualTo(UserRole.Admin));
    }

    [Test]
    public void Update_IsActiveFalse_DeactivatesUser()
    {
        var user = User.Create("Alice", "a@a.com", "h", UserRole.Admin);

        user.Update("Alice", null, null, isActive: false);

        Assert.That(user.IsActive, Is.False);
    }

    [Test]
    public void Update_TrimsNameWhitespace()
    {
        var user = User.Create("Alice", "a@a.com", "h", UserRole.Admin);

        user.Update("  Trimmed  ", null, null, true);

        Assert.That(user.Name, Is.EqualTo("Trimmed"));
    }

    // ── ToggleActive ──────────────────────────────────────────────────────────

    [Test]
    public void ToggleActive_ActiveUser_BecomesInactive()
    {
        var user = User.Create("X", "x@x.com", "h", UserRole.Admin);
        Assert.That(user.IsActive, Is.True); // precondition

        user.ToggleActive();

        Assert.That(user.IsActive, Is.False);
    }

    [Test]
    public void ToggleActive_InactiveUser_BecomesActive()
    {
        var user = User.Create("X", "x@x.com", "h", UserRole.Admin);
        user.Update("X", null, null, isActive: false);

        user.ToggleActive();

        Assert.That(user.IsActive, Is.True);
    }

    [Test]
    public void ToggleActive_CalledTwice_RestoresOriginalState()
    {
        var user = User.Create("X", "x@x.com", "h", UserRole.Admin);

        user.ToggleActive();
        user.ToggleActive();

        Assert.That(user.IsActive, Is.True);
    }
}


// ─────────────────────────────────────────────────────────────────────────────
// A3. Customer
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Domain.Customer")]
public class CustomerEntityTests
{
    [Test]
    public void Create_SetsAllProperties()
    {
        var c = Customer.Create("Acme", "1 Main St", "555-0000",
                                isExisting: true, contractDetails: "Tier1");

        Assert.Multiple(() =>
        {
            Assert.That(c.Name, Is.EqualTo("Acme"));
            Assert.That(c.Address, Is.EqualTo("1 Main St"));
            Assert.That(c.ContactNo, Is.EqualTo("555-0000"));
            Assert.That(c.IsExisting, Is.True);
            Assert.That(c.ContractDetails, Is.EqualTo("Tier1"));
        });
    }

    [Test]
    public void Create_NullContractDetails_IsAllowed()
    {
        var c = Customer.Create("X", "X", "X", false, null);

        Assert.That(c.ContractDetails, Is.Null);
    }

    [Test]
    public void Create_IsExistingFalse_SetsProperly()
    {
        var c = Customer.Create("New", "Addr", "555", false);

        Assert.That(c.IsExisting, Is.False);
    }

    [Test]
    public void Create_InitializesEmptyQuotesCollection()
    {
        var c = Customer.Create("X", "X", "X", false);

        Assert.That(c.Quotes, Is.Empty);
    }
}


// ─────────────────────────────────────────────────────────────────────────────
// A4. MarginConfig
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Domain.MarginConfig")]
public class MarginConfigEntityTests
{
    [Test]
    public void Create_GlobalLevel_SetsProperties()
    {
        var mc = MarginConfig.Create(MarginLevel.Global, 0.15m);

        Assert.Multiple(() =>
        {
            Assert.That(mc.Level, Is.EqualTo(MarginLevel.Global));
            Assert.That(mc.MarginPercent, Is.EqualTo(0.15m));
            Assert.That(mc.GroupId, Is.Null);
            Assert.That(mc.UserId, Is.Null);
        });
    }

    [Test]
    public void Create_GroupLevel_SetsGroupId()
    {
        var mc = MarginConfig.Create(MarginLevel.Group, 0.20m, groupId: "G1");

        Assert.That(mc.GroupId, Is.EqualTo("G1"));
    }

    [Test]
    public void Create_IndividualLevel_SetsUserId()
    {
        var mc = MarginConfig.Create(MarginLevel.Individual, 0.25m, userId: 42);

        Assert.That(mc.UserId, Is.EqualTo(42));
    }

    [Test]
    public void UpdatePercent_ChangesMarginPercent()
    {
        var mc = MarginConfig.Create(MarginLevel.Global, 0.10m);

        mc.UpdatePercent(0.30m);

        Assert.That(mc.MarginPercent, Is.EqualTo(0.30m));
    }

    [Test]
    public void UpdatePercent_ToZero_IsAllowed()
    {
        var mc = MarginConfig.Create(MarginLevel.Global, 0.10m);

        mc.UpdatePercent(0m);

        Assert.That(mc.MarginPercent, Is.EqualTo(0m));
    }

    [Test]
    public void UpdatePercent_UpdatesTimestamp()
    {
        var mc = MarginConfig.Create(MarginLevel.Global, 0.10m);
        var before = mc.UpdatedAt;

        System.Threading.Thread.Sleep(5); // ensure clock advances
        mc.UpdatePercent(0.99m);

        Assert.That(mc.UpdatedAt, Is.GreaterThan(before));
    }
}


// ─────────────────────────────────────────────────────────────────────────────
// A5. MasterComponent
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Domain.MasterComponent")]
public class MasterComponentEntityTests
{
    [Test]
    public void Create_SetsAllProperties()
    {
        var mc = MasterComponent.Create(
            "Hardware", "Bolt", "Standard bolt", 2.50m, updatedByUserId: 1);

        Assert.Multiple(() =>
        {
            Assert.That(mc.ComponentType, Is.EqualTo("Hardware"));
            Assert.That(mc.Name, Is.EqualTo("Bolt"));
            Assert.That(mc.Description, Is.EqualTo("Standard bolt"));
            Assert.That(mc.DefaultCost, Is.EqualTo(2.50m));
            Assert.That(mc.IsActive, Is.True);
            Assert.That(mc.UpdatedByUserId, Is.EqualTo(1));
        });
    }

    [Test]
    public void Create_IsActiveTrueByDefault()
    {
        var mc = MasterComponent.Create("T", "N", "D", 1m, 1);

        Assert.That(mc.IsActive, Is.True);
    }

    [Test]
    public void Update_ChangesAllFields()
    {
        var mc = MasterComponent.Create("Type", "Old", "Old Desc", 10m, 1);

        mc.Update("New", "New Desc", 99m, false, updatedByUserId: 5);

        Assert.Multiple(() =>
        {
            Assert.That(mc.Name, Is.EqualTo("New"));
            Assert.That(mc.Description, Is.EqualTo("New Desc"));
            Assert.That(mc.DefaultCost, Is.EqualTo(99m));
            Assert.That(mc.IsActive, Is.False);
            Assert.That(mc.UpdatedByUserId, Is.EqualTo(5));
        });
    }

    [Test]
    public void Update_ReactivatesComponent_WhenIsActiveSetToTrue()
    {
        var mc = MasterComponent.Create("T", "N", "D", 10m, 1);
        mc.Update("N", "D", 10m, false, 1); // deactivate

        mc.Update("N", "D", 10m, true, 1);  // reactivate

        Assert.That(mc.IsActive, Is.True);
    }

    [Test]
    public void Update_UpdatesTimestamp()
    {
        var mc = MasterComponent.Create("T", "N", "D", 10m, 1);
        var before = mc.UpdatedAt;

        System.Threading.Thread.Sleep(5);
        mc.Update("N2", "D2", 20m, true, 2);

        Assert.That(mc.UpdatedAt, Is.GreaterThan(before));
    }
}


// ─────────────────────────────────────────────────────────────────────────────
// A6. AuditLog
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Domain.AuditLog")]
public class AuditLogEntityTests
{
    [Test]
    public void Create_SetsAllProperties()
    {
        var log = AuditLog.Create(
            "Quote", entityId: 10, "Created",
            performedByUserId: 5, oldValues: null, newValues: "{\"Status\":\"Draft\"}");

        Assert.Multiple(() =>
        {
            Assert.That(log.EntityType, Is.EqualTo("Quote"));
            Assert.That(log.EntityId, Is.EqualTo(10));
            Assert.That(log.Action, Is.EqualTo("Created"));
            Assert.That(log.PerformedByUserId, Is.EqualTo(5));
            Assert.That(log.OldValues, Is.Null);
            Assert.That(log.NewValues, Is.EqualTo("{\"Status\":\"Draft\"}"));
        });
    }

    [Test]
    public void Create_WithOldAndNewValues_SetsBothFields()
    {
        var log = AuditLog.Create(
            "User", 1, "Updated", 3,
            oldValues: "{\"IsActive\":true}", newValues: "{\"IsActive\":false}");

        Assert.Multiple(() =>
        {
            Assert.That(log.OldValues, Is.EqualTo("{\"IsActive\":true}"));
            Assert.That(log.NewValues, Is.EqualTo("{\"IsActive\":false}"));
        });
    }

    [Test]
    public void Create_SetsPerformedAtToUtcNow()
    {
        var before = DateTime.UtcNow.AddSeconds(-1);

        var log = AuditLog.Create("Quote", 1, "Test", 1);

        Assert.That(log.PerformedAt, Is.GreaterThan(before));
    }
}


// ─────────────────────────────────────────────────────────────────────────────
// A7. QuoteLineItem
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Domain.QuoteLineItem")]
public class QuoteLineItemEntityTests
{
    [Test]
    public void Create_SetsAllProperties()
    {
        var item = QuoteLineItem.Create(
            quoteId: 5, "Equipment", "Server Rack",
            cost: 1200m, masterComponentId: 3);

        Assert.Multiple(() =>
        {
            Assert.That(item.QuoteId, Is.EqualTo(5));
            Assert.That(item.ComponentType, Is.EqualTo("Equipment"));
            Assert.That(item.Description, Is.EqualTo("Server Rack"));
            Assert.That(item.Cost, Is.EqualTo(1200m));
            Assert.That(item.MasterComponentId, Is.EqualTo(3));
        });
    }

    [Test]
    public void Create_NullMasterComponentId_IsAllowed()
    {
        var item = QuoteLineItem.Create(1, "Labour", "Wiring", 50m, null);

        Assert.That(item.MasterComponentId, Is.Null);
    }

    [Test]
    public void Create_SetsCreatedAtToUtcNow()
    {
        var before = DateTime.UtcNow.AddSeconds(-1);

        var item = QuoteLineItem.Create(1, "T", "D", 10m, null);

        Assert.That(item.CreatedAt, Is.GreaterThan(before));
    }
}


// ══════════════════════════════════════════════════════════════════════════════
// PART B — APPLICATION HANDLER TESTS (NSubstitute for dependencies)
// ══════════════════════════════════════════════════════════════════════════════

// ─────────────────────────────────────────────────────────────────────────────
// B1. Auth — LoginCommandHandler
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Handlers.Auth")]
public class LoginCommandHandlerTests
{
    private IUserRepository _users = null!;
    private IUnitOfWork _uow = null!;
    private IPasswordService _passwords = null!;
    private IJwtService _jwt = null!;
    private LoginCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _users = Substitute.For<IUserRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Users.Returns(_users);
        _passwords = Substitute.For<IPasswordService>();
        _jwt = Substitute.For<IJwtService>();
        _handler = new LoginCommandHandler(_uow, _passwords, _jwt);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public async Task HandleAsync_ValidCredentials_ReturnsLoginResponse()
    {
        var user = User.Create("Alice", "a@b.com", "hashed", UserRole.Admin, "G1");
        var expires = DateTime.UtcNow.AddHours(1);
        _users.GetByEmailAsync("a@b.com", Arg.Any<CancellationToken>()).Returns(user);
        _passwords.Verify("secret", "hashed").Returns(true);
        _jwt.GenerateToken(Arg.Any<int>(), "a@b.com", "Alice", "Admin", "G1")
            .Returns(("tok123", expires));

        var result = await _handler.HandleAsync(new LoginCommand("a@b.com", "secret"));

        Assert.Multiple(() =>
        {
            Assert.That(result.Token, Is.EqualTo("tok123"));
            Assert.That(result.Email, Is.EqualTo("a@b.com"));
            Assert.That(result.Role, Is.EqualTo("Admin"));
        });
    }

    [Test]
    public void HandleAsync_UserNotFound_ThrowsDomainException()
    {
        _users.GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
              .ReturnsNull();

        Assert.ThrowsAsync<DomainException>(() =>
            _handler.HandleAsync(new LoginCommand("no@one.com", "pw")));
    }

    [Test]
    public void HandleAsync_WrongPassword_ThrowsDomainException()
    {
        var user = User.Create("Alice", "a@b.com", "hashed", UserRole.Admin);
        _users.GetByEmailAsync("a@b.com", Arg.Any<CancellationToken>()).Returns(user);
        _passwords.Verify("wrong", "hashed").Returns(false);

        Assert.ThrowsAsync<DomainException>(() =>
            _handler.HandleAsync(new LoginCommand("a@b.com", "wrong")));
    }

    [Test]
    public void HandleAsync_InactiveAccount_ThrowsDomainException()
    {
        var user = User.Create("Alice", "a@b.com", "hashed", UserRole.Admin);
        user.Update("Alice", null, null, isActive: false);
        _users.GetByEmailAsync("a@b.com", Arg.Any<CancellationToken>()).Returns(user);
        _passwords.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(true);

        Assert.ThrowsAsync<DomainException>(() =>
            _handler.HandleAsync(new LoginCommand("a@b.com", "pw")));
    }

    [Test]
    public async Task HandleAsync_CallsJwt_WithCorrectParameters()
    {
        var user = User.Create("Bob", "b@b.com", "h", UserRole.SalesManager, "G2");
        var expires = DateTime.UtcNow.AddHours(1);
        _users.GetByEmailAsync("b@b.com", Arg.Any<CancellationToken>()).Returns(user);
        _passwords.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _jwt.GenerateToken(Arg.Any<int>(), "b@b.com", "Bob", "SalesManager", "G2")
            .Returns(("t", expires));

        await _handler.HandleAsync(new LoginCommand("b@b.com", "pw"));

        _jwt.Received(1)
            .GenerateToken(Arg.Any<int>(), "b@b.com", "Bob", "SalesManager", "G2");
    }

    [Test]
    public async Task HandleAsync_VerifiesPasswordHash()
    {
        var user = User.Create("X", "x@x.com", "stored_hash", UserRole.Admin);
        var expires = DateTime.UtcNow.AddHours(1);
        _users.GetByEmailAsync("x@x.com", Arg.Any<CancellationToken>()).Returns(user);
        _passwords.Verify("plain", "stored_hash").Returns(true);
        _jwt.GenerateToken(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<string>(),
                           Arg.Any<string>(), Arg.Any<string?>())
            .Returns(("t", expires));

        await _handler.HandleAsync(new LoginCommand("x@x.com", "plain"));

        _passwords.Received(1).Verify("plain", "stored_hash");
    }
}


// ─────────────────────────────────────────────────────────────────────────────
// B2. Users
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Handlers.Users")]
public class GetAllUsersHandlerTests
{
    private IUserRepository _users = null!;
    private IUnitOfWork _uow = null!;
    private GetAllUsersHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _users = Substitute.For<IUserRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Users.Returns(_users);
        _handler = new GetAllUsersHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public async Task HandleAsync_ReturnsMappedUserDtos()
    {
        _users.GetAllAsync(Arg.Any<CancellationToken>())
              .Returns(new List<User>
              {
                  User.Create("Alice", "a@a.com", "h", UserRole.Admin),
                  User.Create("Bob",   "b@b.com", "h", UserRole.SalesRep)
              });

        var result = await _handler.HandleAsync(new GetAllUsersQuery());

        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Count.EqualTo(2));
            Assert.That(result[0].Email, Is.EqualTo("a@a.com"));
            Assert.That(result[1].Email, Is.EqualTo("b@b.com"));
        });
    }

    [Test]
    public async Task HandleAsync_EmptyRepository_ReturnsEmptyList()
    {
        _users.GetAllAsync(Arg.Any<CancellationToken>()).Returns(new List<User>());

        var result = await _handler.HandleAsync(new GetAllUsersQuery());

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task HandleAsync_CallsGetAllAsync_ExactlyOnce()
    {
        _users.GetAllAsync(Arg.Any<CancellationToken>()).Returns(new List<User>());

        await _handler.HandleAsync(new GetAllUsersQuery());

        await _users.Received(1).GetAllAsync(Arg.Any<CancellationToken>());
    }
}


[TestFixture]
[Category("Handlers.Users")]
public class GetUserByIdHandlerTests
{
    private IUserRepository _users = null!;
    private IUnitOfWork _uow = null!;
    private GetUserByIdHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _users = Substitute.For<IUserRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Users.Returns(_users);
        _handler = new GetUserByIdHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public async Task HandleAsync_UserFound_ReturnsMappedDto()
    {
        var user = User.Create("Alice", "a@a.com", "h", UserRole.Admin);
        _users.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(user);

        var result = await _handler.HandleAsync(new GetUserByIdQuery(1));

        Assert.That(result.Email, Is.EqualTo("a@a.com"));
    }

    [Test]
    public void HandleAsync_UserNotFound_ThrowsNotFoundException()
    {
        _users.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
              .ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(new GetUserByIdQuery(999)));
    }

    [Test]
    public async Task HandleAsync_CallsRepositoryWithCorrectId()
    {
        _users.GetByIdAsync(7, Arg.Any<CancellationToken>())
              .Returns(User.Create("X", "x@x.com", "h", UserRole.SalesRep));

        await _handler.HandleAsync(new GetUserByIdQuery(7));

        await _users.Received(1).GetByIdAsync(7, Arg.Any<CancellationToken>());
    }
}


[TestFixture]
[Category("Handlers.Users")]
public class CreateUserHandlerTests
{
    private IUserRepository _users = null!;
    private IUnitOfWork _uow = null!;
    private IPasswordService _passwords = null!;
    private CreateUserHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _users = Substitute.For<IUserRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Users.Returns(_users);
        _passwords = Substitute.For<IPasswordService>();
        _handler = new CreateUserHandler(_uow, _passwords);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public async Task HandleAsync_ValidCommand_AddsUserAndCommits()
    {
        _users.EmailExistsAsync("new@test.com", null, Arg.Any<CancellationToken>())
              .Returns(false);
        _passwords.Hash("pass").Returns("hashed");

        await _handler.HandleAsync(
            new CreateUserCommand("Bob", "new@test.com", "pass", "SalesRep", null));

        await _users.Received(1).AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
        await _uow.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task HandleAsync_ReturnsMappedDto_WithCorrectEmail()
    {
        _users.EmailExistsAsync(Arg.Any<string>(), null, Arg.Any<CancellationToken>())
              .Returns(false);
        _passwords.Hash(Arg.Any<string>()).Returns("h");

        var result = await _handler.HandleAsync(
            new CreateUserCommand("Bob", "bob@test.com", "pass", "Admin", null));

        Assert.That(result.Email, Is.EqualTo("bob@test.com"));
    }

    [Test]
    public void HandleAsync_DuplicateEmail_ThrowsConflictException()
    {
        _users.EmailExistsAsync("dup@test.com", null, Arg.Any<CancellationToken>())
              .Returns(true);

        Assert.ThrowsAsync<ConflictException>(() =>
            _handler.HandleAsync(
                new CreateUserCommand("X", "dup@test.com", "pw", "SalesRep", null)));
    }

    [Test]
    public void HandleAsync_InvalidRole_ThrowsDomainException()
    {
        _users.EmailExistsAsync(Arg.Any<string>(), null, Arg.Any<CancellationToken>())
              .Returns(false);

        Assert.ThrowsAsync<DomainException>(() =>
            _handler.HandleAsync(
                new CreateUserCommand("X", "x@x.com", "pw", "GodMode", null)));
    }

    [Test]
    public async Task HandleAsync_HashesPasswordBeforeStoring()
    {
        _users.EmailExistsAsync(Arg.Any<string>(), null, Arg.Any<CancellationToken>())
              .Returns(false);
        _passwords.Hash("plaintext").Returns("$2a$hashed");

        await _handler.HandleAsync(
            new CreateUserCommand("Y", "y@y.com", "plaintext", "Admin", null));

        _passwords.Received(1).Hash("plaintext");
    }
}


[TestFixture]
[Category("Handlers.Users")]
public class UpdateUserHandlerTests
{
    private IUserRepository _users = null!;
    private IUnitOfWork _uow = null!;
    private UpdateUserHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _users = Substitute.For<IUserRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Users.Returns(_users);
        _handler = new UpdateUserHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public async Task HandleAsync_UserFound_CommitsChanges()
    {
        _users.GetByIdAsync(3, Arg.Any<CancellationToken>())
              .Returns(User.Create("Alice", "a@a.com", "h", UserRole.SalesRep));

        await _handler.HandleAsync(
            new UpdateUserCommand(3, "NewName", "SalesManager", null, true));

        await _uow.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public void HandleAsync_UserNotFound_ThrowsNotFoundException()
    {
        _users.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(new UpdateUserCommand(99, "X", null, null, true)));
    }

    [Test]
    public void HandleAsync_InvalidRole_ThrowsDomainException()
    {
        _users.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
              .Returns(User.Create("X", "x@x.com", "h", UserRole.Admin));

        Assert.ThrowsAsync<DomainException>(() =>
            _handler.HandleAsync(new UpdateUserCommand(1, "X", "GodMode", null, true)));
    }

    [Test]
    public async Task HandleAsync_NullRole_DoesNotThrowAndCommits()
    {
        _users.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
              .Returns(User.Create("X", "x@x.com", "h", UserRole.Admin));

        Assert.DoesNotThrowAsync(() =>
            _handler.HandleAsync(new UpdateUserCommand(1, "X", null, null, true)));
        await _uow.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task HandleAsync_ValidRoleString_ReturnsDtoWithUpdatedRole()
    {
        _users.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
              .Returns(User.Create("X", "x@x.com", "h", UserRole.SalesRep));

        var result = await _handler.HandleAsync(
            new UpdateUserCommand(1, "X", "Admin", null, true));

        Assert.That(result.Role, Is.EqualTo("Admin"));
    }
}


[TestFixture]
[Category("Handlers.Users")]
public class ToggleUserActiveHandlerTests
{
    private IUserRepository _users = null!;
    private IUnitOfWork _uow = null!;
    private ToggleUserActiveHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _users = Substitute.For<IUserRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Users.Returns(_users);
        _handler = new ToggleUserActiveHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public void HandleAsync_SameIdAndRequestedBy_ThrowsDomainException()
    {
        Assert.ThrowsAsync<DomainException>(() =>
            _handler.HandleAsync(new ToggleUserActiveCommand(Id: 5, RequestedByUserId: 5)));
    }

    [Test]
    public void HandleAsync_UserNotFound_ThrowsNotFoundException()
    {
        _users.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(new ToggleUserActiveCommand(Id: 9, RequestedByUserId: 1)));
    }

    [Test]
    public async Task HandleAsync_ActiveUser_ReturnsIsActiveFalse()
    {
        var user = User.Create("X", "x@x.com", "h", UserRole.Admin);
        _users.GetByIdAsync(9, Arg.Any<CancellationToken>()).Returns(user);

        var result = await _handler.HandleAsync(
            new ToggleUserActiveCommand(Id: 9, RequestedByUserId: 1));

        Assert.That(result, Is.False); // was active → now inactive
    }

    [Test]
    public async Task HandleAsync_InactiveUser_ReturnsIsActiveTrue()
    {
        var user = User.Create("X", "x@x.com", "h", UserRole.Admin);
        user.Update("X", null, null, isActive: false); // deactivate first
        _users.GetByIdAsync(9, Arg.Any<CancellationToken>()).Returns(user);

        var result = await _handler.HandleAsync(
            new ToggleUserActiveCommand(Id: 9, RequestedByUserId: 1));

        Assert.That(result, Is.True);
    }

    [Test]
    public async Task HandleAsync_ValidRequest_Commits()
    {
        _users.GetByIdAsync(9, Arg.Any<CancellationToken>())
              .Returns(User.Create("X", "x@x.com", "h", UserRole.Admin));

        await _handler.HandleAsync(new ToggleUserActiveCommand(Id: 9, RequestedByUserId: 1));

        await _uow.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }
}


// ─────────────────────────────────────────────────────────────────────────────
// B3. Customers
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Handlers.Customers")]
public class GetCustomersHandlerTests
{
    private ICustomerRepository _customerRepo = null!;
    private IUnitOfWork _uow = null!;
    private GetCustomersHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _customerRepo = Substitute.For<ICustomerRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Customers.Returns(_customerRepo);
        _handler = new GetCustomersHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public async Task HandleAsync_ReturnsAllMappedCustomers()
    {
        _customerRepo.SearchAsync(null, Arg.Any<CancellationToken>())
                     .Returns(new List<Customer>
                     {
                         Customer.Create("Acme",   "A", "1", true),
                         Customer.Create("Globex", "B", "2", false)
                     });

        var result = await _handler.HandleAsync(new GetCustomersQuery(null));

        Assert.That(result, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task HandleAsync_SearchTerm_ForwardedToRepository()
    {
        _customerRepo.SearchAsync("Acme", Arg.Any<CancellationToken>())
                     .Returns(new List<Customer>
                     {
                         Customer.Create("Acme", "A", "1", true)
                     });

        var result = await _handler.HandleAsync(new GetCustomersQuery("Acme"));

        Assert.That(result, Has.Count.EqualTo(1));
        await _customerRepo.Received(1)
                           .SearchAsync("Acme", Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task HandleAsync_EmptyResult_ReturnsEmptyList()
    {
        _customerRepo.SearchAsync(Arg.Any<string?>(), Arg.Any<CancellationToken>())
                     .Returns(new List<Customer>());

        var result = await _handler.HandleAsync(new GetCustomersQuery("Nobody"));

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task HandleAsync_MapsNameCorrectly()
    {
        _customerRepo.SearchAsync(null, Arg.Any<CancellationToken>())
                     .Returns(new List<Customer>
                     {
                         Customer.Create("SomeCo", "Addr", "555", true)
                     });

        var result = await _handler.HandleAsync(new GetCustomersQuery(null));

        Assert.That(result[0].Name, Is.EqualTo("SomeCo"));
    }
}


// ─────────────────────────────────────────────────────────────────────────────
// B4. Quote Queries
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Handlers.QuoteQueries")]
public class GetAllQuotesHandlerTests
{
    private IQuoteRepository _quotes = null!;
    private IUnitOfWork _uow = null!;
    private GetAllQuotesHandler _handler = null!;

    // Helper: bare Quote stub (no navigation props needed for summary mapping)
    private static QuoteClean.Domain.Entities.Quote StubQuote()
    {
        var q = Substitute.For<QuoteClean.Domain.Entities.Quote>();
        q.Id.Returns(1);
        q.QuoteId.Returns("Q-001");
        q.QuoteName.Returns("Test");
        q.Customer.Returns(Customer.Create("C", "A", "T", true));
        q.CreatedBy.Returns(User.Create("U", "u@u.com", "h", UserRole.Admin));
        q.CreatedByUserId.Returns(1);
        q.VersionNumber.Returns(1);
        q.IsFinal.Returns(false);
        q.TotalCost.Returns(100m);
        q.MarginPercent.Returns(10m);
        q.FinalPrice.Returns(111.11m);
        q.Status.Returns(QuoteStatus.Draft);
        q.CreatedAt.Returns(DateTime.UtcNow);
        return q;
    }

    [SetUp]
    public void SetUp()
    {
        _quotes = Substitute.For<IQuoteRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Quotes.Returns(_quotes);
        _handler = new GetAllQuotesHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public async Task HandleAsync_AdminRole_PassesNullUserId()
    {
        _quotes.GetAllWithDetailsAsync(null, Arg.Any<CancellationToken>())
               .Returns(new List<QuoteClean.Domain.Entities.Quote>());

        await _handler.HandleAsync(
            new GetAllQuotesQuery(ForUserId: 10, CallerRole: UserRole.Admin));

        await _quotes.Received(1)
                     .GetAllWithDetailsAsync(null, Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task HandleAsync_SalesManagerRole_PassesNullUserId()
    {
        _quotes.GetAllWithDetailsAsync(null, Arg.Any<CancellationToken>())
               .Returns(new List<QuoteClean.Domain.Entities.Quote>());

        await _handler.HandleAsync(
            new GetAllQuotesQuery(ForUserId: 5, CallerRole: UserRole.SalesManager));

        await _quotes.Received(1)
                     .GetAllWithDetailsAsync(null, Arg.Any<CancellationToken>());
    }
   

    [Test]
    public async Task HandleAsync_EmptyRepository_ReturnsEmptyList()
    {
        _quotes.GetAllWithDetailsAsync(Arg.Any<int?>(), Arg.Any<CancellationToken>())
               .Returns(new List<QuoteClean.Domain.Entities.Quote>());

        var result = await _handler.HandleAsync(
            new GetAllQuotesQuery(null, UserRole.Admin));

        Assert.That(result, Is.Empty);
    }
}


[TestFixture]
[Category("Handlers.QuoteQueries")]
public class GetQuoteByIdHandlerTests
{
    private IQuoteRepository _quotes = null!;
    private IUnitOfWork _uow = null!;
    private GetQuoteByIdHandler _handler = null!;

    private static QuoteClean.Domain.Entities.Quote StubQuoteWithOwner(int id, int ownerId,
        QuoteStatus status = QuoteStatus.Draft)
    {
        var q = Substitute.For<QuoteClean.Domain.Entities.Quote>();
        q.Id.Returns(id);
        q.QuoteId.Returns($"Q-{id:000}");
        q.QuoteName.Returns("Test");
        q.Customer.Returns(Customer.Create("C", "A", "T", true));
        q.CreatedBy.Returns(User.Create("U", "u@u.com", "h", UserRole.Admin));
        q.CreatedByUserId.Returns(ownerId);
        q.VersionNumber.Returns(1);
        q.IsFinal.Returns(false);
        q.TotalCost.Returns(0m);
        q.MarginPercent.Returns(0m);
        q.FinalPrice.Returns(0m);
        q.MarginLevel.Returns(MarginLevel.None);
        q.Status.Returns(status);
        q.LineItems.Returns(new List<QuoteLineItem>());
        q.CreatedAt.Returns(DateTime.UtcNow);
        return q;
    }

    [SetUp]
    public void SetUp()
    {
        _quotes = Substitute.For<IQuoteRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Quotes.Returns(_quotes);
        _handler = new GetQuoteByIdHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();
   
    [Test]
    public void HandleAsync_QuoteNotFound_ThrowsNotFoundException()
    {
        _quotes.GetWithDetailsAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
               .ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(
                new GetQuoteByIdQuery(Id: 999, CallerId: 1, CallerRole: UserRole.Admin)));
    }
}


[TestFixture]
[Category("Handlers.QuoteQueries")]
public class GetVersionsHandlerTests
{
    private IQuoteRepository _quotes = null!;
    private IUnitOfWork _uow = null!;
    private GetVersionsHandler _handler = null!;

    private static QuoteClean.Domain.Entities.Quote StubVersionQuote(int id, int parentId, int versionNumber)
    {
        var q = Substitute.For<QuoteClean.Domain.Entities.Quote>();
        q.Id.Returns(id);
        q.QuoteId.Returns($"Q-{id:000}");
        q.ParentQuoteId.Returns(parentId);
        q.VersionNumber.Returns(versionNumber);
        q.TotalCost.Returns(0m);
        q.MarginPercent.Returns(0m);
        q.MarginLevel.Returns(MarginLevel.None);
        q.FinalPrice.Returns(0m);
        q.IsFinal.Returns(false);
        q.Status.Returns(QuoteStatus.Draft);
        return q;
    }

    [SetUp]
    public void SetUp()
    {
        _quotes = Substitute.For<IQuoteRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Quotes.Returns(_quotes);
        _handler = new GetVersionsHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public void HandleAsync_QuoteNotFound_ThrowsNotFoundException()
    {
        _quotes.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
               .ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(new GetVersionsQuery(QuoteId: 999)));
    }   
}


[TestFixture]
[Category("Handlers.QuoteQueries")]
public class GetQuoteMarginHandlerTests
{
    private IQuoteRepository _quotes = null!;
    private IUnitOfWork _uow = null!;
    private GetQuoteMarginHandler _handler = null!;

    private static QuoteClean.Domain.Entities.Quote StubMarginQuote(
        int id, decimal marginPercent, MarginLevel level, decimal finalPrice)
    {
        var q = Substitute.For<QuoteClean.Domain.Entities.Quote>();
        q.Id.Returns(id);
        q.MarginPercent.Returns(marginPercent);
        q.MarginLevel.Returns(level);
        q.FinalPrice.Returns(finalPrice);
        return q;
    }

    [SetUp]
    public void SetUp()
    {
        _quotes = Substitute.For<IQuoteRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Quotes.Returns(_quotes);
        _handler = new GetQuoteMarginHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public void HandleAsync_QuoteNotFound_ThrowsNotFoundException()
    {
        _quotes.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
               .ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(new GetQuoteMarginQuery(QuoteId: 404)));
    }

    
}


// ─────────────────────────────────────────────────────────────────────────────
// B5. Quote Commands
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Handlers.QuoteCommands")]
public class AddLineItemHandlerTests
{
    private IQuoteRepository _quotes = null!;
    private IUnitOfWork _uow = null!;
    private AddLineItemHandler _handler = null!;

    private static QuoteClean.Domain.Entities.Quote RealDraftQuote(int id = 1, int ownerId = 1)
    {
        var q = QuoteClean.Domain.Entities.Quote.Create($"Q-{id:000}", "Test Quote", customerId: 1,
                             createdByUserId: ownerId, DateTime.Today, 0m, MarginLevel.None);
        // attach navigation stubs required for Mapper.ToDto
        return q;
    }

    [SetUp]
    public void SetUp()
    {
        _quotes = Substitute.For<IQuoteRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Quotes.Returns(_quotes);
        _handler = new AddLineItemHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public void HandleAsync_QuoteNotFound_ThrowsNotFoundException()
    {
        _quotes.GetWithDetailsAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
               .ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(
                new AddLineItemCommand(99, "T", "D", 10m, null, 1, UserRole.Admin)));
    }
}


[TestFixture]
[Category("Handlers.QuoteCommands")]
public class RemoveLineItemHandlerTests
{
    private IQuoteRepository _quotes = null!;
    private IUnitOfWork _uow = null!;
    private RemoveLineItemHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _quotes = Substitute.For<IQuoteRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Quotes.Returns(_quotes);
        _handler = new RemoveLineItemHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public void HandleAsync_QuoteNotFound_ThrowsNotFoundException()
    {
        _quotes.GetWithDetailsAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
               .ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(new RemoveLineItemCommand(99, 1, 1, UserRole.Admin)));
    }

    
    

   
}


[TestFixture]
[Category("Handlers.QuoteCommands")]
public class FinalizeQuoteHandlerTests
{
    private IQuoteRepository _quotes = null!;
    private IUnitOfWork _uow = null!;
    private IAuditService _audit = null!;
    private FinalizeQuoteHandler _handler = null!;

    private QuoteClean.Domain.Entities.Quote StubDraftQuote(int id, int ownerId, int parentId = 0, bool isFinal = false)
    {
        var q = Substitute.For<QuoteClean.Domain.Entities.Quote>();
        q.Id.Returns(id);
        q.CreatedByUserId.Returns(ownerId);
        q.ParentQuoteId.Returns(parentId);
        q.IsFinal.Returns(isFinal);
        q.LineItems.Returns(new List<QuoteLineItem>());
        return q;
    }

    [SetUp]
    public void SetUp()
    {
        _quotes = Substitute.For<IQuoteRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Quotes.Returns(_quotes);
        _audit = Substitute.For<IAuditService>();
        _handler = new FinalizeQuoteHandler(_uow, _audit);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public void HandleAsync_QuoteNotFound_ThrowsNotFoundException()
    {
        _quotes.GetWithDetailsAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
               .ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(new FinalizeQuoteCommand(99, 1, UserRole.Admin)));
    }
}


[TestFixture]
[Category("Handlers.QuoteCommands")]
public class SubmitQuoteHandlerTests
{
    private IQuoteRepository _quotes = null!;
    private IUnitOfWork _uow = null!;
    private IAuditService _audit = null!;
    private SubmitQuoteHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _quotes = Substitute.For<IQuoteRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Quotes.Returns(_quotes);
        _audit = Substitute.For<IAuditService>();
        _handler = new SubmitQuoteHandler(_uow, _audit);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public void HandleAsync_QuoteNotFound_ThrowsNotFoundException()
    {
        _quotes.GetWithDetailsAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
               .ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(new SubmitQuoteCommand(99, 1, UserRole.Admin)));
    }

  

   
   
}


[TestFixture]
[Category("Handlers.QuoteCommands")]
public class ApproveQuoteHandlerTests
{
    private IQuoteRepository _quotes = null!;
    private IUnitOfWork _uow = null!;
    private IAuditService _audit = null!;
    private ApproveQuoteHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _quotes = Substitute.For<IQuoteRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Quotes.Returns(_quotes);
        _audit = Substitute.For<IAuditService>();
        _handler = new ApproveQuoteHandler(_uow, _audit);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public void HandleAsync_QuoteNotFound_ThrowsNotFoundException()
    {
        _quotes.GetWithDetailsAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
               .ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(new ApproveQuoteCommand(99, "Approve", null, 1)));
    }
   
}


[TestFixture]
[Category("Handlers.QuoteCommands")]
public class ExportQuoteHandlerTests
{
    private IQuoteRepository _quotes = null!;
    private IUnitOfWork _uow = null!;
    private IExportService _export = null!;
    private ExportQuoteHandler _handler = null!;

    private QuoteClean.Domain.Entities.Quote StubExportableQuote(int id, int ownerId, QuoteStatus status)
    {
        var q = Substitute.For<QuoteClean.Domain.Entities.Quote>();
        q.Id.Returns(id);
        q.QuoteId.Returns($"Q-{id:000}");
        q.CreatedByUserId.Returns(ownerId);
        q.VersionNumber.Returns(1);
        q.QuoteName.Returns("Test Quote");
        q.Customer.Returns(Customer.Create("C", "Addr", "555", true));
        q.QuoteDate.Returns(DateTime.Today);
        q.Status.Returns(status);
        q.TotalCost.Returns(1000m);
        q.MarginPercent.Returns(20m);
        q.MarginLevel.Returns(MarginLevel.Global);
        q.FinalPrice.Returns(1250m);
        q.LineItems.Returns(new List<QuoteLineItem>());
        return q;
    }

    [SetUp]
    public void SetUp()
    {
        _quotes = Substitute.For<IQuoteRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Quotes.Returns(_quotes);
        _export = Substitute.For<IExportService>();
        _handler = new ExportQuoteHandler(_uow, _export);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public void HandleAsync_QuoteNotFound_ThrowsNotFoundException()
    {
        _quotes.GetWithDetailsAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
               .ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(new ExportQuoteCommand(99, 1, UserRole.Admin)));
    }

}


// ─────────────────────────────────────────────────────────────────────────────
// B6. Margin Features
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Handlers.Margins")]
public class GetAllMarginsHandlerTests
{
    private IMarginConfigRepository _marginRepo = null!;
    private IUnitOfWork _uow = null!;
    private GetAllMarginsHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _marginRepo = Substitute.For<IMarginConfigRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.MarginConfigs.Returns(_marginRepo);
        _handler = new GetAllMarginsHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public async Task HandleAsync_ReturnsMappedList()
    {
        _marginRepo.GetAllAsync(Arg.Any<CancellationToken>())
                   .Returns(new List<MarginConfig>
                   {
                       MarginConfig.Create(MarginLevel.Global, 0.10m),
                       MarginConfig.Create(MarginLevel.Group,  0.15m, "G1")
                   });

        var result = await _handler.HandleAsync(new GetAllMarginsQuery());

        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Count.EqualTo(2));
            Assert.That(result[0].Level, Is.EqualTo("Global"));
            Assert.That(result[1].Level, Is.EqualTo("Group"));
        });
    }

    [Test]
    public async Task HandleAsync_EmptyRepository_ReturnsEmptyList()
    {
        _marginRepo.GetAllAsync(Arg.Any<CancellationToken>())
                   .Returns(new List<MarginConfig>());

        var result = await _handler.HandleAsync(new GetAllMarginsQuery());

        Assert.That(result, Is.Empty);
    }
}


[TestFixture]
[Category("Handlers.Margins")]
public class UpsertMarginHandlerTests
{
    private IMarginConfigRepository _marginRepo = null!;
    private IUnitOfWork _uow = null!;
    private UpsertMarginHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _marginRepo = Substitute.For<IMarginConfigRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.MarginConfigs.Returns(_marginRepo);
        _handler = new UpsertMarginHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public void HandleAsync_InvalidLevel_ThrowsDomainException()
    {
        Assert.ThrowsAsync<DomainException>(() =>
            _handler.HandleAsync(new UpsertMarginCommand("INVALID", null, null, 10m)));
    }

    [Test]
    public void HandleAsync_MarginExactly100_ThrowsDomainException()
    {
        Assert.ThrowsAsync<DomainException>(() =>
            _handler.HandleAsync(new UpsertMarginCommand("Global", null, null, 100m)));
    }

    [Test]
    public void HandleAsync_NegativeMargin_ThrowsDomainException()
    {
        Assert.ThrowsAsync<DomainException>(() =>
            _handler.HandleAsync(new UpsertMarginCommand("Global", null, null, -0.01m)));
    }

    [Test]
    public void HandleAsync_GroupLevel_NullGroupId_ThrowsDomainException()
    {
        Assert.ThrowsAsync<DomainException>(() =>
            _handler.HandleAsync(new UpsertMarginCommand("Group", null, null, 10m)));
    }

    [Test]
    public void HandleAsync_IndividualLevel_NullUserId_ThrowsDomainException()
    {
        Assert.ThrowsAsync<DomainException>(() =>
            _handler.HandleAsync(new UpsertMarginCommand("Individual", null, null, 10m)));
    }

    [Test]
    public async Task HandleAsync_Global_ExistingConfig_UpdatesPercent()
    {
        var existing = MarginConfig.Create(MarginLevel.Global, 0.10m);
        _marginRepo.GetGlobalAsync(Arg.Any<CancellationToken>()).Returns(existing);

        await _handler.HandleAsync(new UpsertMarginCommand("Global", null, null, 0.25m));

        Assert.That(existing.MarginPercent, Is.EqualTo(0.25m));
        await _uow.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task HandleAsync_Global_NoConfig_CreatesAndAdds()
    {
        _marginRepo.GetGlobalAsync(Arg.Any<CancellationToken>()).ReturnsNull();

        await _handler.HandleAsync(new UpsertMarginCommand("Global", null, null, 0.20m));

        await _marginRepo.Received(1)
                         .AddAsync(Arg.Any<MarginConfig>(), Arg.Any<CancellationToken>());
        await _uow.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task HandleAsync_Group_ExistingConfig_Updates()
    {
        var existing = MarginConfig.Create(MarginLevel.Group, 0.15m, groupId: "G1");
        _marginRepo.GetByGroupAsync("G1", Arg.Any<CancellationToken>()).Returns(existing);

        await _handler.HandleAsync(new UpsertMarginCommand("Group", "G1", null, 0.20m));

        Assert.That(existing.MarginPercent, Is.EqualTo(0.20m));
    }

    [Test]
    public async Task HandleAsync_Individual_ExistingConfig_Updates()
    {
        var existing = MarginConfig.Create(MarginLevel.Individual, 0.35m, userId: 9);
        _marginRepo.GetByUserIdAsync(9, Arg.Any<CancellationToken>()).Returns(existing);

        await _handler.HandleAsync(new UpsertMarginCommand("Individual", null, 9, 0.40m));

        Assert.That(existing.MarginPercent, Is.EqualTo(0.40m));
    }

    [Test]
    public async Task HandleAsync_ValidGlobal_ReturnsDtoWithCorrectLevel()
    {
        _marginRepo.GetGlobalAsync(Arg.Any<CancellationToken>()).ReturnsNull();

        var result = await _handler.HandleAsync(
            new UpsertMarginCommand("Global", null, null, 0.10m));

        Assert.That(result.Level, Is.EqualTo("Global"));
    }
}


[TestFixture]
[Category("Handlers.Margins")]
public class DeleteMarginHandlerTests
{
    private IMarginConfigRepository _marginRepo = null!;
    private IUnitOfWork _uow = null!;
    private DeleteMarginHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _marginRepo = Substitute.For<IMarginConfigRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.MarginConfigs.Returns(_marginRepo);
        _handler = new DeleteMarginHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public void HandleAsync_ConfigNotFound_ThrowsNotFoundException()
    {
        _marginRepo.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
                   .ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(new DeleteMarginCommand(99)));
    }

    [Test]
    public async Task HandleAsync_ConfigFound_RemovesAndCommits()
    {
        var config = MarginConfig.Create(MarginLevel.Global, 0.10m);
        _marginRepo.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(config);

        await _handler.HandleAsync(new DeleteMarginCommand(5));

        _marginRepo.Received(1).Remove(config);
        await _uow.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }
}


// ─────────────────────────────────────────────────────────────────────────────
// B7. MasterComponent Features
// ─────────────────────────────────────────────────────────────────────────────
[TestFixture]
[Category("Handlers.MasterComponents")]
public class GetMasterComponentsHandlerTests
{
    private IMasterComponentRepository _mcRepo = null!;
    private IUnitOfWork _uow = null!;
    private GetMasterComponentsHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _mcRepo = Substitute.For<IMasterComponentRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.MasterComponents.Returns(_mcRepo);
        _handler = new GetMasterComponentsHandler(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public async Task HandleAsync_ReturnsActiveMasterComponents()
    {
        _mcRepo.GetActiveAsync(Arg.Any<CancellationToken>())
               .Returns(new List<MasterComponent>
               {
                   MasterComponent.Create("HW", "A", "D", 10m, 1),
                   MasterComponent.Create("SW", "B", "D", 20m, 1)
               });

        var result = await _handler.HandleAsync(new GetMasterComponentsQuery());

        Assert.That(result, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task HandleAsync_MapsComponentTypeCorrectly()
    {
        _mcRepo.GetActiveAsync(Arg.Any<CancellationToken>())
               .Returns(new List<MasterComponent>
               {
                   MasterComponent.Create("Electrical", "Switch", "Desc", 49m, 1)
               });

        var result = await _handler.HandleAsync(new GetMasterComponentsQuery());

        Assert.That(result[0].ComponentType, Is.EqualTo("Electrical"));
    }

    [Test]
    public async Task HandleAsync_EmptyList_ReturnsEmpty()
    {
        _mcRepo.GetActiveAsync(Arg.Any<CancellationToken>())
               .Returns(new List<MasterComponent>());

        var result = await _handler.HandleAsync(new GetMasterComponentsQuery());

        Assert.That(result, Is.Empty);
    }
}


[TestFixture]
[Category("Handlers.MasterComponents")]
public class CreateMasterComponentHandlerTests
{
    private IMasterComponentRepository _mcRepo = null!;
    private IUnitOfWork _uow = null!;
    private IAuditService _audit = null!;
    private CreateMasterComponentHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _mcRepo = Substitute.For<IMasterComponentRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.MasterComponents.Returns(_mcRepo);
        _audit = Substitute.For<IAuditService>();
        _handler = new CreateMasterComponentHandler(_uow, _audit);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public async Task HandleAsync_AddsComponentAndCommits()
    {
        await _handler.HandleAsync(
            new CreateMasterComponentCommand(
                "Electrical", "Switch", "Main switch", 49.99m, CreatedByUserId: 1));

        await _mcRepo.Received(1)
                     .AddAsync(Arg.Any<MasterComponent>(), Arg.Any<CancellationToken>());
        await _uow.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task HandleAsync_ReturnsDtoWithCorrectFields()
    {
        var result = await _handler.HandleAsync(
            new CreateMasterComponentCommand(
                "Plumbing", "Pipe", "PVC pipe", 9.99m, CreatedByUserId: 1));

        Assert.Multiple(() =>
        {
            Assert.That(result.ComponentType, Is.EqualTo("Plumbing"));
            Assert.That(result.Name, Is.EqualTo("Pipe"));
            Assert.That(result.DefaultCost, Is.EqualTo(9.99m));
            Assert.That(result.IsActive, Is.True);
        });
    }

   
}


[TestFixture]
[Category("Handlers.MasterComponents")]
public class UpdateMasterComponentHandlerTests
{
    private IMasterComponentRepository _mcRepo = null!;
    private IUnitOfWork _uow = null!;
    private IAuditService _audit = null!;
    private UpdateMasterComponentHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _mcRepo = Substitute.For<IMasterComponentRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.MasterComponents.Returns(_mcRepo);
        _audit = Substitute.For<IAuditService>();
        _handler = new UpdateMasterComponentHandler(_uow, _audit);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public void HandleAsync_ComponentNotFound_ThrowsNotFoundException()
    {
        _mcRepo.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
               .ReturnsNull();

        Assert.ThrowsAsync<NotFoundException>(() =>
            _handler.HandleAsync(
                new UpdateMasterComponentCommand(99, "X", "D", 1m, true, 1)));
    }

    [Test]
    public async Task HandleAsync_ComponentFound_UpdatesAndCommits()
    {
        var mc = MasterComponent.Create("T", "OldName", "D", 10m, 1);
        _mcRepo.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(mc);

        await _handler.HandleAsync(
            new UpdateMasterComponentCommand(1, "NewName", "NewDesc", 200m, false, 2));

        Assert.That(mc.Name, Is.EqualTo("NewName"));
        Assert.That(mc.DefaultCost, Is.EqualTo(200m));
        Assert.That(mc.IsActive, Is.False);
        await _uow.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task HandleAsync_LogsAuditWithUpdatedAction()
    {
        var mc = MasterComponent.Create("T", "N", "D", 1m, 1);
        _mcRepo.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(mc);

        await _handler.HandleAsync(
            new UpdateMasterComponentCommand(1, "N", "D", 1m, true, UpdatedByUserId: 5));

        await _audit.Received(1)
                    .LogAsync("MasterComponent", Arg.Any<int>(), "Updated",
                              5, Arg.Any<object>(), Arg.Any<object>(),
                              Arg.Any<CancellationToken>());
    }
}


// ══════════════════════════════════════════════════════════════════════════════
// PART C — MARGIN RESOLVER
// ══════════════════════════════════════════════════════════════════════════════
[TestFixture]
[Category("MarginResolver")]
public class MarginResolverTests
{
    private IUserRepository _users = null!;
    private IMarginConfigRepository _marginRepo = null!;
    private IUnitOfWork _uow = null!;
    private MarginResolver _resolver = null!;

    [SetUp]
    public void SetUp()
    {
        _users = Substitute.For<IUserRepository>();
        _marginRepo = Substitute.For<IMarginConfigRepository>();
        _uow = Substitute.For<IUnitOfWork>();
        _uow.Users.Returns(_users);
        _uow.MarginConfigs.Returns(_marginRepo);
        _resolver = new MarginResolver(_uow);
    }

    [TearDown]
    public void TearDown() => _uow.Dispose();

    [Test]
    public void ResolveAsync_UserNotFound_ThrowsInvalidOperationException()
    {
        _users.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
              .ReturnsNull();

        Assert.ThrowsAsync<InvalidOperationException>(() =>
            _resolver.ResolveAsync(userId: 99));
    }

    [Test]
    public async Task ResolveAsync_IndividualMarginExists_ReturnsIndividual()
    {
        var user = User.Create("Alice", "a@a.com", "h", UserRole.Admin);
        _users.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(user);
        _marginRepo.GetByUserIdAsync(1, Arg.Any<CancellationToken>())
                   .Returns(MarginConfig.Create(MarginLevel.Individual, 0.30m, userId: 1));

        var (pct, level) = await _resolver.ResolveAsync(1);

        Assert.Multiple(() =>
        {
            Assert.That(pct, Is.EqualTo(0.30m));
            Assert.That(level, Is.EqualTo(MarginLevel.Individual));
        });
    }

    [Test]
    public async Task ResolveAsync_NoIndividual_GroupExists_ReturnsGroup()
    {
        var user = User.Create("Bob", "b@b.com", "h", UserRole.SalesRep, groupId: "GRP1");
        _users.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns(user);
        _marginRepo.GetByUserIdAsync(2, Arg.Any<CancellationToken>()).ReturnsNull();
        _marginRepo.GetByGroupAsync("GRP1", Arg.Any<CancellationToken>())
                   .Returns(MarginConfig.Create(MarginLevel.Group, 0.18m, groupId: "GRP1"));

        var (pct, level) = await _resolver.ResolveAsync(2);

        Assert.Multiple(() =>
        {
            Assert.That(pct, Is.EqualTo(0.18m));
            Assert.That(level, Is.EqualTo(MarginLevel.Group));
        });
    }

    [Test]
    public async Task ResolveAsync_NoIndividualOrGroup_GlobalExists_ReturnsGlobal()
    {
        var user = User.Create("Carol", "c@c.com", "h", UserRole.SalesRep, groupId: null);
        _users.GetByIdAsync(3, Arg.Any<CancellationToken>()).Returns(user);
        _marginRepo.GetByUserIdAsync(3, Arg.Any<CancellationToken>()).ReturnsNull();
        _marginRepo.GetGlobalAsync(Arg.Any<CancellationToken>())
                   .Returns(MarginConfig.Create(MarginLevel.Global, 0.10m));

        var (pct, level) = await _resolver.ResolveAsync(3);

        Assert.Multiple(() =>
        {
            Assert.That(pct, Is.EqualTo(0.10m));
            Assert.That(level, Is.EqualTo(MarginLevel.Global));
        });
    }

    [Test]
    public async Task ResolveAsync_NothingConfigured_ReturnsZeroAndNone()
    {
        var user = User.Create("Dave", "d@d.com", "h", UserRole.SalesRep, groupId: null);
        _users.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns(user);
        _marginRepo.GetByUserIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).ReturnsNull();
        _marginRepo.GetGlobalAsync(Arg.Any<CancellationToken>()).ReturnsNull();

        var (pct, level) = await _resolver.ResolveAsync(4);

        Assert.Multiple(() =>
        {
            Assert.That(pct, Is.EqualTo(0m));
            Assert.That(level, Is.EqualTo(MarginLevel.None));
        });
    }

    [Test]
    public async Task ResolveAsync_IndividualExists_SkipsGroupLookup()
    {
        var user = User.Create("Eve", "e@e.com", "h", UserRole.SalesRep, groupId: "G1");
        _users.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(user);
        _marginRepo.GetByUserIdAsync(5, Arg.Any<CancellationToken>())
                   .Returns(MarginConfig.Create(MarginLevel.Individual, 0.50m, userId: 5));

        await _resolver.ResolveAsync(5);

        await _marginRepo.DidNotReceive()
                         .GetByGroupAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ResolveAsync_UserHasNoGroup_SkipsGroupLookup()
    {
        var user = User.Create("Frank", "f@f.com", "h", UserRole.SalesRep, groupId: null);
        _users.GetByIdAsync(6, Arg.Any<CancellationToken>()).Returns(user);
        _marginRepo.GetByUserIdAsync(6, Arg.Any<CancellationToken>()).ReturnsNull();
        _marginRepo.GetGlobalAsync(Arg.Any<CancellationToken>()).ReturnsNull();

        await _resolver.ResolveAsync(6);

        await _marginRepo.DidNotReceive()
                         .GetByGroupAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}


// ══════════════════════════════════════════════════════════════════════════════
// PART D — DI REGISTRATION
// ══════════════════════════════════════════════════════════════════════════════
[TestFixture]
[Category("DI Registration")]
public class ApplicationServiceRegistrationTests
{
    private ServiceCollection _services = null!;
    private ServiceProvider _provider = null!;

    [SetUp]
    public void SetUp()
    {
        _services = new ServiceCollection();
        // Provide infrastructure stubs so handlers with extra deps can resolve
        _services.AddSingleton(Substitute.For<IUnitOfWork>());
        _services.AddSingleton(Substitute.For<IPasswordService>());
        _services.AddSingleton(Substitute.For<IJwtService>());
        _services.AddSingleton(Substitute.For<IAuditService>());
        _services.AddSingleton(Substitute.For<IExportService>());
        _services.AddApplication();
        _provider = _services.BuildServiceProvider();
    }

    [TearDown]
    public void TearDown() => _provider.Dispose();

    private T Resolve<T>() where T : notnull =>
        _provider.GetRequiredService<T>();

    [Test]
    public void AddApplication_Returns_SameServiceCollection()
    {
        var fresh = new ServiceCollection();
        Assert.That(fresh.AddApplication(), Is.SameAs(fresh));
    }

    [Test]
    public void AllApplicationRegistrations_AreScoped()
    {
        var nonScoped = _services
            .Where(d => d.Lifetime == ServiceLifetime.Transient)
            .Select(d => d.ServiceType.Name).ToList();

        Assert.That(nonScoped, Is.Empty,
            "Transient app registrations found: " + string.Join(", ", nonScoped));
    }

    [Test]
    public void ScopedService_SameInstance_WithinScope()
    {
        using var scope = _provider.CreateScope();
        var a = scope.ServiceProvider.GetRequiredService<IMarginResolver>();
        var b = scope.ServiceProvider.GetRequiredService<IMarginResolver>();
        Assert.That(a, Is.SameAs(b));
    }

    [Test]
    public void ScopedService_DifferentInstance_AcrossScopes()
    {
        IMarginResolver r1, r2;
        using (var s = _provider.CreateScope())
            r1 = s.ServiceProvider.GetRequiredService<IMarginResolver>();
        using (var s = _provider.CreateScope())
            r2 = s.ServiceProvider.GetRequiredService<IMarginResolver>();
        Assert.That(r1, Is.Not.SameAs(r2));
    }

    // ── Resolution checks ─────────────────────────────────────────────────────
    [Test]
    public void Resolves_LoginCommandHandler()
        => Assert.That(Resolve<ICommandHandler<LoginCommand, LoginResponse>>(),
                       Is.InstanceOf<LoginCommandHandler>());

    [Test]
    public void Resolves_GetAllUsersHandler()
        => Assert.That(Resolve<IQueryHandler<GetAllUsersQuery, List<UserDto>>>(),
                       Is.InstanceOf<GetAllUsersHandler>());

    [Test]
    public void Resolves_GetUserByIdHandler()
        => Assert.That(Resolve<IQueryHandler<GetUserByIdQuery, UserDto>>(),
                       Is.InstanceOf<GetUserByIdHandler>());

    [Test]
    public void Resolves_CreateUserHandler()
        => Assert.That(Resolve<ICommandHandler<CreateUserCommand, UserDto>>(),
                       Is.InstanceOf<CreateUserHandler>());

    [Test]
    public void Resolves_UpdateUserHandler()
        => Assert.That(Resolve<ICommandHandler<UpdateUserCommand, UserDto>>(),
                       Is.InstanceOf<UpdateUserHandler>());

    [Test]
    public void Resolves_ToggleUserActiveHandler()
        => Assert.That(Resolve<ICommandHandler<ToggleUserActiveCommand, bool>>(),
                       Is.InstanceOf<ToggleUserActiveHandler>());

    [Test]
    public void Resolves_GetCustomersHandler()
        => Assert.That(Resolve<IQueryHandler<GetCustomersQuery, List<CustomerDto>>>(),
                       Is.InstanceOf<GetCustomersHandler>());

    [Test]
    public void Resolves_GetAllQuotesHandler()
        => Assert.That(Resolve<IQueryHandler<GetAllQuotesQuery, List<QuoteSummaryDto>>>(),
                       Is.InstanceOf<GetAllQuotesHandler>());

    [Test]
    public void Resolves_GetQuoteByIdHandler()
        => Assert.That(Resolve<IQueryHandler<GetQuoteByIdQuery, QuoteDto>>(),
                       Is.InstanceOf<GetQuoteByIdHandler>());

    [Test]
    public void Resolves_GetVersionsHandler()
        => Assert.That(Resolve<IQueryHandler<GetVersionsQuery, VersionCompareDto>>(),
                       Is.InstanceOf<GetVersionsHandler>());

    [Test]
    public void Resolves_GetQuoteMarginHandler()
        => Assert.That(Resolve<IQueryHandler<GetQuoteMarginQuery, MarginInfoDto>>(),
                       Is.InstanceOf<GetQuoteMarginHandler>());

    [Test]
    public void Resolves_CreateQuoteHandler()
        => Assert.That(Resolve<ICommandHandler<CreateQuoteCommand, QuoteDto>>(),
                       Is.InstanceOf<CreateQuoteHandler>());

    [Test]
    public void Resolves_AddLineItemHandler()
        => Assert.That(Resolve<ICommandHandler<AddLineItemCommand, QuoteDto>>(),
                       Is.InstanceOf<AddLineItemHandler>());

    [Test]
    public void Resolves_RemoveLineItemHandler()
        => Assert.That(Resolve<ICommandHandler<RemoveLineItemCommand, QuoteDto>>(),
                       Is.InstanceOf<RemoveLineItemHandler>());

    [Test]
    public void Resolves_CreateVersionHandler()
        => Assert.That(Resolve<ICommandHandler<CreateVersionCommand, QuoteDto>>(),
                       Is.InstanceOf<CreateVersionHandler>());

    [Test]
    public void Resolves_FinalizeQuoteHandler()
        => Assert.That(Resolve<ICommandHandler<FinalizeQuoteCommand, QuoteDto>>(),
                       Is.InstanceOf<FinalizeQuoteHandler>());

    [Test]
    public void Resolves_SubmitQuoteHandler()
        => Assert.That(Resolve<ICommandHandler<SubmitQuoteCommand, QuoteDto>>(),
                       Is.InstanceOf<SubmitQuoteHandler>());

    [Test]
    public void Resolves_ApproveQuoteHandler()
        => Assert.That(Resolve<ICommandHandler<ApproveQuoteCommand, QuoteDto>>(),
                       Is.InstanceOf<ApproveQuoteHandler>());

    [Test]
    public void Resolves_ExportQuoteHandler()
        => Assert.That(Resolve<ICommandHandler<ExportQuoteCommand, byte[]>>(),
                       Is.InstanceOf<ExportQuoteHandler>());

    [Test]
    public void Resolves_GetMasterComponentsHandler()
        => Assert.That(
            Resolve<IQueryHandler<GetMasterComponentsQuery, List<MasterComponentDto>>>(),
            Is.InstanceOf<GetMasterComponentsHandler>());

    [Test]
    public void Resolves_CreateMasterComponentHandler()
        => Assert.That(
            Resolve<ICommandHandler<CreateMasterComponentCommand, MasterComponentDto>>(),
            Is.InstanceOf<CreateMasterComponentHandler>());

    [Test]
    public void Resolves_UpdateMasterComponentHandler()
        => Assert.That(
            Resolve<ICommandHandler<UpdateMasterComponentCommand, MasterComponentDto>>(),
            Is.InstanceOf<UpdateMasterComponentHandler>());

    [Test]
    public void Resolves_GetAllMarginsHandler()
        => Assert.That(Resolve<IQueryHandler<GetAllMarginsQuery, List<MarginConfigDto>>>(),
                       Is.InstanceOf<GetAllMarginsHandler>());

    [Test]
    public void Resolves_UpsertMarginHandler()
        => Assert.That(Resolve<ICommandHandler<UpsertMarginCommand, MarginConfigDto>>(),
                       Is.InstanceOf<UpsertMarginHandler>());

    [Test]
    public void Resolves_DeleteMarginHandler()
        => Assert.That(Resolve<ICommandHandler<DeleteMarginCommand>>(),
                       Is.InstanceOf<DeleteMarginHandler>());

    [Test]
    public void Resolves_IMarginResolver_AsMarginResolver()
        => Assert.That(Resolve<IMarginResolver>(), Is.InstanceOf<MarginResolver>());
}
