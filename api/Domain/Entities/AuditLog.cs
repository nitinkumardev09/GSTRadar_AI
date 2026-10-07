namespace GSTRadar.Api.Domain.Entities;

public class AuditLog
{
    public long Id { get; set; }
    public Guid? ClientId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string PerformedBy { get; set; } = "Chartered Accountant";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
