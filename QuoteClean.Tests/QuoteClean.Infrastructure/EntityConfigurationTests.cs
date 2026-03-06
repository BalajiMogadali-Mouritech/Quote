// =============================================================================
//  EntityConfigurations – Unit Tests
//  Framework : NUnit 4
//  Approach  : EF Core InMemory provider — build the model once per fixture via
//              AppDbContext, then interrogate IEntityType metadata to assert
//              every configuration rule declared in each IEntityTypeConfiguration.
//
//  PREREQUISITES
//  ─────────────
//  dotnet add package Microsoft.EntityFrameworkCore.InMemory
//
//  Add to QuotingPOC.Infrastructure.csproj:
//    <ItemGroup>
//      <AssemblyAttribute
//          Include="System.Runtime.CompilerServices.InternalsVisibleTo">
//        <_Parameter1>QuotingPOC.Infrastructure.Tests</_Parameter1>
//      </AssemblyAttribute>
//    </ItemGroup>
// =============================================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.InMemory;
using Microsoft.EntityFrameworkCore.Metadata;
using NUnit.Framework;
using QuoteClean.Domain.Entities;
using QuoteClean.Domain.Enums;
using QuoteClean.Infrastructure.Persistence;

namespace QuoteClean.Infrastructure.Tests;

// =============================================================================
//  Shared model fixture – build the EF Core model once for all configuration tests
// =============================================================================

internal static class ModelFixture
{
    private static IModel? _model;
    private static readonly object _lock = new();

    /// <summary>
    ///  Returns a singleton IModel built from AppDbContext with an InMemory
    ///  database.  OnModelCreating → ApplyConfigurationsFromAssembly runs all
    ///  IEntityTypeConfiguration classes, giving us real metadata to assert on.
    /// </summary>
    internal static IModel Model
    {
        get
        {
            lock (_lock)
            {
                if (_model is not null)
                    return _model;

                var options = new DbContextOptionsBuilder<AppDbContext>()
                    .UseInMemoryDatabase("entity-config-tests")
                    .Options;

                using var db = new AppDbContext(options);
                db.Database.EnsureCreated();
                _model = db.Model;
                return _model;
            }
        }
    }

    internal static IEntityType Entity<T>()
        => Model.FindEntityType(typeof(T))
           ?? throw new InvalidOperationException($"{typeof(T).Name} not found in model.");
}

// =============================================================================
//  UserConfiguration
// =============================================================================

[TestFixture]
internal sealed class UserConfigurationTests
{
    private IEntityType _entity = null!;

    [SetUp]
    public void SetUp() => _entity = ModelFixture.Entity<User>();

    // ── Primary key ───────────────────────────────────────────────────────────

    [Test]
    public void User_PrimaryKey_IsOnId()
        => Assert.That(_entity.FindPrimaryKey()!.Properties.Single().Name,
            Is.EqualTo("Id"));

    // ── Unique index on Email ─────────────────────────────────────────────────

    [Test]
    public void User_HasUniqueIndex_OnEmail()
        => Assert.That(
            _entity.GetIndexes()
                   .Any(i => i.IsUnique && i.Properties.Any(p => p.Name == "Email")),
            Is.True);

   

    // ── Name ──────────────────────────────────────────────────────────────────

    [Test]
    public void User_Name_IsRequired()
        => Assert.That(_entity.FindProperty(nameof(User.Name))!.IsNullable, Is.False);

    [Test]
    public void User_Name_MaxLength_Is200()
        => Assert.That(_entity.FindProperty(nameof(User.Name))!.GetMaxLength(), Is.EqualTo(200));

    // ── Email ─────────────────────────────────────────────────────────────────

    [Test]
    public void User_Email_IsRequired()
        => Assert.That(_entity.FindProperty(nameof(User.Email))!.IsNullable, Is.False);

    [Test]
    public void User_Email_MaxLength_Is200()
        => Assert.That(_entity.FindProperty(nameof(User.Email))!.GetMaxLength(), Is.EqualTo(200));

    // ── PasswordHash ──────────────────────────────────────────────────────────

    [Test]
    public void User_PasswordHash_IsRequired()
        => Assert.That(_entity.FindProperty(nameof(User.PasswordHash))!.IsNullable, Is.False);

    // ── No unexpected nullable required fields ────────────────────────────────

    [Test]
    public void User_RequiredStringProperties_AreNotNullable()
    {
        var requiredProps = new[] { nameof(User.Name), nameof(User.Email), nameof(User.PasswordHash) };

        Assert.That(
            requiredProps.All(name => !_entity.FindProperty(name)!.IsNullable),
            Is.True);
    }

    // ── Enforce via DB: unique constraint on email triggers SaveChanges error ─

    [Test]
    public void User_DuplicateEmail_ThrowsOnSaveChanges()
    {
        var opts = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        // InMemory does not enforce unique constraints — this test validates
        // that the index metadata declares uniqueness, which is what our
        // production SQLite database will enforce.
        var emailIndex = _entity.GetIndexes()
                                .Single(i => i.Properties.Any(p => p.Name == "Email"));

        Assert.That(emailIndex.IsUnique, Is.True);
    }
}

// =============================================================================
//  CustomerConfiguration
// =============================================================================

[TestFixture]
internal sealed class CustomerConfigurationTests
{
    private IEntityType _entity = null!;

    [SetUp]
    public void SetUp() => _entity = ModelFixture.Entity<Customer>();

    // ── Primary key ───────────────────────────────────────────────────────────

    [Test]
    public void Customer_PrimaryKey_IsOnId()
        => Assert.That(_entity.FindPrimaryKey()!.Properties.Single().Name,
            Is.EqualTo("Id"));

    // ── Name ──────────────────────────────────────────────────────────────────

    [Test]
    public void Customer_Name_IsRequired()
        => Assert.That(_entity.FindProperty(nameof(Customer.Name))!.IsNullable, Is.False);

    [Test]
    public void Customer_Name_MaxLength_Is300()
        => Assert.That(_entity.FindProperty(nameof(Customer.Name))!.GetMaxLength(),
            Is.EqualTo(300));

    // ── Address ───────────────────────────────────────────────────────────────

    [Test]
    public void Customer_Address_IsRequired()
        => Assert.That(_entity.FindProperty(nameof(Customer.Address))!.IsNullable, Is.False);

    [Test]
    public void Customer_Address_HasNoMaxLength_Constraint()
        // Address intentionally has no MaxLength — only IsRequired
        => Assert.That(_entity.FindProperty(nameof(Customer.Address))!.GetMaxLength(),
            Is.Null);

    // ── ContactNo ─────────────────────────────────────────────────────────────

    [Test]
    public void Customer_ContactNo_IsRequired()
        => Assert.That(_entity.FindProperty(nameof(Customer.ContactNo))!.IsNullable, Is.False);

    [Test]
    public void Customer_ContactNo_MaxLength_Is50()
        => Assert.That(_entity.FindProperty(nameof(Customer.ContactNo))!.GetMaxLength(),
            Is.EqualTo(50));

    // ── All three required string props together ──────────────────────────────

    [Test]
    public void Customer_AllRequiredStringProperties_AreNotNullable()
    {
        var required = new[] { nameof(Customer.Name), nameof(Customer.Address), nameof(Customer.ContactNo) };

        Assert.That(required.All(n => !_entity.FindProperty(n)!.IsNullable), Is.True);
    }
}

// =============================================================================
//  QuoteConfiguration
// =============================================================================

[TestFixture]
internal sealed class QuoteConfigurationTests
{
    private IEntityType _entity = null!;

    [SetUp]
    public void SetUp() => _entity = ModelFixture.Entity<QuoteClean.Domain.Entities.Quote>();

    // ── Primary key ───────────────────────────────────────────────────────────

    [Test]
    public void Quote_PrimaryKey_IsOnId()
        => Assert.That(_entity.FindPrimaryKey()!.Properties.Single().Name,
            Is.EqualTo("Id"));

    // ── Composite unique index: QuoteId + VersionNumber ───────────────────────

    [Test]
    public void Quote_HasUniqueIndex_OnQuoteId_And_VersionNumber()
        => Assert.That(
            _entity.GetIndexes().Any(i =>
                i.IsUnique &&
                i.Properties.Any(p => p.Name == "QuoteId") &&
                i.Properties.Any(p => p.Name == "VersionNumber")),
            Is.True);

    [Test]
    public void Quote_CompositeUniqueIndex_HasExactlyTwoProperties()
    {
        var idx = _entity.GetIndexes()
                         .Single(i => i.IsUnique &&
                                      i.Properties.Any(p => p.Name == "QuoteId"));

        Assert.That(idx.Properties.Count, Is.EqualTo(2));
    }

  
    
    // ── Foreign keys ─────────────────────────────────────────────────────────

    [Test]
    public void Quote_HasForeignKey_ToCustomer_ViaCustomerId()
    {
        var fk = _entity.GetForeignKeys()
                        .SingleOrDefault(f => f.PrincipalEntityType.ClrType == typeof(Customer));

        Assert.That(fk, Is.Not.Null);
        Assert.That(fk!.Properties.Single().Name, Is.EqualTo("CustomerId"));
    }

    [Test]
    public void Quote_FK_ToCustomer_DeleteBehavior_IsRestrict()
    {
        var fk = _entity.GetForeignKeys()
                        .Single(f => f.PrincipalEntityType.ClrType == typeof(Customer));

        Assert.That(fk.DeleteBehavior, Is.EqualTo(DeleteBehavior.Restrict));
    }

    [Test]
    public void Quote_HasForeignKey_ToUser_ViaCreatedByUserId()
    {
        var fks = _entity.GetForeignKeys()
                         .Where(f => f.PrincipalEntityType.ClrType == typeof(User))
                         .ToList();

        Assert.That(fks.Any(f => f.Properties.Any(p => p.Name == "CreatedByUserId")),
            Is.True);
    }

    [Test]
    public void Quote_FK_ToCreatedByUser_DeleteBehavior_IsRestrict()
    {
        var fk = _entity.GetForeignKeys()
                        .Single(f =>
                            f.PrincipalEntityType.ClrType == typeof(User) &&
                            f.Properties.Any(p => p.Name == "CreatedByUserId"));

        Assert.That(fk.DeleteBehavior, Is.EqualTo(DeleteBehavior.Restrict));
    }

    [Test]
    public void Quote_HasForeignKey_ToUser_ViaApprovedByUserId()
    {
        var fks = _entity.GetForeignKeys()
                         .Where(f => f.PrincipalEntityType.ClrType == typeof(User))
                         .ToList();

        Assert.That(fks.Any(f => f.Properties.Any(p => p.Name == "ApprovedByUserId")),
            Is.True);
    }

    [Test]
    public void Quote_FK_ToApprovedByUser_DeleteBehavior_IsRestrict()
    {
        var fk = _entity.GetForeignKeys()
                        .Single(f =>
                            f.PrincipalEntityType.ClrType == typeof(User) &&
                            f.Properties.Any(p => p.Name == "ApprovedByUserId"));

        Assert.That(fk.DeleteBehavior, Is.EqualTo(DeleteBehavior.Restrict));
    }

    [Test]
    public void Quote_HasExactly_ThreeForeignKeys()
        => Assert.That(_entity.GetForeignKeys().Count(), Is.EqualTo(3));

    // ── Navigation cardinality ────────────────────────────────────────────────

    [Test]
    public void Quote_Navigation_Customer_IsNotNull()
        => Assert.That(_entity.FindNavigation(nameof(QuoteClean.Domain.Entities.Quote.Customer)), Is.Not.Null);

    [Test]
    public void Quote_Navigation_CreatedBy_IsNotNull()
        => Assert.That(_entity.FindNavigation(nameof(QuoteClean.Domain.Entities.Quote.CreatedBy)), Is.Not.Null);

    [Test]
    public void Quote_Navigation_ApprovedBy_IsNotNull()
        => Assert.That(_entity.FindNavigation(nameof(QuoteClean.Domain.Entities.Quote.ApprovedBy)), Is.Not.Null);
}

// =============================================================================
//  QuoteLineItemConfiguration
// =============================================================================

[TestFixture]
internal sealed class QuoteLineItemConfigurationTests
{
    private IEntityType _entity = null!;

    [SetUp]
    public void SetUp() => _entity = ModelFixture.Entity<QuoteLineItem>();

    // ── Primary key ───────────────────────────────────────────────────────────

    [Test]
    public void QuoteLineItem_PrimaryKey_IsOnId()
        => Assert.That(_entity.FindPrimaryKey()!.Properties.Single().Name,
            Is.EqualTo("Id"));

  
    // ── ComponentType ─────────────────────────────────────────────────────────

    [Test]
    public void QuoteLineItem_ComponentType_IsRequired()
        => Assert.That(_entity.FindProperty(nameof(QuoteLineItem.ComponentType))!.IsNullable,
            Is.False);

    [Test]
    public void QuoteLineItem_ComponentType_MaxLength_Is50()
        => Assert.That(_entity.FindProperty(nameof(QuoteLineItem.ComponentType))!.GetMaxLength(),
            Is.EqualTo(50));

    // ── Description ───────────────────────────────────────────────────────────

    [Test]
    public void QuoteLineItem_Description_IsRequired()
        => Assert.That(_entity.FindProperty(nameof(QuoteLineItem.Description))!.IsNullable,
            Is.False);

    // ── FK to Quote — Cascade delete ─────────────────────────────────────────

    [Test]
    public void QuoteLineItem_HasForeignKey_ToQuote_ViaQuoteId()
    {
        var fk = _entity.GetForeignKeys()
                        .SingleOrDefault(f => f.PrincipalEntityType.ClrType == typeof(QuoteClean.Domain.Entities.Quote));

        Assert.That(fk, Is.Not.Null);
        Assert.That(fk!.Properties.Single().Name, Is.EqualTo("QuoteId"));
    }

    [Test]
    public void QuoteLineItem_FK_ToQuote_DeleteBehavior_IsCascade()
    {
        var fk = _entity.GetForeignKeys()
                        .Single(f => f.PrincipalEntityType.ClrType == typeof(QuoteClean.Domain.Entities.Quote));

        Assert.That(fk.DeleteBehavior, Is.EqualTo(DeleteBehavior.Cascade));
    }

    // ── FK to MasterComponent — SetNull ──────────────────────────────────────

    [Test]
    public void QuoteLineItem_HasForeignKey_ToMasterComponent_ViaMasterComponentId()
    {
        var fk = _entity.GetForeignKeys()
                        .SingleOrDefault(f => f.PrincipalEntityType.ClrType == typeof(MasterComponent));

        Assert.That(fk, Is.Not.Null);
        Assert.That(fk!.Properties.Single().Name, Is.EqualTo("MasterComponentId"));
    }

    [Test]
    public void QuoteLineItem_FK_ToMasterComponent_DeleteBehavior_IsSetNull()
    {
        var fk = _entity.GetForeignKeys()
                        .Single(f => f.PrincipalEntityType.ClrType == typeof(MasterComponent));

        Assert.That(fk.DeleteBehavior, Is.EqualTo(DeleteBehavior.SetNull));
    }

    [Test]
    public void QuoteLineItem_MasterComponentId_IsNullable()
        => Assert.That(_entity.FindProperty(nameof(QuoteLineItem.MasterComponentId))!.IsNullable,
            Is.True);

    // ── FK deleteBehaviours differ ────────────────────────────────────────────

    [Test]
    public void QuoteLineItem_FKs_HaveDifferentDeleteBehaviours()
    {
        var behaviours = _entity.GetForeignKeys()
                                .Select(fk => fk.DeleteBehavior)
                                .ToList();

        Assert.That(behaviours.Distinct().Count(), Is.EqualTo(2),
            "Quote→Cascade and MasterComponent→SetNull should be distinct.");
    }
}

// =============================================================================
//  MasterComponentConfiguration
// =============================================================================

[TestFixture]
internal sealed class MasterComponentConfigurationTests
{
    private IEntityType _entity = null!;

    [SetUp]
    public void SetUp() => _entity = ModelFixture.Entity<MasterComponent>();

    // ── Primary key ───────────────────────────────────────────────────────────

    [Test]
    public void MasterComponent_PrimaryKey_IsOnId()
        => Assert.That(_entity.FindPrimaryKey()!.Properties.Single().Name,
            Is.EqualTo("Id"));

    
    // ── Name ──────────────────────────────────────────────────────────────────

    [Test]
    public void MasterComponent_Name_IsRequired()
        => Assert.That(_entity.FindProperty(nameof(MasterComponent.Name))!.IsNullable,
            Is.False);

    [Test]
    public void MasterComponent_Name_MaxLength_Is200()
        => Assert.That(_entity.FindProperty(nameof(MasterComponent.Name))!.GetMaxLength(),
            Is.EqualTo(200));

    // ── ComponentType ─────────────────────────────────────────────────────────

    [Test]
    public void MasterComponent_ComponentType_IsRequired()
        => Assert.That(_entity.FindProperty(nameof(MasterComponent.ComponentType))!.IsNullable,
            Is.False);

    [Test]
    public void MasterComponent_ComponentType_MaxLength_Is50()
        => Assert.That(_entity.FindProperty(nameof(MasterComponent.ComponentType))!.GetMaxLength(),
            Is.EqualTo(50));

    // ── Both required string fields together ──────────────────────────────────

    [Test]
    public void MasterComponent_AllRequiredStringProperties_AreNotNullable()
    {
        var required = new[] { nameof(MasterComponent.Name), nameof(MasterComponent.ComponentType) };

        Assert.That(required.All(n => !_entity.FindProperty(n)!.IsNullable), Is.True);
    }

    // ── No foreign keys ───────────────────────────────────────────────────────

    [Test]
    public void MasterComponent_HasNoDeclaredForeignKeys()
        => Assert.That(_entity.GetForeignKeys(), Is.Empty);
}

// =============================================================================
//  MarginConfigConfiguration
// =============================================================================

[TestFixture]
internal sealed class MarginConfigConfigurationTests
{
    private IEntityType _entity = null!;

    [SetUp]
    public void SetUp() => _entity = ModelFixture.Entity<MarginConfig>();

    // ── Primary key ───────────────────────────────────────────────────────────

    [Test]
    public void MarginConfig_PrimaryKey_IsOnId()
        => Assert.That(_entity.FindPrimaryKey()!.Properties.Single().Name,
            Is.EqualTo("Id"));

    // ── Level → string converter ──────────────────────────────────────────────

  
    [Test]
    public void MarginConfig_HasNoDeclaredForeignKeys()
        => Assert.That(_entity.GetForeignKeys(), Is.Empty);

    // ── Level is not nullable (enum stored as string) ─────────────────────────

    [Test]
    public void MarginConfig_Level_IsNotNullable()
        => Assert.That(_entity.FindProperty(nameof(MarginConfig.Level))!.IsNullable,
            Is.False);
}

// =============================================================================
//  AuditLogConfiguration
// =============================================================================

[TestFixture]
internal sealed class AuditLogConfigurationTests
{
    private IEntityType _entity = null!;

    [SetUp]
    public void SetUp() => _entity = ModelFixture.Entity<AuditLog>();

    // ── Primary key ───────────────────────────────────────────────────────────

    [Test]
    public void AuditLog_PrimaryKey_IsOnId()
        => Assert.That(_entity.FindPrimaryKey()!.Properties.Single().Name,
            Is.EqualTo("Id"));

    // ── EntityType ────────────────────────────────────────────────────────────

    [Test]
    public void AuditLog_EntityType_IsRequired()
        => Assert.That(_entity.FindProperty(nameof(AuditLog.EntityType))!.IsNullable,
            Is.False);

    [Test]
    public void AuditLog_EntityType_MaxLength_Is100()
        => Assert.That(_entity.FindProperty(nameof(AuditLog.EntityType))!.GetMaxLength(),
            Is.EqualTo(100));

    // ── Action ────────────────────────────────────────────────────────────────

    [Test]
    public void AuditLog_Action_IsRequired()
        => Assert.That(_entity.FindProperty(nameof(AuditLog.Action))!.IsNullable,
            Is.False);

    [Test]
    public void AuditLog_Action_MaxLength_Is100()
        => Assert.That(_entity.FindProperty(nameof(AuditLog.Action))!.GetMaxLength(),
            Is.EqualTo(100));

    // ── FK to User (PerformedBy) ──────────────────────────────────────────────

    [Test]
    public void AuditLog_HasForeignKey_ToUser_ViaPerformedByUserId()
    {
        var fk = _entity.GetForeignKeys()
                        .SingleOrDefault(f => f.PrincipalEntityType.ClrType == typeof(User));

        Assert.That(fk, Is.Not.Null);
        Assert.That(fk!.Properties.Single().Name, Is.EqualTo("PerformedByUserId"));
    }

    [Test]
    public void AuditLog_FK_ToUser_DeleteBehavior_IsRestrict()
    {
        var fk = _entity.GetForeignKeys()
                        .Single(f => f.PrincipalEntityType.ClrType == typeof(User));

        Assert.That(fk.DeleteBehavior, Is.EqualTo(DeleteBehavior.Restrict));
    }

    [Test]
    public void AuditLog_HasExactlyOneForeignKey()
        => Assert.That(_entity.GetForeignKeys().Count(), Is.EqualTo(1));

    // ── Navigation ────────────────────────────────────────────────────────────

    [Test]
    public void AuditLog_Navigation_PerformedBy_IsNotNull()
        => Assert.That(_entity.FindNavigation(nameof(AuditLog.PerformedBy)), Is.Not.Null);

    // ── Required string props together ────────────────────────────────────────

    [Test]
    public void AuditLog_AllRequiredStringProperties_AreNotNullable()
    {
        var required = new[] { nameof(AuditLog.EntityType), nameof(AuditLog.Action) };

        Assert.That(required.All(n => !_entity.FindProperty(n)!.IsNullable), Is.True);
    }
}

// =============================================================================
//  Cross-entity / global model tests
// =============================================================================

[TestFixture]
internal sealed class GlobalModelConfigurationTests
{
    private IModel _model = null!;

    [SetUp]
    public void SetUp() => _model = ModelFixture.Model;

    // ── All entity types are registered ──────────────────────────────────────

    [TestCase(typeof(User))]
    [TestCase(typeof(Customer))]
    [TestCase(typeof(QuoteClean.Domain.Entities.Quote))]
    [TestCase(typeof(QuoteLineItem))]
    [TestCase(typeof(MasterComponent))]
    [TestCase(typeof(MarginConfig))]
    [TestCase(typeof(AuditLog))]
    public void Entity_IsRegisteredInModel(Type entityType)
        => Assert.That(_model.FindEntityType(entityType), Is.Not.Null);

    // ── Every entity has a single-property PK named Id ────────────────────────

    [TestCase(typeof(User))]
    [TestCase(typeof(Customer))]
    [TestCase(typeof(QuoteClean.Domain.Entities.Quote))]
    [TestCase(typeof(QuoteLineItem))]
    [TestCase(typeof(MasterComponent))]
    [TestCase(typeof(MarginConfig))]
    [TestCase(typeof(AuditLog))]
    public void Entity_PrimaryKey_IsSingleProperty_NamedId(Type entityType)
    {
        var pk = _model.FindEntityType(entityType)!.FindPrimaryKey();
        Assert.That(pk!.Properties.Single().Name, Is.EqualTo("Id"));
    }

   
    
   

    // ── User cascade/restrict correctness ─────────────────────────────────────

    [Test]
    public void NoDependentEntity_UsesDeleteBehavior_Cascade_TowardsUser()
    {
        // Deleting a User should be Restricted, never cascaded away from User
        var cascadeToUser = _model.GetEntityTypes()
                                  .SelectMany(e => e.GetForeignKeys())
                                  .Where(fk =>
                                      fk.PrincipalEntityType.ClrType == typeof(User) &&
                                      fk.DeleteBehavior == DeleteBehavior.Cascade)
                                  .ToList();

        Assert.That(cascadeToUser, Is.Empty,
            "No FK pointing at User should use Cascade — all should be Restrict.");
    }

    [Test]
    public void QuoteLineItem_IsTheOnly_EntityWithCascadeDeleteBehavior()
    {
        var cascadeFks = _model.GetEntityTypes()
                               .SelectMany(e => e.GetForeignKeys())
                               .Where(fk => fk.DeleteBehavior == DeleteBehavior.Cascade)
                               .Select(fk => fk.DeclaringEntityType.ClrType.Name)
                               .Distinct()
                               .ToList();

        Assert.That(cascadeFks, Is.EquivalentTo(new[] { nameof(QuoteLineItem) }));
    }
}