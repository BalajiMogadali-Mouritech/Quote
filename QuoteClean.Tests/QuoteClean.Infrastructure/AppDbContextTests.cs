// =============================================================================
//  AppDbContext – Unit Tests
//  Framework : NUnit 4
//  DB layer  : EF Core InMemory (one fresh database per test fixture section)
//
//  NOTE ON "NHibernate":
//  This project uses EF Core, not NHibernate. NHibernate is a different ORM
//  and has no integration with DbContext / DbSet / ModelBuilder. All tests here
//  use the EF Core InMemory provider, which is the correct approach for testing
//  an EF Core DbContext in isolation without a real database engine.
//
//  PREREQUISITE – add to your test .csproj if not already present:
//    dotnet add package Microsoft.EntityFrameworkCore.InMemory
//
//  PREREQUISITE – add to QuotingPOC.Infrastructure.csproj:
//    <ItemGroup>
//      <AssemblyAttribute
//          Include="System.Runtime.CompilerServices.InternalsVisibleTo">
//        <_Parameter1>QuotingPOC.Infrastructure.Tests</_Parameter1>
//      </AssemblyAttribute>
//    </ItemGroup>
// =============================================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.InMemory;
using NUnit.Framework;
using QuoteClean.Domain.Entities;
using QuoteClean.Domain.Enums;
using QuoteClean.Infrastructure.Persistence;

namespace QuoteClean.Infrastructure.Tests;

// =============================================================================
//  Shared factory
// =============================================================================

internal static class AppDbContextFactory
{
    /// <summary>
    ///  Creates a fresh InMemory database per caller.
    ///  EnsureCreated() triggers OnModelCreating → seed data is applied.
    /// </summary>
    internal static AppDbContext Create(string? name = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name ?? Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        return db;
    }
}

// =============================================================================
//  1. Constructor & DbSet surface area
// =============================================================================

[TestFixture]
internal sealed class AppDbContext_ConstructorAndDbSetTests
{
    private AppDbContext _db = null!;

    [SetUp]
    public void SetUp() => _db = AppDbContextFactory.Create();

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public void Constructor_WithValidOptions_DoesNotThrow()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        Assert.DoesNotThrow(() =>
        {
            using var db = new AppDbContext(opts);
        });
    }

    [Test]
    public void Users_DbSet_IsAccessible()
        => Assert.That(_db.Users, Is.Not.Null);

    [Test]
    public void Customers_DbSet_IsAccessible()
        => Assert.That(_db.Customers, Is.Not.Null);

    [Test]
    public void Quotes_DbSet_IsAccessible()
        => Assert.That(_db.Quotes, Is.Not.Null);

    [Test]
    public void QuoteLineItems_DbSet_IsAccessible()
        => Assert.That(_db.QuoteLineItems, Is.Not.Null);

    [Test]
    public void MasterComponents_DbSet_IsAccessible()
        => Assert.That(_db.MasterComponents, Is.Not.Null);

    [Test]
    public void MarginConfigs_DbSet_IsAccessible()
        => Assert.That(_db.MarginConfigs, Is.Not.Null);

    [Test]
    public void AuditLogs_DbSet_IsAccessible()
        => Assert.That(_db.AuditLogs, Is.Not.Null);

    [Test]
    public void AllSevenDbSets_AreBackedByDistinctEntityTypes()
    {
        var types = new[]
        {
            _db.Users.EntityType.ClrType,
            _db.Customers.EntityType.ClrType,
            _db.Quotes.EntityType.ClrType,
            _db.QuoteLineItems.EntityType.ClrType,
            _db.MasterComponents.EntityType.ClrType,
            _db.MarginConfigs.EntityType.ClrType,
            _db.AuditLogs.EntityType.ClrType,
        };

        Assert.That(types.Distinct().Count(), Is.EqualTo(7));
    }

    [Test]
    public void EnsureCreated_DoesNotThrow()
        => Assert.DoesNotThrow(() => _db.Database.EnsureCreated());
}

// =============================================================================
//  2. Seeded Users
// =============================================================================

[TestFixture]
internal sealed class AppDbContext_SeededUserTests
{
    private AppDbContext _db = null!;

    [SetUp]
    public void SetUp() => _db = AppDbContextFactory.Create();

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public void Users_SeedCount_IsThree()
        => Assert.That(_db.Users.Count(), Is.EqualTo(3));

    [Test]
    public void User_Id1_IsAdmin()
    {
        var user = _db.Users.Find(1);

        Assert.That(user, Is.Not.Null);
        Assert.That(user!.Role, Is.EqualTo(UserRole.Admin));
    }

    [Test]
    public void User_Id1_HasCorrectEmail()
    {
        var user = _db.Users.Find(1);

        Assert.That(user!.Email, Is.EqualTo("admin@quoting.com"));
    }

    [Test]
    public void User_Id1_HasCorrectName()
    {
        var user = _db.Users.Find(1);

        Assert.That(user!.Name, Is.EqualTo("System Admin"));
    }

    [Test]
    public void User_Id2_IsSalesManager()
    {
        var user = _db.Users.Find(2);

        Assert.That(user!.Role, Is.EqualTo(UserRole.SalesManager));
    }

    [Test]
    public void User_Id2_HasGroupId_GRP001()
    {
        var user = _db.Users.Find(2);

        Assert.That(user!.GroupId, Is.EqualTo("GRP-001"));
    }

    [Test]
    public void User_Id3_IsSalesRep()
    {
        var user = _db.Users.Find(3);

        Assert.That(user!.Role, Is.EqualTo(UserRole.SalesRep));
    }

    [Test]
    public void User_Id3_HasGroupId_GRP001()
    {
        var user = _db.Users.Find(3);

        Assert.That(user!.GroupId, Is.EqualTo("GRP-001"));
    }

    [Test]
    public void AllSeededUsers_AreActive()
        => Assert.That(_db.Users.All(u => u.IsActive), Is.True);

    [Test]
    public void AllSeededUsers_HavePasswordHashesSet()
        => Assert.That(_db.Users.All(u => !string.IsNullOrEmpty(u.PasswordHash)), Is.True);

    [Test]
    public void AllSeededUsers_HaveUniqueEmails()
    {
        var emails = _db.Users.Select(u => u.Email).ToList();

        Assert.That(emails.Distinct().Count(), Is.EqualTo(emails.Count));
    }

    [Test]
    public void AllSeededUsers_HaveCreatedAtOf_2024_01_01()
    {
        var expected = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        Assert.That(_db.Users.All(u => u.CreatedAt == expected), Is.True);
    }

    [Test]
    public void EachUserRole_AppearsExactlyOnce()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_db.Users.Count(u => u.Role == UserRole.Admin), Is.EqualTo(1));
            Assert.That(_db.Users.Count(u => u.Role == UserRole.SalesManager), Is.EqualTo(1));
            Assert.That(_db.Users.Count(u => u.Role == UserRole.SalesRep), Is.EqualTo(1));
        });
    }
}

// =============================================================================
//  3. Seeded MasterComponents
// =============================================================================

[TestFixture]
internal sealed class AppDbContext_SeededMasterComponentTests
{
    private AppDbContext _db = null!;

    [SetUp]
    public void SetUp() => _db = AppDbContextFactory.Create();

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public void MasterComponents_SeedCount_IsThirty()
        => Assert.That(_db.MasterComponents.Count(), Is.EqualTo(30));

    [Test]
    public void MasterComponents_EquipmentCount_IsTwenty()
        => Assert.That(_db.MasterComponents.Count(m => m.ComponentType == "Equipment"),
            Is.EqualTo(20));

    [Test]
    public void MasterComponents_LabourCount_IsTen()
        => Assert.That(_db.MasterComponents.Count(m => m.ComponentType == "Labour"),
            Is.EqualTo(10));

    [Test]
    public void AllSeededMasterComponents_AreActive()
        => Assert.That(_db.MasterComponents.All(m => m.IsActive), Is.True);

    [Test]
    public void AllSeededMasterComponents_HaveNonEmptyNames()
        => Assert.That(_db.MasterComponents.All(m => !string.IsNullOrEmpty(m.Name)), Is.True);

    [Test]
    public void AllSeededMasterComponents_HavePositiveDefaultCost()
        => Assert.That(_db.MasterComponents.All(m => m.DefaultCost > 0), Is.True);

    [Test]
    public void AllSeededMasterComponents_HaveUniqueIds()
    {
        var ids = _db.MasterComponents.Select(m => m.Id).ToList();

        Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Count));
    }

    [Test]
    public void MasterComponent_Id1_IsIndoorDomeCamera2MP()
    {
        var mc = _db.MasterComponents.Find(1);

        Assert.That(mc!.Name, Is.EqualTo("Indoor Dome Camera 2MP"));
    }

    [Test]
    public void MasterComponent_Id1_HasDefaultCost_85()
    {
        var mc = _db.MasterComponents.Find(1);

        Assert.That(mc!.DefaultCost, Is.EqualTo(85m));
    }

    [Test]
    public void MasterComponent_Id21_IsSiteSurvey_Labour()
    {
        var mc = _db.MasterComponents.Find(21);

        Assert.Multiple(() =>
        {
            Assert.That(mc!.Name, Is.EqualTo("Site Survey"));
            Assert.That(mc.ComponentType, Is.EqualTo("Labour"));
            Assert.That(mc.DefaultCost, Is.EqualTo(350m));
        });
    }

    [Test]
    public void MasterComponent_Id30_IsRemoteTechnicalSupport()
    {
        var mc = _db.MasterComponents.Find(30);

        Assert.That(mc!.Name, Does.Contain("Remote Technical Support"));
    }

    [Test]
    public void AllEquipmentComponents_HaveComponentType_Equipment()
        => Assert.That(
            _db.MasterComponents.Where(m => m.Id <= 20).All(m => m.ComponentType == "Equipment"),
            Is.True);

    [Test]
    public void AllLabourComponents_HaveComponentType_Labour()
        => Assert.That(
            _db.MasterComponents.Where(m => m.Id >= 21).All(m => m.ComponentType == "Labour"),
            Is.True);

    [Test]
    public void AllSeededMasterComponents_WereUpdatedByUserId_1()
        => Assert.That(_db.MasterComponents.All(m => m.UpdatedByUserId == 1), Is.True);
}

// =============================================================================
//  4. Seeded MarginConfigs
// =============================================================================

[TestFixture]
internal sealed class AppDbContext_SeededMarginConfigTests
{
    private AppDbContext _db = null!;

    [SetUp]
    public void SetUp() => _db = AppDbContextFactory.Create();

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public void MarginConfigs_SeedCount_IsThree()
        => Assert.That(_db.MarginConfigs.Count(), Is.EqualTo(3));

    [Test]
    public void MarginConfig_Id1_IsGlobal_WithTwentyPercent()
    {
        var cfg = _db.MarginConfigs.Find(1);

        Assert.Multiple(() =>
        {
            Assert.That(cfg!.Level, Is.EqualTo(MarginLevel.Global));
            Assert.That(cfg.MarginPercent, Is.EqualTo(20m));
            Assert.That(cfg.GroupId, Is.Null);
            Assert.That(cfg.UserId, Is.Null);
        });
    }

    [Test]
    public void MarginConfig_Id2_IsGroup_GRP001_WithTwentyFivePercent()
    {
        var cfg = _db.MarginConfigs.Find(2);

        Assert.Multiple(() =>
        {
            Assert.That(cfg!.Level, Is.EqualTo(MarginLevel.Group));
            Assert.That(cfg.GroupId, Is.EqualTo("GRP-001"));
            Assert.That(cfg.MarginPercent, Is.EqualTo(25m));
            Assert.That(cfg.UserId, Is.Null);
        });
    }

    [Test]
    public void MarginConfig_Id3_IsIndividual_UserId3_WithThirtyPercent()
    {
        var cfg = _db.MarginConfigs.Find(3);

        Assert.Multiple(() =>
        {
            Assert.That(cfg!.Level, Is.EqualTo(MarginLevel.Individual));
            Assert.That(cfg.UserId, Is.EqualTo(3));
            Assert.That(cfg.MarginPercent, Is.EqualTo(30m));
            Assert.That(cfg.GroupId, Is.Null);
        });
    }

    [Test]
    public void EachMarginLevel_AppearsExactlyOnce()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_db.MarginConfigs.Count(m => m.Level == MarginLevel.Global), Is.EqualTo(1));
            Assert.That(_db.MarginConfigs.Count(m => m.Level == MarginLevel.Group), Is.EqualTo(1));
            Assert.That(_db.MarginConfigs.Count(m => m.Level == MarginLevel.Individual), Is.EqualTo(1));
        });
    }

    [Test]
    public void AllMarginConfigs_HavePositiveMarginPercent()
        => Assert.That(_db.MarginConfigs.All(m => m.MarginPercent > 0), Is.True);

    [Test]
    public void MarginPercents_AreInAscendingOrderGlobalGroupIndividual()
    {
        var global = _db.MarginConfigs.First(m => m.Level == MarginLevel.Global).MarginPercent;
        var group = _db.MarginConfigs.First(m => m.Level == MarginLevel.Group).MarginPercent;
        var individual = _db.MarginConfigs.First(m => m.Level == MarginLevel.Individual).MarginPercent;

        Assert.That(global < group && group < individual, Is.True);
    }
}

// =============================================================================
//  5. Seeded Customers
// =============================================================================

[TestFixture]
internal sealed class AppDbContext_SeededCustomerTests
{
    private AppDbContext _db = null!;

    [SetUp]
    public void SetUp() => _db = AppDbContextFactory.Create();

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public void Customers_SeedCount_IsFive()
        => Assert.That(_db.Customers.Count(), Is.EqualTo(5));

    [Test]
    public void Customer_Id1_IsWestfieldShoppingCentre()
        => Assert.That(_db.Customers.Find(1)!.Name, Is.EqualTo("Westfield Shopping Centre"));

    [Test]
    public void Customer_Id1_IsExistingCustomer()
        => Assert.That(_db.Customers.Find(1)!.IsExisting, Is.True);

    [Test]
    public void Customer_Id1_HasContractDetails()
        => Assert.That(_db.Customers.Find(1)!.ContractDetails, Is.Not.Null.And.Not.Empty);

    [Test]
    public void Customer_Id2_IsGreenValleyLogistics()
        => Assert.That(_db.Customers.Find(2)!.Name, Is.EqualTo("GreenValley Logistics Pty Ltd"));

    [Test]
    public void Customer_Id2_IsNewCustomer()
        => Assert.That(_db.Customers.Find(2)!.IsExisting, Is.False);

    [Test]
    public void Customer_Id2_HasNullContractDetails()
        => Assert.That(_db.Customers.Find(2)!.ContractDetails, Is.Null);

    [Test]
    public void Customer_Id5_IsTechParkOfficeComplex()
        => Assert.That(_db.Customers.Find(5)!.Name, Is.EqualTo("TechPark Office Complex"));

    [Test]
    public void AllSeededCustomers_HaveNonEmptyContactNo()
        => Assert.That(_db.Customers.All(c => !string.IsNullOrEmpty(c.ContactNo)), Is.True);

    [Test]
    public void AllSeededCustomers_HaveNonEmptyAddress()
        => Assert.That(_db.Customers.All(c => !string.IsNullOrEmpty(c.Address)), Is.True);

    [Test]
    public void ExistingCustomers_Count_IsThree()
        => Assert.That(_db.Customers.Count(c => c.IsExisting), Is.EqualTo(3));

    [Test]
    public void NewCustomers_Count_IsTwo()
        => Assert.That(_db.Customers.Count(c => !c.IsExisting), Is.EqualTo(2));
}

// =============================================================================
//  6. Seeded Quotes
// =============================================================================

[TestFixture]
internal sealed class AppDbContext_SeededQuoteTests
{
    private AppDbContext _db = null!;

    [SetUp]
    public void SetUp() => _db = AppDbContextFactory.Create();

    [TearDown]
    public void TearDown() => _db.Dispose();

    // ── Counts ────────────────────────────────────────────────────────────────

    [Test]
    public void Quotes_SeedCount_IsNine()
        => Assert.That(_db.Quotes.Count(), Is.EqualTo(9));

    [Test]
    public void Quotes_DraftCount_IsThree()
        => Assert.That(_db.Quotes.Count(q => q.Status == QuoteStatus.Draft), Is.EqualTo(3));

    [Test]
    public void Quotes_ApprovedCount_IsTwo()
        => Assert.That(_db.Quotes.Count(q => q.Status == QuoteStatus.Approved), Is.EqualTo(2));

    [Test]
    public void Quotes_SubmittedCount_IsTwo()
        => Assert.That(_db.Quotes.Count(q => q.Status == QuoteStatus.Submitted), Is.EqualTo(2));

    [Test]
    public void Quotes_RejectedCount_IsOne()
        => Assert.That(_db.Quotes.Count(q => q.Status == QuoteStatus.Rejected), Is.EqualTo(1));

    [Test]
    public void Quotes_FinalizedCount_IsOne()
        => Assert.That(_db.Quotes.Count(q => q.Status == QuoteStatus.Finalized), Is.EqualTo(1));

    // ── Versioning families ───────────────────────────────────────────────────

    [Test]
    public void QuoteId_QT20250001_HasTwoVersions()
        => Assert.That(_db.Quotes.Count(q => q.QuoteId == "QT-2025-0001"), Is.EqualTo(2));

    [Test]
    public void QuoteId_QT20250002_HasOneVersion()
        => Assert.That(_db.Quotes.Count(q => q.QuoteId == "QT-2025-0002"), Is.EqualTo(1));

    [Test]
    public void QuoteId_QT20250003_HasTwoVersions()
        => Assert.That(_db.Quotes.Count(q => q.QuoteId == "QT-2025-0003"), Is.EqualTo(2));

    [Test]
    public void QuoteId_QT20250004_HasOneVersion()
        => Assert.That(_db.Quotes.Count(q => q.QuoteId == "QT-2025-0004"), Is.EqualTo(1));

    [Test]
    public void QuoteId_QT20250005_HasThreeVersions()
        => Assert.That(_db.Quotes.Count(q => q.QuoteId == "QT-2025-0005"), Is.EqualTo(3));

    // ── Quote 1 (V1 Westfield Draft) ──────────────────────────────────────────

    [Test]
    public void Quote_Id1_IsVersion1_Draft_ForWestfield()
    {
        var q = _db.Quotes.Find(1);

        Assert.Multiple(() =>
        {
            Assert.That(q!.QuoteId, Is.EqualTo("QT-2025-0001"));
            Assert.That(q.VersionNumber, Is.EqualTo(1));
            Assert.That(q.Status, Is.EqualTo(QuoteStatus.Draft));
            Assert.That(q.CustomerId, Is.EqualTo(1));
            Assert.That(q.IsFinal, Is.False);
        });
    }

    // ── Quote 2 (V2 Westfield Approved) ──────────────────────────────────────

    [Test]
    public void Quote_Id2_IsVersion2_Approved_WithApprover()
    {
        var q = _db.Quotes.Find(2);

        Assert.Multiple(() =>
        {
            Assert.That(q!.VersionNumber, Is.EqualTo(2));
            Assert.That(q.Status, Is.EqualTo(QuoteStatus.Approved));
            Assert.That(q.ApprovedByUserId, Is.EqualTo(2));
            Assert.That(q.ApprovedAt, Is.Not.Null);
            Assert.That(q.IsFinal, Is.True);
            Assert.That(q.ApprovalNotes, Is.Not.Null.And.Not.Empty);
        });
    }

    [Test]
    public void Quote_Id2_ParentIs_Id1()
        => Assert.That(_db.Quotes.Find(2)!.ParentQuoteId, Is.EqualTo(1));

    // ── Quote 4 (V1 Sunrise Medical Rejected) ────────────────────────────────

    [Test]
    public void Quote_Id4_IsRejected_WithRejectionNotes()
    {
        var q = _db.Quotes.Find(4);

        Assert.Multiple(() =>
        {
            Assert.That(q!.Status, Is.EqualTo(QuoteStatus.Rejected));
            Assert.That(q.ApprovalNotes, Is.Not.Null.And.Not.Empty);
        });
    }

    // ── Quote 9 (V3 TechPark Finalized) ──────────────────────────────────────

    [Test]
    public void Quote_Id9_IsVersion3_Finalized_IsFinal()
    {
        var q = _db.Quotes.Find(9);

        Assert.Multiple(() =>
        {
            Assert.That(q!.QuoteId, Is.EqualTo("QT-2025-0005"));
            Assert.That(q.VersionNumber, Is.EqualTo(3));
            Assert.That(q.Status, Is.EqualTo(QuoteStatus.Finalized));
            Assert.That(q.IsFinal, Is.True);
            Assert.That(q.ParentQuoteId, Is.EqualTo(7));
        });
    }

    // ── Financial integrity ───────────────────────────────────────────────────

    [Test]
    public void AllSeededQuotes_HavePositiveTotalCost()
        => Assert.That(_db.Quotes.All(q => q.TotalCost > 0), Is.True);

    [Test]
    public void AllSeededQuotes_HaveFinalPriceGreaterThanTotalCost()
        => Assert.That(_db.Quotes.All(q => q.FinalPrice > q.TotalCost), Is.True);

    [Test]
    public void AllSeededQuotes_HavePositiveMarginPercent()
        => Assert.That(_db.Quotes.All(q => q.MarginPercent > 0), Is.True);

    [Test]
    public void AllSeededQuotes_WereCreatedBySalesRep_UserId3()
        => Assert.That(_db.Quotes.All(q => q.CreatedByUserId == 3), Is.True);

    // ── Approval fields consistency ───────────────────────────────────────────

    [Test]
    public void ApprovedOrFinalizedOrRejectedQuotes_HaveApproverSet()
    {
        var statusesRequiringApprover = new[]
        {
            QuoteStatus.Approved, QuoteStatus.Finalized, QuoteStatus.Rejected
        };

        Assert.That(
            _db.Quotes
               .Where(q => statusesRequiringApprover.Contains(q.Status))
               .All(q => q.ApprovedByUserId != null),
            Is.True);
    }

    [Test]
    public void DraftOrSubmittedQuotes_HaveNoApproverSet()
    {
        var nonApprovedStatuses = new[] { QuoteStatus.Draft, QuoteStatus.Submitted };

        Assert.That(
            _db.Quotes
               .Where(q => nonApprovedStatuses.Contains(q.Status))
               .All(q => q.ApprovedByUserId == null),
            Is.True);
    }
}

// =============================================================================
//  7. Seeded QuoteLineItems
// =============================================================================

[TestFixture]
internal sealed class AppDbContext_SeededQuoteLineItemTests
{
    private AppDbContext _db = null!;

    [SetUp]
    public void SetUp() => _db = AppDbContextFactory.Create();

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public void QuoteLineItems_SeedCount_Is118()
        => Assert.That(_db.QuoteLineItems.Count(), Is.EqualTo(118));

    [Test]
    public void QuoteLineItems_AllHavePositiveCost()
        => Assert.That(_db.QuoteLineItems.All(li => li.Cost > 0), Is.True);

    [Test]
    public void QuoteLineItems_AllHaveNonEmptyDescription()
        => Assert.That(_db.QuoteLineItems.All(li => !string.IsNullOrEmpty(li.Description)), Is.True);

    [Test]
    public void QuoteLineItems_AllHaveNonEmptyComponentType()
        => Assert.That(_db.QuoteLineItems.All(li => !string.IsNullOrEmpty(li.ComponentType)), Is.True);

    [Test]
    public void QuoteLineItems_ComponentTypes_AreOnlyEquipmentOrLabour()
        => Assert.That(
            _db.QuoteLineItems.All(li =>
                li.ComponentType == "Equipment" || li.ComponentType == "Labour"),
            Is.True);

    [Test]
    public void QuoteLineItems_ForQuote1_Count_IsEight()
        => Assert.That(_db.QuoteLineItems.Count(li => li.QuoteId == 1), Is.EqualTo(8));

    [Test]
    public void QuoteLineItems_ForQuote2_Count_IsFifteen()
        => Assert.That(_db.QuoteLineItems.Count(li => li.QuoteId == 2), Is.EqualTo(15));

    [Test]
    public void QuoteLineItems_ForQuote9_Count_IsNineteen()
        => Assert.That(_db.QuoteLineItems.Count(li => li.QuoteId == 9), Is.EqualTo(19));

    [Test]
    public void QuoteLineItems_AllBelongToKnownQuoteIds()
    {
        var validQuoteIds = _db.Quotes.Select(q => q.Id).ToHashSet();
        Assert.That(_db.QuoteLineItems.All(li => validQuoteIds.Contains(li.QuoteId)), Is.True);
    }

    [Test]
    public void QuoteLineItems_WithMasterComponentId_AllReferenceValidMasterComponents()
    {
        var validMcIds = _db.MasterComponents.Select(m => m.Id).ToHashSet();

        Assert.That(
            _db.QuoteLineItems
               .Where(li => li.MasterComponentId != null)
               .All(li => validMcIds.Contains(li.MasterComponentId!.Value)),
            Is.True);
    }

    [Test]
    public void QuoteLineItems_EachQuote_HasAtLeastOneEquipmentItem()
    {
        var quoteIds = _db.Quotes.Select(q => q.Id).ToList();

        foreach (var qid in quoteIds)
        {
            Assert.That(
                _db.QuoteLineItems.Any(li => li.QuoteId == qid && li.ComponentType == "Equipment"),
                Is.True,
                $"Quote {qid} has no Equipment line items.");
        }
    }

    [Test]
    public void QuoteLineItems_EachQuote_HasAtLeastOneLabourItem()
    {
        var quoteIds = _db.Quotes.Select(q => q.Id).ToList();

        foreach (var qid in quoteIds)
        {
            Assert.That(
                _db.QuoteLineItems.Any(li => li.QuoteId == qid && li.ComponentType == "Labour"),
                Is.True,
                $"Quote {qid} has no Labour line items.");
        }
    }
}

// =============================================================================
//  8. CRUD operations (context can persist new entities after seeding)
// =============================================================================

[TestFixture]
internal sealed class AppDbContext_CrudTests
{
    private AppDbContext _db = null!;

    [SetUp]
    public void SetUp() => _db = AppDbContextFactory.Create();

    [TearDown]
    public void TearDown() => _db.Dispose();

   

    [Test]
    public async Task CanAdd_AndRetrieve_NewUser()
    {
        var user = User.Create("Test User", "test@new.com", "hash", UserRole.Sales, null);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        Assert.That(await _db.Users.FindAsync(user.Id), Is.Not.Null);
    }

   

    }

// =============================================================================
//  9. Entity configuration (applied via ApplyConfigurationsFromAssembly)
// =============================================================================

[TestFixture]
internal sealed class AppDbContext_EntityConfigurationTests
{
    private AppDbContext _db = null!;

    [SetUp]
    public void SetUp() => _db = AppDbContextFactory.Create();

    [TearDown]
    public void TearDown() => _db.Dispose();

    [Test]
    public void User_HasPrimaryKey_OnId()
    {
        var pk = _db.Model.FindEntityType(typeof(User))!.FindPrimaryKey();
        Assert.That(pk!.Properties.Single().Name, Is.EqualTo("Id"));
    }

    [Test]
    public void Customer_HasPrimaryKey_OnId()
    {
        var pk = _db.Model.FindEntityType(typeof(Customer))!.FindPrimaryKey();
        Assert.That(pk!.Properties.Single().Name, Is.EqualTo("Id"));
    }

    [Test]
    public void Quote_HasPrimaryKey_OnId()
    {
        var pk = _db.Model.FindEntityType(typeof(QuoteClean.Domain.Entities.Quote))!.FindPrimaryKey();
        Assert.That(pk!.Properties.Single().Name, Is.EqualTo("Id"));
    }

    [Test]
    public void MasterComponent_HasPrimaryKey_OnId()
    {
        var pk = _db.Model.FindEntityType(typeof(MasterComponent))!.FindPrimaryKey();
        Assert.That(pk!.Properties.Single().Name, Is.EqualTo("Id"));
    }

    [Test]
    public void MarginConfig_HasPrimaryKey_OnId()
    {
        var pk = _db.Model.FindEntityType(typeof(MarginConfig))!.FindPrimaryKey();
        Assert.That(pk!.Properties.Single().Name, Is.EqualTo("Id"));
    }

    [Test]
    public void AuditLog_HasPrimaryKey_OnId()
    {
        var pk = _db.Model.FindEntityType(typeof(AuditLog))!.FindPrimaryKey();
        Assert.That(pk!.Properties.Single().Name, Is.EqualTo("Id"));
    }

    [Test]
    public void Quote_HasForeignKey_ToCustomer()
    {
        var fks = _db.Model.FindEntityType(typeof(QuoteClean.Domain.Entities.Quote))!.GetForeignKeys();
        Assert.That(fks.Any(fk => fk.PrincipalEntityType.ClrType == typeof(Customer)), Is.True);
    }

    [Test]
    public void Quote_HasForeignKey_ToUser_CreatedBy()
    {
        var fks = _db.Model.FindEntityType(typeof(QuoteClean.Domain.Entities.Quote))!.GetForeignKeys();
        Assert.That(fks.Any(fk => fk.PrincipalEntityType.ClrType == typeof(User)), Is.True);
    }

    [Test]
    public void QuoteLineItem_HasForeignKey_ToQuote()
    {
        var fks = _db.Model.FindEntityType(typeof(QuoteLineItem))!.GetForeignKeys();
        Assert.That(fks.Any(fk => fk.PrincipalEntityType.ClrType == typeof(QuoteClean.Domain.Entities.Quote)), Is.True);
    }

    [Test]
    public void AuditLog_HasForeignKey_ToUser()
    {
        var fks = _db.Model.FindEntityType(typeof(AuditLog))!.GetForeignKeys();
        Assert.That(fks.Any(fk => fk.PrincipalEntityType.ClrType == typeof(User)), Is.True);
    }

    [Test]
    public void User_Email_HasUniqueIndex()
    {
        var indexes = _db.Model.FindEntityType(typeof(User))!.GetIndexes();
        Assert.That(indexes.Any(i =>
            i.IsUnique &&
            i.Properties.Any(p => p.Name == "Email")),
            Is.True);
    }

    [Test]
    public void AllEntityTypes_AreRegisteredInModel()
    {
        var expectedTypes = new[]
        {
            typeof(User), typeof(Customer), typeof(QuoteClean.Domain.Entities.Quote),
            typeof(QuoteLineItem), typeof(MasterComponent),
            typeof(MarginConfig), typeof(AuditLog)
        };

        foreach (var type in expectedTypes)
            Assert.That(_db.Model.FindEntityType(type), Is.Not.Null,
                $"{type.Name} is not registered in the model.");
    }
}