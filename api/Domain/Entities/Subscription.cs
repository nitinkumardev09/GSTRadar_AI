using GSTRadar.Api.Domain.Enums;

namespace GSTRadar.Api.Domain.Entities;

public class Subscription
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FirmId { get; set; }
    public PlanTier PlanTier { get; set; } = PlanTier.FIRM_PRO;
    public string BillingCycle { get; set; } = "MONTHLY";
    public decimal Price { get; set; } = 2999.00m;
    public int ScansQuota { get; set; } = 2500;
    public int ScansUsed { get; set; } = 0;
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.ACTIVE;
    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public DateTime RenewalDate { get; set; } = DateTime.UtcNow.AddDays(30);
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
