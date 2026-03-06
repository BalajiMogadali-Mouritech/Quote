using Microsoft.EntityFrameworkCore;
using QuoteClean.Domain.Entities;
using QuoteClean.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;

namespace QuoteClean.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<QuoteClean.Domain.Entities.Quote> Quotes => Set<QuoteClean.Domain.Entities.Quote>();
    public DbSet<QuoteLineItem> QuoteLineItems => Set<QuoteLineItem>();
    public DbSet<MasterComponent> MasterComponents => Set<MasterComponent>();
    public DbSet<MarginConfig> MarginConfigs => Set<MarginConfig>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);
        mb.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        SeedData(mb);
    }

    private static void SeedData(ModelBuilder mb)
    {
        var dt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // ── Users ──────────────────────────────────────────────────────────────
        mb.Entity<User>().HasData(
            new
            {
                Id = 1,
                Name = "System Admin",
                Email = "admin@quoting.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                Role = UserRole.Admin,
                GroupId = (string?)null,
                IsActive = true,
                CreatedAt = dt,
                UpdatedAt = dt
            },
            new
            {
                Id = 2,
                Name = "Jane Manager",
                Email = "manager@quoting.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Manager@123"),
                Role = UserRole.SalesManager,
                GroupId = (string?)"GRP-001",
                IsActive = true,
                CreatedAt = dt,
                UpdatedAt = dt
            },
            new
            {
                Id = 3,
                Name = "John Sales",
                Email = "sales@quoting.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Sales@123"),
                Role = UserRole.SalesRep,
                GroupId = (string?)"GRP-001",
                IsActive = true,
                CreatedAt = dt,
                UpdatedAt = dt
            }
        );

        // ── Master Components – Security Cameras & Services ───────────────────
        mb.Entity<MasterComponent>().HasData(
            // Equipment – Cameras
            new { Id = 1, ComponentType = "Equipment", Name = "Indoor Dome Camera 2MP", Description = "2MP HD indoor dome camera with IR night vision, PoE, motion detection", DefaultCost = 85m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 2, ComponentType = "Equipment", Name = "Indoor Dome Camera 4MP", Description = "4MP indoor dome camera with wide-angle lens, PoE, built-in mic", DefaultCost = 145m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 3, ComponentType = "Equipment", Name = "Outdoor Bullet Camera 4MP", Description = "4MP weatherproof IP67 bullet camera, 30m IR range, PoE", DefaultCost = 195m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 4, ComponentType = "Equipment", Name = "Outdoor Bullet Camera 8MP", Description = "8MP (4K) outdoor bullet camera, 50m IR, IP67, vandal-resistant", DefaultCost = 320m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 5, ComponentType = "Equipment", Name = "PTZ Camera 4MP", Description = "4MP pan-tilt-zoom camera, 25x optical zoom, auto-tracking", DefaultCost = 750m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 6, ComponentType = "Equipment", Name = "PTZ Camera 8MP", Description = "8MP (4K) PTZ camera, 30x optical zoom, smart tracking, IP66", DefaultCost = 1250m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 7, ComponentType = "Equipment", Name = "ANPR Camera", Description = "Automatic number plate recognition camera, 2MP, dedicated lane", DefaultCost = 1800m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 8, ComponentType = "Equipment", Name = "Thermal Camera", Description = "Thermal imaging camera for perimeter detection, 384×288 resolution", DefaultCost = 2500m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },

            // Equipment – Recorders & Storage
            new { Id = 9, ComponentType = "Equipment", Name = "NVR 8-Channel", Description = "8-channel network video recorder, 2TB HDD, H.265+, remote access", DefaultCost = 420m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 10, ComponentType = "Equipment", Name = "NVR 16-Channel", Description = "16-channel NVR, 4TB HDD, H.265+, RAID support, 4K output", DefaultCost = 780m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 11, ComponentType = "Equipment", Name = "NVR 32-Channel", Description = "32-channel enterprise NVR, 8TB HDD, redundant power, RAID 5", DefaultCost = 1450m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 12, ComponentType = "Equipment", Name = "Surveillance HDD 4TB", Description = "4TB surveillance-rated hard drive, 7200 RPM, 24/7 operation", DefaultCost = 110m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 13, ComponentType = "Equipment", Name = "Surveillance HDD 8TB", Description = "8TB surveillance-rated hard drive, 7200 RPM, 24/7 operation", DefaultCost = 195m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },

            // Equipment – Networking & Accessories
            new { Id = 14, ComponentType = "Equipment", Name = "PoE Switch 8-Port", Description = "8-port Gigabit PoE+ switch, 120W budget, unmanaged", DefaultCost = 95m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 15, ComponentType = "Equipment", Name = "PoE Switch 16-Port", Description = "16-port Gigabit PoE+ managed switch, 250W budget, VLAN support", DefaultCost = 225m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 16, ComponentType = "Equipment", Name = "CAT6 Cable (per 100m)", Description = "CAT6 outdoor-rated Ethernet cable, shielded, 100-meter box", DefaultCost = 65m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 17, ComponentType = "Equipment", Name = "Camera Mounting Bracket", Description = "Universal wall/pole mount bracket, stainless steel, weatherproof", DefaultCost = 25m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 18, ComponentType = "Equipment", Name = "Monitoring Workstation", Description = "Surveillance PC workstation, i7 CPU, 16GB RAM, dual monitor support", DefaultCost = 1200m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 19, ComponentType = "Equipment", Name = "27\" Surveillance Monitor", Description = "27-inch Full HD LED monitor, 24/7 rated, BNC/HDMI input", DefaultCost = 350m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 20, ComponentType = "Equipment", Name = "UPS Battery Backup 1500VA", Description = "1500VA / 900W line-interactive UPS, surge protection, 30 min backup", DefaultCost = 280m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },

            // Labour – Installation & Services
            new { Id = 21, ComponentType = "Labour", Name = "Site Survey", Description = "On-site security assessment and camera placement planning (per visit)", DefaultCost = 350m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 22, ComponentType = "Labour", Name = "Camera Installation – Standard", Description = "Install and configure one camera with cabling up to 30m (per camera)", DefaultCost = 120m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 23, ComponentType = "Labour", Name = "Camera Installation – Complex", Description = "High-mount or specialised camera install with cabling 30-80m (per camera)", DefaultCost = 220m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 24, ComponentType = "Labour", Name = "NVR Setup & Configuration", Description = "NVR rack mounting, HDD install, network config, recording setup", DefaultCost = 300m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 25, ComponentType = "Labour", Name = "Network Configuration", Description = "PoE switch setup, VLAN config, IP addressing, remote access setup", DefaultCost = 250m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 26, ComponentType = "Labour", Name = "System Commissioning & Testing", Description = "Full system test, camera focus adjustment, recording verification, handover", DefaultCost = 400m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 27, ComponentType = "Labour", Name = "User Training Session", Description = "2-hour on-site training for client staff on system operation", DefaultCost = 200m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 28, ComponentType = "Labour", Name = "Annual Maintenance Contract", Description = "12-month preventive maintenance, 2 scheduled visits, firmware updates", DefaultCost = 800m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 29, ComponentType = "Labour", Name = "Emergency Callout", Description = "Emergency on-site repair/troubleshooting within 4 hours (per visit)", DefaultCost = 350m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 30, ComponentType = "Labour", Name = "Remote Technical Support (per hour)", Description = "Remote diagnostics, configuration changes, troubleshooting", DefaultCost = 95m, IsActive = true, UpdatedByUserId = 1, CreatedAt = dt, UpdatedAt = dt }
        );

        // ── Margin Configs ────────────────────────────────────────────────────
        mb.Entity<MarginConfig>().HasData(
            new { Id = 1, Level = MarginLevel.Global, GroupId = (string?)null, UserId = (int?)null, MarginPercent = 20m, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 2, Level = MarginLevel.Group, GroupId = (string?)"GRP-001", UserId = (int?)null, MarginPercent = 25m, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 3, Level = MarginLevel.Individual, GroupId = (string?)null, UserId = (int?)3, MarginPercent = 30m, CreatedAt = dt, UpdatedAt = dt }
        );

        // ── Customers ─────────────────────────────────────────────────────────
        mb.Entity<Customer>().HasData(
            new { Id = 1, Name = "Westfield Shopping Centre", Address = "174 Broadway, Sydney NSW 2000, Australia", ContactNo = "+61 2 8236 9200", IsExisting = true, ContractDetails = (string?)"Existing 3-year security contract, renewal due Mar 2025", CreatedAt = dt, UpdatedAt = dt },
            new { Id = 2, Name = "GreenValley Logistics Pty Ltd", Address = "42 Industrial Ave, Melbourne VIC 3000, Australia", ContactNo = "+61 3 9412 5500", IsExisting = false, ContractDetails = (string?)null, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 3, Name = "Sunrise Medical Centre", Address = "8 Health Blvd, Brisbane QLD 4000, Australia", ContactNo = "+61 7 3345 1122", IsExisting = true, ContractDetails = (string?)"Annual maintenance contract active until Dec 2025", CreatedAt = dt, UpdatedAt = dt },
            new { Id = 4, Name = "Harbour View Hotel", Address = "99 Circular Quay, Sydney NSW 2000, Australia", ContactNo = "+61 2 9251 6711", IsExisting = false, ContractDetails = (string?)null, CreatedAt = dt, UpdatedAt = dt },
            new { Id = 5, Name = "TechPark Office Complex", Address = "200 Innovation Dr, Perth WA 6000, Australia", ContactNo = "+61 8 6210 3300", IsExisting = true, ContractDetails = (string?)"Phase 1 completed in 2023. Phase 2 expansion pending.", CreatedAt = dt, UpdatedAt = dt }
        );

        // ── Quotes ────────────────────────────────────────────────────────────
        var jan15 = new DateTime(2025, 1, 15, 9, 0, 0, DateTimeKind.Utc);
        var feb10 = new DateTime(2025, 2, 10, 10, 30, 0, DateTimeKind.Utc);
        var feb20 = new DateTime(2025, 2, 20, 14, 0, 0, DateTimeKind.Utc);
        var mar01 = new DateTime(2025, 3, 1, 8, 0, 0, DateTimeKind.Utc);
        var mar05 = new DateTime(2025, 3, 5, 11, 0, 0, DateTimeKind.Utc);
        var mar10 = new DateTime(2025, 3, 10, 9, 30, 0, DateTimeKind.Utc);
        var mar15 = new DateTime(2025, 3, 15, 16, 0, 0, DateTimeKind.Utc);
        var apr01 = new DateTime(2025, 4, 1, 10, 0, 0, DateTimeKind.Utc);

        mb.Entity<QuoteClean.Domain.Entities.Quote>().HasData(
            // ── Quote 1: Westfield – APPROVED (V1 → V2 approved) ──────────────
            // V1 – Draft (superseded)
            new
            {
                Id = 1,
                QuoteId = "QT-2025-0001",
                QuoteName = "Westfield CCTV Upgrade – Phase 2",
                CustomerId = 1,
                CreatedByUserId = 3,
                QuoteDate = jan15,
                ParentQuoteId = 0,
                VersionNumber = 1,
                IsFinal = false,
                TotalCost = 9480m,
                MarginPercent = 25m,
                MarginLevel = MarginLevel.Group,
                FinalPrice = 12640m,
                Status = QuoteStatus.Draft,
                ApprovalNotes = (string?)null,
                ApprovedByUserId = (int?)null,
                ApprovedAt = (DateTime?)null,
                CreatedAt = jan15,
                UpdatedAt = jan15
            },
            // V2 – Approved (final)
            new
            {
                Id = 2,
                QuoteId = "QT-2025-0001",
                QuoteName = "Westfield CCTV Upgrade – Phase 2",
                CustomerId = 1,
                CreatedByUserId = 3,
                QuoteDate = feb10,
                ParentQuoteId = 1,
                VersionNumber = 2,
                IsFinal = true,
                TotalCost = 12350m,
                MarginPercent = 25m,
                MarginLevel = MarginLevel.Group,
                FinalPrice = 16466.67m,
                Status = QuoteStatus.Approved,
                ApprovalNotes = (string?)"Approved – competitive pricing, client confirmed budget.",
                ApprovedByUserId = (int?)2,
                ApprovedAt = (DateTime?)feb20,
                CreatedAt = feb10,
                UpdatedAt = feb20
            },

            // ── Quote 2: GreenValley Warehouse – SUBMITTED (pending review) ───
            new
            {
                Id = 3,
                QuoteId = "QT-2025-0002",
                QuoteName = "GreenValley Warehouse Security System",
                CustomerId = 2,
                CreatedByUserId = 3,
                QuoteDate = mar01,
                ParentQuoteId = 0,
                VersionNumber = 1,
                IsFinal = true,
                TotalCost = 18540m,
                MarginPercent = 30m,
                MarginLevel = MarginLevel.Individual,
                FinalPrice = 26485.71m,
                Status = QuoteStatus.Submitted,
                ApprovalNotes = (string?)null,
                ApprovedByUserId = (int?)null,
                ApprovedAt = (DateTime?)null,
                CreatedAt = mar01,
                UpdatedAt = mar05
            },

            // ── Quote 3: Sunrise Medical – REJECTED then RESUBMITTED (V1 rejected → V2 submitted) ──
            // V1 – Rejected
            new
            {
                Id = 4,
                QuoteId = "QT-2025-0003",
                QuoteName = "Sunrise Medical Centre – Perimeter Security",
                CustomerId = 3,
                CreatedByUserId = 3,
                QuoteDate = feb10,
                ParentQuoteId = 0,
                VersionNumber = 1,
                IsFinal = true,
                TotalCost = 28900m,
                MarginPercent = 25m,
                MarginLevel = MarginLevel.Group,
                FinalPrice = 38533.33m,
                Status = QuoteStatus.Rejected,
                ApprovalNotes = (string?)"Too expensive – client budget is $30k max. Reduce scope or costs.",
                ApprovedByUserId = (int?)2,
                ApprovedAt = (DateTime?)feb20,
                CreatedAt = feb10,
                UpdatedAt = feb20
            },
            // V2 – Resubmitted with reduced scope
            new
            {
                Id = 5,
                QuoteId = "QT-2025-0003",
                QuoteName = "Sunrise Medical Centre – Perimeter Security (Revised)",
                CustomerId = 3,
                CreatedByUserId = 3,
                QuoteDate = mar10,
                ParentQuoteId = 4,
                VersionNumber = 2,
                IsFinal = true,
                TotalCost = 19250m,
                MarginPercent = 25m,
                MarginLevel = MarginLevel.Group,
                FinalPrice = 25666.67m,
                Status = QuoteStatus.Submitted,
                ApprovalNotes = (string?)null,
                ApprovedByUserId = (int?)null,
                ApprovedAt = (DateTime?)null,
                CreatedAt = mar10,
                UpdatedAt = mar10
            },

            // ── Quote 4: Harbour View Hotel – DRAFT (V1 only, work in progress) ──
            new
            {
                Id = 6,
                QuoteId = "QT-2025-0004",
                QuoteName = "Harbour View Hotel – Lobby & Parking CCTV",
                CustomerId = 4,
                CreatedByUserId = 3,
                QuoteDate = mar15,
                ParentQuoteId = 0,
                VersionNumber = 1,
                IsFinal = false,
                TotalCost = 6870m,
                MarginPercent = 30m,
                MarginLevel = MarginLevel.Individual,
                FinalPrice = 9814.29m,
                Status = QuoteStatus.Draft,
                ApprovalNotes = (string?)null,
                ApprovedByUserId = (int?)null,
                ApprovedAt = (DateTime?)null,
                CreatedAt = mar15,
                UpdatedAt = mar15
            },

            // ── Quote 5: TechPark – FINALIZED (V1 → V2 → V3 finalized) ───────
            // V1 – Draft
            new
            {
                Id = 7,
                QuoteId = "QT-2025-0005",
                QuoteName = "TechPark Office Complex – Full Security Overhaul",
                CustomerId = 5,
                CreatedByUserId = 3,
                QuoteDate = jan15,
                ParentQuoteId = 0,
                VersionNumber = 1,
                IsFinal = false,
                TotalCost = 32750m,
                MarginPercent = 25m,
                MarginLevel = MarginLevel.Group,
                FinalPrice = 43666.67m,
                Status = QuoteStatus.Draft,
                ApprovalNotes = (string?)null,
                ApprovedByUserId = (int?)null,
                ApprovedAt = (DateTime?)null,
                CreatedAt = jan15,
                UpdatedAt = jan15
            },
            // V2 – Submitted then Approved
            new
            {
                Id = 8,
                QuoteId = "QT-2025-0005",
                QuoteName = "TechPark Office Complex – Full Security Overhaul",
                CustomerId = 5,
                CreatedByUserId = 3,
                QuoteDate = feb10,
                ParentQuoteId = 7,
                VersionNumber = 2,
                IsFinal = false,
                TotalCost = 35200m,
                MarginPercent = 25m,
                MarginLevel = MarginLevel.Group,
                FinalPrice = 46933.33m,
                Status = QuoteStatus.Approved,
                ApprovalNotes = (string?)"Good scope. Client signed off on Phase 2 additions.",
                ApprovedByUserId = (int?)2,
                ApprovedAt = (DateTime?)mar01,
                CreatedAt = feb10,
                UpdatedAt = mar01
            },
            // V3 – Finalized
            new
            {
                Id = 9,
                QuoteId = "QT-2025-0005",
                QuoteName = "TechPark Office Complex – Full Security Overhaul (Final)",
                CustomerId = 5,
                CreatedByUserId = 3,
                QuoteDate = mar10,
                ParentQuoteId = 7,
                VersionNumber = 3,
                IsFinal = true,
                TotalCost = 36100m,
                MarginPercent = 25m,
                MarginLevel = MarginLevel.Group,
                FinalPrice = 48133.33m,
                Status = QuoteStatus.Finalized,
                ApprovalNotes = (string?)"Final version – PO received from client, project kick-off scheduled.",
                ApprovedByUserId = (int?)2,
                ApprovedAt = (DateTime?)mar15,
                CreatedAt = mar10,
                UpdatedAt = mar15
            }
        );

        // ── Quote Line Items ──────────────────────────────────────────────────

        mb.Entity<QuoteLineItem>().HasData(

            // ── Quote 1 (V1 – Westfield draft, Id=1) ─────────────────────────
            new { Id = 1, QuoteId = 1, ComponentType = "Equipment", Description = "Outdoor Bullet Camera 4MP", Cost = 1560m, MasterComponentId = (int?)3, CreatedAt = jan15, UpdatedAt = jan15 },  // 8 × $195
            new { Id = 2, QuoteId = 1, ComponentType = "Equipment", Description = "NVR 16-Channel", Cost = 780m, MasterComponentId = (int?)10, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 3, QuoteId = 1, ComponentType = "Equipment", Description = "PoE Switch 16-Port", Cost = 225m, MasterComponentId = (int?)15, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 4, QuoteId = 1, ComponentType = "Equipment", Description = "Surveillance HDD 4TB", Cost = 220m, MasterComponentId = (int?)12, CreatedAt = jan15, UpdatedAt = jan15 },   // 2 × $110
            new { Id = 5, QuoteId = 1, ComponentType = "Labour", Description = "Site Survey", Cost = 350m, MasterComponentId = (int?)21, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 6, QuoteId = 1, ComponentType = "Labour", Description = "Camera Installation – Standard (×8)", Cost = 960m, MasterComponentId = (int?)22, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 7, QuoteId = 1, ComponentType = "Labour", Description = "NVR Setup & Configuration", Cost = 300m, MasterComponentId = (int?)24, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 8, QuoteId = 1, ComponentType = "Labour", Description = "System Commissioning & Testing", Cost = 400m, MasterComponentId = (int?)26, CreatedAt = jan15, UpdatedAt = jan15 },
            // Subtotal: 4785 (equipment) + 2010 (labour) ≈ but seeded TotalCost shown above may differ for demo

            // ── Quote 2 (V2 – Westfield approved, Id=2) ──────────────────────
            new { Id = 9, QuoteId = 2, ComponentType = "Equipment", Description = "Outdoor Bullet Camera 4MP (×10)", Cost = 1950m, MasterComponentId = (int?)3, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 10, QuoteId = 2, ComponentType = "Equipment", Description = "Indoor Dome Camera 4MP (×4)", Cost = 580m, MasterComponentId = (int?)2, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 11, QuoteId = 2, ComponentType = "Equipment", Description = "PTZ Camera 4MP (×1)", Cost = 750m, MasterComponentId = (int?)5, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 12, QuoteId = 2, ComponentType = "Equipment", Description = "NVR 16-Channel", Cost = 780m, MasterComponentId = (int?)10, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 13, QuoteId = 2, ComponentType = "Equipment", Description = "Surveillance HDD 8TB (×2)", Cost = 390m, MasterComponentId = (int?)13, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 14, QuoteId = 2, ComponentType = "Equipment", Description = "PoE Switch 16-Port (×2)", Cost = 450m, MasterComponentId = (int?)15, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 15, QuoteId = 2, ComponentType = "Equipment", Description = "CAT6 Cable (×5 boxes)", Cost = 325m, MasterComponentId = (int?)16, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 16, QuoteId = 2, ComponentType = "Equipment", Description = "Camera Mounting Bracket (×15)", Cost = 375m, MasterComponentId = (int?)17, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 17, QuoteId = 2, ComponentType = "Labour", Description = "Site Survey", Cost = 350m, MasterComponentId = (int?)21, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 18, QuoteId = 2, ComponentType = "Labour", Description = "Camera Installation – Standard (×14)", Cost = 1680m, MasterComponentId = (int?)22, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 19, QuoteId = 2, ComponentType = "Labour", Description = "Camera Installation – Complex (PTZ ×1)", Cost = 220m, MasterComponentId = (int?)23, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 20, QuoteId = 2, ComponentType = "Labour", Description = "NVR Setup & Configuration", Cost = 300m, MasterComponentId = (int?)24, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 21, QuoteId = 2, ComponentType = "Labour", Description = "Network Configuration", Cost = 250m, MasterComponentId = (int?)25, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 22, QuoteId = 2, ComponentType = "Labour", Description = "System Commissioning & Testing", Cost = 400m, MasterComponentId = (int?)26, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 23, QuoteId = 2, ComponentType = "Labour", Description = "User Training Session", Cost = 200m, MasterComponentId = (int?)27, CreatedAt = feb10, UpdatedAt = feb10 },

            // ── Quote 3 (GreenValley Warehouse – Submitted, Id=3) ─────────────
            new { Id = 24, QuoteId = 3, ComponentType = "Equipment", Description = "Outdoor Bullet Camera 8MP (×12)", Cost = 3840m, MasterComponentId = (int?)4, CreatedAt = mar01, UpdatedAt = mar01 },
            new { Id = 25, QuoteId = 3, ComponentType = "Equipment", Description = "PTZ Camera 8MP (×2)", Cost = 2500m, MasterComponentId = (int?)6, CreatedAt = mar01, UpdatedAt = mar01 },
            new { Id = 26, QuoteId = 3, ComponentType = "Equipment", Description = "ANPR Camera (×2)", Cost = 3600m, MasterComponentId = (int?)7, CreatedAt = mar01, UpdatedAt = mar01 },
            new { Id = 27, QuoteId = 3, ComponentType = "Equipment", Description = "NVR 32-Channel", Cost = 1450m, MasterComponentId = (int?)11, CreatedAt = mar01, UpdatedAt = mar01 },
            new { Id = 28, QuoteId = 3, ComponentType = "Equipment", Description = "Surveillance HDD 8TB (×4)", Cost = 780m, MasterComponentId = (int?)13, CreatedAt = mar01, UpdatedAt = mar01 },
            new { Id = 29, QuoteId = 3, ComponentType = "Equipment", Description = "PoE Switch 16-Port (×2)", Cost = 450m, MasterComponentId = (int?)15, CreatedAt = mar01, UpdatedAt = mar01 },
            new { Id = 30, QuoteId = 3, ComponentType = "Equipment", Description = "UPS Battery Backup 1500VA (×2)", Cost = 560m, MasterComponentId = (int?)20, CreatedAt = mar01, UpdatedAt = mar01 },
            new { Id = 31, QuoteId = 3, ComponentType = "Labour", Description = "Site Survey", Cost = 350m, MasterComponentId = (int?)21, CreatedAt = mar01, UpdatedAt = mar01 },
            new { Id = 32, QuoteId = 3, ComponentType = "Labour", Description = "Camera Installation – Complex (×16)", Cost = 3520m, MasterComponentId = (int?)23, CreatedAt = mar01, UpdatedAt = mar01 },
            new { Id = 33, QuoteId = 3, ComponentType = "Labour", Description = "NVR Setup & Configuration", Cost = 300m, MasterComponentId = (int?)24, CreatedAt = mar01, UpdatedAt = mar01 },
            new { Id = 34, QuoteId = 3, ComponentType = "Labour", Description = "Network Configuration", Cost = 250m, MasterComponentId = (int?)25, CreatedAt = mar01, UpdatedAt = mar01 },
            new { Id = 35, QuoteId = 3, ComponentType = "Labour", Description = "System Commissioning & Testing", Cost = 400m, MasterComponentId = (int?)26, CreatedAt = mar01, UpdatedAt = mar01 },
            new { Id = 36, QuoteId = 3, ComponentType = "Labour", Description = "User Training Session", Cost = 200m, MasterComponentId = (int?)27, CreatedAt = mar01, UpdatedAt = mar01 },
            new { Id = 37, QuoteId = 3, ComponentType = "Labour", Description = "Annual Maintenance Contract", Cost = 800m, MasterComponentId = (int?)28, CreatedAt = mar01, UpdatedAt = mar01 },

            // ── Quote 4 V1 (Sunrise Medical – Rejected, Id=4) ─────────────────
            new { Id = 38, QuoteId = 4, ComponentType = "Equipment", Description = "Thermal Camera (×4)", Cost = 10000m, MasterComponentId = (int?)8, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 39, QuoteId = 4, ComponentType = "Equipment", Description = "Outdoor Bullet Camera 8MP (×8)", Cost = 2560m, MasterComponentId = (int?)4, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 40, QuoteId = 4, ComponentType = "Equipment", Description = "PTZ Camera 8MP (×2)", Cost = 2500m, MasterComponentId = (int?)6, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 41, QuoteId = 4, ComponentType = "Equipment", Description = "NVR 32-Channel", Cost = 1450m, MasterComponentId = (int?)11, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 42, QuoteId = 4, ComponentType = "Equipment", Description = "Surveillance HDD 8TB (×4)", Cost = 780m, MasterComponentId = (int?)13, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 43, QuoteId = 4, ComponentType = "Equipment", Description = "Monitoring Workstation", Cost = 1200m, MasterComponentId = (int?)18, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 44, QuoteId = 4, ComponentType = "Equipment", Description = "27\" Surveillance Monitor (×2)", Cost = 700m, MasterComponentId = (int?)19, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 45, QuoteId = 4, ComponentType = "Labour", Description = "Site Survey", Cost = 350m, MasterComponentId = (int?)21, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 46, QuoteId = 4, ComponentType = "Labour", Description = "Camera Installation – Complex (×14)", Cost = 3080m, MasterComponentId = (int?)23, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 47, QuoteId = 4, ComponentType = "Labour", Description = "NVR Setup & Configuration", Cost = 300m, MasterComponentId = (int?)24, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 48, QuoteId = 4, ComponentType = "Labour", Description = "System Commissioning & Testing", Cost = 400m, MasterComponentId = (int?)26, CreatedAt = feb10, UpdatedAt = feb10 },

            // ── Quote 5 V2 (Sunrise Medical – Resubmitted, Id=5) ─────────────
            new { Id = 49, QuoteId = 5, ComponentType = "Equipment", Description = "Thermal Camera (×2)", Cost = 5000m, MasterComponentId = (int?)8, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 50, QuoteId = 5, ComponentType = "Equipment", Description = "Outdoor Bullet Camera 4MP (×8)", Cost = 1560m, MasterComponentId = (int?)3, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 51, QuoteId = 5, ComponentType = "Equipment", Description = "NVR 16-Channel", Cost = 780m, MasterComponentId = (int?)10, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 52, QuoteId = 5, ComponentType = "Equipment", Description = "Surveillance HDD 8TB (×2)", Cost = 390m, MasterComponentId = (int?)13, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 53, QuoteId = 5, ComponentType = "Equipment", Description = "PoE Switch 16-Port", Cost = 225m, MasterComponentId = (int?)15, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 54, QuoteId = 5, ComponentType = "Labour", Description = "Site Survey", Cost = 350m, MasterComponentId = (int?)21, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 55, QuoteId = 5, ComponentType = "Labour", Description = "Camera Installation – Standard (×8)", Cost = 960m, MasterComponentId = (int?)22, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 56, QuoteId = 5, ComponentType = "Labour", Description = "Camera Installation – Complex (×2)", Cost = 440m, MasterComponentId = (int?)23, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 57, QuoteId = 5, ComponentType = "Labour", Description = "NVR Setup & Configuration", Cost = 300m, MasterComponentId = (int?)24, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 58, QuoteId = 5, ComponentType = "Labour", Description = "System Commissioning & Testing", Cost = 400m, MasterComponentId = (int?)26, CreatedAt = mar10, UpdatedAt = mar10 },

            // ── Quote 6 (Harbour View Hotel – Draft, Id=6) ────────────────────
            new { Id = 59, QuoteId = 6, ComponentType = "Equipment", Description = "Indoor Dome Camera 4MP (×6)", Cost = 870m, MasterComponentId = (int?)2, CreatedAt = mar15, UpdatedAt = mar15 },
            new { Id = 60, QuoteId = 6, ComponentType = "Equipment", Description = "Outdoor Bullet Camera 4MP (×4)", Cost = 780m, MasterComponentId = (int?)3, CreatedAt = mar15, UpdatedAt = mar15 },
            new { Id = 61, QuoteId = 6, ComponentType = "Equipment", Description = "NVR 16-Channel", Cost = 780m, MasterComponentId = (int?)10, CreatedAt = mar15, UpdatedAt = mar15 },
            new { Id = 62, QuoteId = 6, ComponentType = "Equipment", Description = "PoE Switch 16-Port", Cost = 225m, MasterComponentId = (int?)15, CreatedAt = mar15, UpdatedAt = mar15 },
            new { Id = 63, QuoteId = 6, ComponentType = "Equipment", Description = "Surveillance HDD 4TB (×2)", Cost = 220m, MasterComponentId = (int?)12, CreatedAt = mar15, UpdatedAt = mar15 },
            new { Id = 64, QuoteId = 6, ComponentType = "Labour", Description = "Site Survey", Cost = 350m, MasterComponentId = (int?)21, CreatedAt = mar15, UpdatedAt = mar15 },
            new { Id = 65, QuoteId = 6, ComponentType = "Labour", Description = "Camera Installation – Standard (×10)", Cost = 1200m, MasterComponentId = (int?)22, CreatedAt = mar15, UpdatedAt = mar15 },
            new { Id = 66, QuoteId = 6, ComponentType = "Labour", Description = "NVR Setup & Configuration", Cost = 300m, MasterComponentId = (int?)24, CreatedAt = mar15, UpdatedAt = mar15 },
            new { Id = 67, QuoteId = 6, ComponentType = "Labour", Description = "System Commissioning & Testing", Cost = 400m, MasterComponentId = (int?)26, CreatedAt = mar15, UpdatedAt = mar15 },

            // ── Quote 7 V1 (TechPark – Draft, Id=7) ──────────────────────────
            new { Id = 68, QuoteId = 7, ComponentType = "Equipment", Description = "Outdoor Bullet Camera 8MP (×20)", Cost = 6400m, MasterComponentId = (int?)4, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 69, QuoteId = 7, ComponentType = "Equipment", Description = "Indoor Dome Camera 4MP (×10)", Cost = 1450m, MasterComponentId = (int?)2, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 70, QuoteId = 7, ComponentType = "Equipment", Description = "PTZ Camera 8MP (×2)", Cost = 2500m, MasterComponentId = (int?)6, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 71, QuoteId = 7, ComponentType = "Equipment", Description = "NVR 32-Channel (×2)", Cost = 2900m, MasterComponentId = (int?)11, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 72, QuoteId = 7, ComponentType = "Equipment", Description = "Surveillance HDD 8TB (×6)", Cost = 1170m, MasterComponentId = (int?)13, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 73, QuoteId = 7, ComponentType = "Equipment", Description = "PoE Switch 16-Port (×4)", Cost = 900m, MasterComponentId = (int?)15, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 74, QuoteId = 7, ComponentType = "Equipment", Description = "UPS Battery Backup 1500VA (×3)", Cost = 840m, MasterComponentId = (int?)20, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 75, QuoteId = 7, ComponentType = "Equipment", Description = "Monitoring Workstation", Cost = 1200m, MasterComponentId = (int?)18, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 76, QuoteId = 7, ComponentType = "Equipment", Description = "27\" Surveillance Monitor (×2)", Cost = 700m, MasterComponentId = (int?)19, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 77, QuoteId = 7, ComponentType = "Labour", Description = "Site Survey (×2 visits)", Cost = 700m, MasterComponentId = (int?)21, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 78, QuoteId = 7, ComponentType = "Labour", Description = "Camera Installation – Standard (×30)", Cost = 3600m, MasterComponentId = (int?)22, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 79, QuoteId = 7, ComponentType = "Labour", Description = "Camera Installation – Complex (×2)", Cost = 440m, MasterComponentId = (int?)23, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 80, QuoteId = 7, ComponentType = "Labour", Description = "NVR Setup & Configuration (×2)", Cost = 600m, MasterComponentId = (int?)24, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 81, QuoteId = 7, ComponentType = "Labour", Description = "Network Configuration", Cost = 250m, MasterComponentId = (int?)25, CreatedAt = jan15, UpdatedAt = jan15 },
            new { Id = 82, QuoteId = 7, ComponentType = "Labour", Description = "System Commissioning & Testing", Cost = 400m, MasterComponentId = (int?)26, CreatedAt = jan15, UpdatedAt = jan15 },

            // ── Quote 8 V2 (TechPark – Approved, Id=8) ───────────────────────
            new { Id = 83, QuoteId = 8, ComponentType = "Equipment", Description = "Outdoor Bullet Camera 8MP (×20)", Cost = 6400m, MasterComponentId = (int?)4, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 84, QuoteId = 8, ComponentType = "Equipment", Description = "Indoor Dome Camera 4MP (×12)", Cost = 1740m, MasterComponentId = (int?)2, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 85, QuoteId = 8, ComponentType = "Equipment", Description = "PTZ Camera 8MP (×2)", Cost = 2500m, MasterComponentId = (int?)6, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 86, QuoteId = 8, ComponentType = "Equipment", Description = "ANPR Camera (×1)", Cost = 1800m, MasterComponentId = (int?)7, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 87, QuoteId = 8, ComponentType = "Equipment", Description = "NVR 32-Channel (×2)", Cost = 2900m, MasterComponentId = (int?)11, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 88, QuoteId = 8, ComponentType = "Equipment", Description = "Surveillance HDD 8TB (×8)", Cost = 1560m, MasterComponentId = (int?)13, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 89, QuoteId = 8, ComponentType = "Equipment", Description = "PoE Switch 16-Port (×4)", Cost = 900m, MasterComponentId = (int?)15, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 90, QuoteId = 8, ComponentType = "Equipment", Description = "UPS Battery Backup 1500VA (×3)", Cost = 840m, MasterComponentId = (int?)20, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 91, QuoteId = 8, ComponentType = "Equipment", Description = "Monitoring Workstation", Cost = 1200m, MasterComponentId = (int?)18, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 92, QuoteId = 8, ComponentType = "Equipment", Description = "27\" Surveillance Monitor (×2)", Cost = 700m, MasterComponentId = (int?)19, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 93, QuoteId = 8, ComponentType = "Labour", Description = "Site Survey (×2 visits)", Cost = 700m, MasterComponentId = (int?)21, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 94, QuoteId = 8, ComponentType = "Labour", Description = "Camera Installation – Standard (×32)", Cost = 3840m, MasterComponentId = (int?)22, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 95, QuoteId = 8, ComponentType = "Labour", Description = "Camera Installation – Complex (×3)", Cost = 660m, MasterComponentId = (int?)23, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 96, QuoteId = 8, ComponentType = "Labour", Description = "NVR Setup & Configuration (×2)", Cost = 600m, MasterComponentId = (int?)24, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 97, QuoteId = 8, ComponentType = "Labour", Description = "Network Configuration", Cost = 250m, MasterComponentId = (int?)25, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 98, QuoteId = 8, ComponentType = "Labour", Description = "System Commissioning & Testing", Cost = 400m, MasterComponentId = (int?)26, CreatedAt = feb10, UpdatedAt = feb10 },
            new { Id = 99, QuoteId = 8, ComponentType = "Labour", Description = "User Training Session (×2)", Cost = 400m, MasterComponentId = (int?)27, CreatedAt = feb10, UpdatedAt = feb10 },

            // ── Quote 9 V3 (TechPark – Finalized, Id=9) ──────────────────────
            new { Id = 100, QuoteId = 9, ComponentType = "Equipment", Description = "Outdoor Bullet Camera 8MP (×20)", Cost = 6400m, MasterComponentId = (int?)4, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 101, QuoteId = 9, ComponentType = "Equipment", Description = "Indoor Dome Camera 4MP (×12)", Cost = 1740m, MasterComponentId = (int?)2, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 102, QuoteId = 9, ComponentType = "Equipment", Description = "PTZ Camera 8MP (×2)", Cost = 2500m, MasterComponentId = (int?)6, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 103, QuoteId = 9, ComponentType = "Equipment", Description = "ANPR Camera (×1)", Cost = 1800m, MasterComponentId = (int?)7, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 104, QuoteId = 9, ComponentType = "Equipment", Description = "NVR 32-Channel (×2)", Cost = 2900m, MasterComponentId = (int?)11, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 105, QuoteId = 9, ComponentType = "Equipment", Description = "Surveillance HDD 8TB (×8)", Cost = 1560m, MasterComponentId = (int?)13, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 106, QuoteId = 9, ComponentType = "Equipment", Description = "PoE Switch 16-Port (×4)", Cost = 900m, MasterComponentId = (int?)15, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 107, QuoteId = 9, ComponentType = "Equipment", Description = "CAT6 Cable (×10 boxes)", Cost = 650m, MasterComponentId = (int?)16, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 108, QuoteId = 9, ComponentType = "Equipment", Description = "UPS Battery Backup 1500VA (×3)", Cost = 840m, MasterComponentId = (int?)20, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 109, QuoteId = 9, ComponentType = "Equipment", Description = "Monitoring Workstation", Cost = 1200m, MasterComponentId = (int?)18, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 110, QuoteId = 9, ComponentType = "Equipment", Description = "27\" Surveillance Monitor (×2)", Cost = 700m, MasterComponentId = (int?)19, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 111, QuoteId = 9, ComponentType = "Labour", Description = "Site Survey (×2 visits)", Cost = 700m, MasterComponentId = (int?)21, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 112, QuoteId = 9, ComponentType = "Labour", Description = "Camera Installation – Standard (×32)", Cost = 3840m, MasterComponentId = (int?)22, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 113, QuoteId = 9, ComponentType = "Labour", Description = "Camera Installation – Complex (×3)", Cost = 660m, MasterComponentId = (int?)23, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 114, QuoteId = 9, ComponentType = "Labour", Description = "NVR Setup & Configuration (×2)", Cost = 600m, MasterComponentId = (int?)24, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 115, QuoteId = 9, ComponentType = "Labour", Description = "Network Configuration", Cost = 250m, MasterComponentId = (int?)25, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 116, QuoteId = 9, ComponentType = "Labour", Description = "System Commissioning & Testing", Cost = 400m, MasterComponentId = (int?)26, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 117, QuoteId = 9, ComponentType = "Labour", Description = "User Training Session (×2)", Cost = 400m, MasterComponentId = (int?)27, CreatedAt = mar10, UpdatedAt = mar10 },
            new { Id = 118, QuoteId = 9, ComponentType = "Labour", Description = "Annual Maintenance Contract", Cost = 800m, MasterComponentId = (int?)28, CreatedAt = mar10, UpdatedAt = mar10 }
        );
    }
}