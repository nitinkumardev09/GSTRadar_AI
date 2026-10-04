using GSTRadar.Api.Domain.Enums;

namespace GSTRadar.Api.Domain.Entities;

public class Discrepancy
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid InvoiceId { get; set; }
    public Guid ClientId { get; set; }
    public ReconStatus MismatchType { get; set; }
    public decimal BlockedItc { get; set; }
    public string Notes { get; set; } = string.Empty;
    public NoticeStatus NoticeStatus { get; set; } = NoticeStatus.PENDING;
    public DateTime DetectedAt { get; set; } = DateTime.UtcNow;
}
