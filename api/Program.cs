using Microsoft.EntityFrameworkCore;
using Npgsql;
using GSTRadar.Api.Data;
using GSTRadar.Api.Domain.Enums;
using GSTRadar.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add PostgreSQL Database Context with mapped PostgreSQL enums
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Host=localhost;Port=5432;Database=gstradar_db;Username=postgres;Password=postgrespassword";

var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
dataSourceBuilder.EnableUnmappedTypes();
dataSourceBuilder.MapEnum<ReconStatus>("public.recon_status_enum");
dataSourceBuilder.MapEnum<ReconStatus>("recon_status_enum");
dataSourceBuilder.MapEnum<NoticeStatus>("public.notice_status_enum");
dataSourceBuilder.MapEnum<NoticeStatus>("notice_status_enum");
dataSourceBuilder.MapEnum<UserRole>("public.user_role_enum");
dataSourceBuilder.MapEnum<UserRole>("user_role_enum");
dataSourceBuilder.MapEnum<PlanTier>("public.plan_tier_enum");
dataSourceBuilder.MapEnum<PlanTier>("plan_tier_enum");
dataSourceBuilder.MapEnum<SubscriptionStatus>("public.sub_status_enum");
dataSourceBuilder.MapEnum<SubscriptionStatus>("sub_status_enum");
var dataSource = dataSourceBuilder.Build();

builder.Services.AddDbContext<GSTRadarDbContext>(options =>
    options.UseNpgsql(dataSource, o =>
    {
        o.MapEnum<ReconStatus>("recon_status_enum");
        o.MapEnum<NoticeStatus>("notice_status_enum");
        o.MapEnum<UserRole>("user_role_enum");
        o.MapEnum<PlanTier>("plan_tier_enum");
        o.MapEnum<SubscriptionStatus>("sub_status_enum");
    }));

// Add Controllers and DI services
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });

builder.Services.AddScoped<IReconEngine, ReconEngine>();
builder.Services.AddScoped<INoticeService, NoticeService>();
builder.Services.AddScoped<IGstr2bParserService, Gstr2bParserService>();
builder.Services.AddScoped<IPurchaseRegisterParserService, PurchaseRegisterParserService>();
builder.Services.AddScoped<IRazorpayPaymentService, RazorpayPaymentService>();
builder.Services.AddSingleton<IPasswordHasherService, PasswordHasherService>();
builder.Services.AddSingleton<IOtpService, OtpService>();
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IEmailService, EmailService>();

// Configure Zero-Cloud Egress JWT Bearer Authentication & Authorization
builder.Services.AddAuthentication("Bearer")
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, JwtAuthenticationHandler>("Bearer", null);
builder.Services.AddAuthorization();

// Enable CORS for universal MulanJS frontend (Web PWA, local dev, Capacitor origins)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowMulanClient", policy =>
    {
        policy.SetIsOriginAllowed(_ => true)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// Add Swagger / OpenAPI documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "GSTRadar AI - Statutory GST Reconciliation & Razorpay Gateway API",
        Version = "v1",
        Description = "Zero-Cloud Egress GST Section 16(2)(aa) Statutory Reconciliation, GSTR-2B Statement Ingestion, and Razorpay Payment Gateway API for Chartered Accountants."
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "GSTRadar AI API v1");
    c.RoutePrefix = "swagger";
});

app.UseCors("AllowMulanClient");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Health check endpoint with database connectivity check
app.MapGet("/health", async (GSTRadarDbContext db) =>
{
    bool dbConnected = false;
    try
    {
        dbConnected = await db.Database.CanConnectAsync();
    }
    catch
    {
        dbConnected = false;
    }

    return Results.Ok(new
    {
        status = dbConnected ? "Healthy" : "Degraded (DB Unreachable)",
        service = "GSTRadar.Api",
        database = dbConnected ? "Connected (PostgreSQL 16)" : "Disconnected",
        timestamp = DateTime.UtcNow,
        standards = "Section 16(2)(aa) CGST Act 2017 & DPDP Act 2023"
    });
});

// Automatic Statutory Schema Migration (Audit & Soft-Delete Columns)
try
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<GSTRadarDbContext>();
    await db.Database.ExecuteSqlRawAsync(@"
        ALTER TABLE invoices ADD COLUMN IF NOT EXISTS modified_date TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP;
        ALTER TABLE invoices ADD COLUMN IF NOT EXISTS deleted_by VARCHAR(100);
        ALTER TABLE invoices ADD COLUMN IF NOT EXISTS is_deleted BOOLEAN DEFAULT FALSE;
        ALTER TABLE invoices ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

        ALTER TABLE clients ADD COLUMN IF NOT EXISTS modified_date TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP;
        ALTER TABLE clients ADD COLUMN IF NOT EXISTS deleted_by VARCHAR(100);
        ALTER TABLE clients ADD COLUMN IF NOT EXISTS is_deleted BOOLEAN DEFAULT FALSE;
        ALTER TABLE clients ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

        ALTER TABLE audit_logs ADD COLUMN IF NOT EXISTS performed_by VARCHAR(100) DEFAULT 'Chartered Accountant';
    ");
}
catch (Exception ex)
{
    Console.WriteLine($"Schema migration note: {ex.Message}");
}

app.Run();
