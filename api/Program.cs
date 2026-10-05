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
builder.Services.AddScoped<IWhatsAppService, WhatsAppService>();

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

var app = builder.Build();

app.UseCors("AllowMulanClient");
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

app.Run();
