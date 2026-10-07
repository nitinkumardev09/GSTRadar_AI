namespace GSTRadar.Api.Domain.Entities;

public class Client
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? FirmId { get; set; }
    public string TradeName { get; set; } = string.Empty;
    public string LegalName { get; set; } = string.Empty;
    public string Gstin { get; set; } = string.Empty;
    public string Pan => Gstin.Length >= 12 ? Gstin.Substring(2, 10) : string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;
    public string? DeletedBy { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
}
