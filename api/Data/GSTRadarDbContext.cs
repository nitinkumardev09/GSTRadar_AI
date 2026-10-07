using Microsoft.EntityFrameworkCore;
using GSTRadar.Api.Domain.Entities;
using GSTRadar.Api.Domain.Enums;

namespace GSTRadar.Api.Data;

public class GSTRadarDbContext : DbContext
{
    public GSTRadarDbContext(DbContextOptions<GSTRadarDbContext> options) : base(options)
    {
    }

    public DbSet<Firm> Firms => Set<Firm>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Discrepancy> Discrepancies => Set<Discrepancy>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Register PostgreSQL Enum types
        modelBuilder.HasPostgresEnum<ReconStatus>("public", "recon_status_enum");
        modelBuilder.HasPostgresEnum<NoticeStatus>("public", "notice_status_enum");
        modelBuilder.HasPostgresEnum<UserRole>("public", "user_role_enum");
        modelBuilder.HasPostgresEnum<PlanTier>("public", "plan_tier_enum");
        modelBuilder.HasPostgresEnum<SubscriptionStatus>("public", "sub_status_enum");

        // Map Firm
        modelBuilder.Entity<Firm>(entity =>
        {
            entity.ToTable("firms");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.FirmName).HasColumnName("firm_name");
            entity.Property(e => e.Frn).HasColumnName("frn");
            entity.Property(e => e.City).HasColumnName("city");
            entity.Property(e => e.ContactPhone).HasColumnName("contact_phone");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        });

        // Map User
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.FirmId).HasColumnName("firm_id");
            entity.Property(e => e.FullName).HasColumnName("full_name");
            entity.Property(e => e.Email).HasColumnName("email");
            entity.Property(e => e.PasswordHash).HasColumnName("password_hash");
            entity.Property(e => e.Role).HasColumnName("role");
            entity.Property(e => e.Avatar).HasColumnName("avatar");
            entity.Property(e => e.IsActive).HasColumnName("is_active");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        });

        // Map Subscription
        modelBuilder.Entity<Subscription>(entity =>
        {
            entity.ToTable("subscriptions");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.FirmId).HasColumnName("firm_id");
            entity.Property(e => e.PlanTier).HasColumnName("plan_tier");
            entity.Property(e => e.BillingCycle).HasColumnName("billing_cycle");
            entity.Property(e => e.Price).HasColumnName("price");
            entity.Property(e => e.ScansQuota).HasColumnName("scans_quota");
            entity.Property(e => e.ScansUsed).HasColumnName("scans_used");
            entity.Property(e => e.Status).HasColumnName("status");
            entity.Property(e => e.StartDate).HasColumnName("start_date");
            entity.Property(e => e.RenewalDate).HasColumnName("renewal_date");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        });

        // Map Client
        modelBuilder.Entity<Client>(entity =>
        {
            entity.ToTable("clients");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.FirmId).HasColumnName("firm_id");
            entity.Property(e => e.TradeName).HasColumnName("trade_name");
            entity.Property(e => e.LegalName).HasColumnName("legal_name");
            entity.Property(e => e.Gstin).HasColumnName("gstin");
            entity.Ignore(e => e.Pan); // Pan is generated stored in Postgres
            entity.Property(e => e.ContactPhone).HasColumnName("contact_phone");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.Property(e => e.ModifiedDate).HasColumnName("modified_date");
            entity.Property(e => e.DeletedBy).HasColumnName("deleted_by");
            entity.Property(e => e.IsDeleted).HasColumnName("is_deleted");
            entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
        });

        // Map Invoice
        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.ToTable("invoices");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ClientId).HasColumnName("client_id");
            entity.Property(e => e.VendorGstin).HasColumnName("vendor_gstin");
            entity.Property(e => e.VendorName).HasColumnName("vendor_name");
            entity.Property(e => e.VendorPhone).HasColumnName("vendor_phone");
            entity.Property(e => e.InvoiceNumber).HasColumnName("invoice_number");
            entity.Property(e => e.InvoiceDate).HasColumnName("invoice_date");
            entity.Property(e => e.TaxableValue).HasColumnName("taxable_value");
            entity.Property(e => e.CgstAmount).HasColumnName("cgst_amount");
            entity.Property(e => e.SgstAmount).HasColumnName("sgst_amount");
            entity.Property(e => e.IgstAmount).HasColumnName("igst_amount");
            entity.Ignore(e => e.TotalTax); // Computed getter
            entity.Property(e => e.TotalAmount).HasColumnName("total_amount");
            entity.Property(e => e.ReconStatus).HasColumnName("recon_status");
            entity.Property(e => e.BlockedItc).HasColumnName("blocked_itc");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            entity.Property(e => e.ModifiedDate).HasColumnName("modified_date");
            entity.Property(e => e.DeletedBy).HasColumnName("deleted_by");
            entity.Property(e => e.IsDeleted).HasColumnName("is_deleted");
            entity.Property(e => e.DeletedAt).HasColumnName("deleted_at");
        });

        // Map Discrepancy
        modelBuilder.Entity<Discrepancy>(entity =>
        {
            entity.ToTable("discrepancies");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.InvoiceId).HasColumnName("invoice_id");
            entity.Property(e => e.ClientId).HasColumnName("client_id");
            entity.Property(e => e.MismatchType).HasColumnName("mismatch_type");
            entity.Property(e => e.BlockedItc).HasColumnName("blocked_itc");
            entity.Property(e => e.Notes).HasColumnName("notes");
            entity.Property(e => e.NoticeStatus).HasColumnName("notice_status");
            entity.Property(e => e.DetectedAt).HasColumnName("detected_at");
        });

        // Map AuditLog
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_logs");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ClientId).HasColumnName("client_id");
            entity.Property(e => e.Action).HasColumnName("action");
            entity.Property(e => e.Details).HasColumnName("details");
            entity.Property(e => e.PerformedBy).HasColumnName("performed_by");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        });

        // Map Review
        modelBuilder.Entity<Review>(entity =>
        {
            entity.ToTable("reviews");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.Author).HasColumnName("author");
            entity.Property(e => e.Firm).HasColumnName("firm");
            entity.Property(e => e.City).HasColumnName("city");
            entity.Property(e => e.Rating).HasColumnName("rating");
            entity.Property(e => e.Comment).HasColumnName("comment");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        });
    }
}
