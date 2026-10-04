using GSTRadar.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add Controllers and DI services
builder.Services.AddControllers();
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

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new
{
    status = "Healthy",
    service = "GSTRadar.Api",
    timestamp = DateTime.UtcNow,
    standards = "Section 16(2)(aa) CGST Act 2017"
}));

app.Run();
