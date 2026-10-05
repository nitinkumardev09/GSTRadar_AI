namespace GSTRadar.Api.Domain.Entities;

public class Firm
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FirmName { get; set; } = string.Empty;
    public string Frn { get; set; } = string.Empty; // ICAI Firm Registration Number (e.g. 014529N)
    public string City { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
