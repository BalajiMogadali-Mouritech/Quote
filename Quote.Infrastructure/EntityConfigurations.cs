using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuoteClean.Domain.Entities;
using QuoteClean.Domain.Enums;

namespace QuoteClean.Infrastructure.Persistence.Configurations;


internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.HasKey(u => u.Id);
        b.HasIndex(u => u.Email).IsUnique();
        b.Property(u => u.Role).HasConversion<string>();
        b.Property(u => u.Name).IsRequired().HasMaxLength(200);
        b.Property(u => u.Email).IsRequired().HasMaxLength(200);
        b.Property(u => u.PasswordHash).IsRequired();
    }
}

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.HasKey(c => c.Id);
        b.Property(c => c.Name).IsRequired().HasMaxLength(300);
        b.Property(c => c.Address).IsRequired();
        b.Property(c => c.ContactNo).IsRequired().HasMaxLength(50);
    }
}

internal sealed class QuoteConfiguration : IEntityTypeConfiguration<QuoteClean.Domain.Entities.Quote>
{
    public void Configure(EntityTypeBuilder<QuoteClean.Domain.Entities.Quote> b)
    {
        b.HasKey(q => q.Id);
        b.HasIndex(q => new { q.QuoteId, q.VersionNumber }).IsUnique();

        b.Property(q => q.Status).HasConversion<string>();
        b.Property(q => q.MarginLevel).HasConversion<string>();

        // Decimal stored as TEXT for SQLite compatibility
        b.Property(q => q.TotalCost).HasColumnType("TEXT");
        b.Property(q => q.MarginPercent).HasColumnType("TEXT");
        b.Property(q => q.FinalPrice).HasColumnType("TEXT");

        b.HasOne(q => q.Customer)
         .WithMany(c => c.Quotes)
         .HasForeignKey(q => q.CustomerId)
         .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(q => q.CreatedBy)
         .WithMany(u => u.Quotes)
         .HasForeignKey(q => q.CreatedByUserId)
         .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(q => q.ApprovedBy)
         .WithMany()
         .HasForeignKey(q => q.ApprovedByUserId)
         .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class QuoteLineItemConfiguration : IEntityTypeConfiguration<QuoteLineItem>
{
    public void Configure(EntityTypeBuilder<QuoteLineItem> b)
    {
        b.HasKey(li => li.Id);
        b.Property(li => li.Cost).HasColumnType("TEXT");
        b.Property(li => li.ComponentType).IsRequired().HasMaxLength(50);
        b.Property(li => li.Description).IsRequired();

        b.HasOne(li => li.Quote)
         .WithMany(q => q.LineItems)
         .HasForeignKey(li => li.QuoteId)
         .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(li => li.MasterComponent)
         .WithMany()
         .HasForeignKey(li => li.MasterComponentId)
         .OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class MasterComponentConfiguration : IEntityTypeConfiguration<MasterComponent>
{
    public void Configure(EntityTypeBuilder<MasterComponent> b)
    {
        b.HasKey(mc => mc.Id);
        b.Property(mc => mc.DefaultCost).HasColumnType("TEXT");
        b.Property(mc => mc.Name).IsRequired().HasMaxLength(200);
        b.Property(mc => mc.ComponentType).IsRequired().HasMaxLength(50);
    }
}

internal sealed class MarginConfigConfiguration : IEntityTypeConfiguration<MarginConfig>
{
    public void Configure(EntityTypeBuilder<MarginConfig> b)
    {
        b.HasKey(mc => mc.Id);
        b.Property(mc => mc.Level).HasConversion<string>();
        b.Property(mc => mc.MarginPercent).HasColumnType("TEXT");
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.HasKey(a => a.Id);
        b.Property(a => a.EntityType).IsRequired().HasMaxLength(100);
        b.Property(a => a.Action).IsRequired().HasMaxLength(100);

        b.HasOne(a => a.PerformedBy)
         .WithMany(u => u.AuditLogs)
         .HasForeignKey(a => a.PerformedByUserId)
         .OnDelete(DeleteBehavior.Restrict);
    }
}