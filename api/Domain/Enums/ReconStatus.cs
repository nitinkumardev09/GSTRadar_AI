using NpgsqlTypes;

namespace GSTRadar.Api.Domain.Enums;

public enum ReconStatus
{
    [PgName("MATCHED")]
    MATCHED,

    [PgName("NOT_IN_2B")]
    NOT_IN_2B,

    [PgName("RATE_MISMATCH")]
    RATE_MISMATCH,

    [PgName("VALUE_VARIANCE")]
    VALUE_VARIANCE
}

public enum NoticeStatus
{
    [PgName("PENDING")]
    PENDING,

    [PgName("SENT")]
    SENT,

    [PgName("RESOLVED")]
    RESOLVED
}

public enum UserRole
{
    [PgName("PARTNER")]
    PARTNER,

    [PgName("ARTICLE_ASSISTANT")]
    ARTICLE_ASSISTANT,

    [PgName("ADMIN")]
    ADMIN
}

public enum PlanTier
{
    [PgName("STARTER")]
    STARTER,

    [PgName("FIRM_PRO")]
    FIRM_PRO,

    [PgName("ENTERPRISE")]
    ENTERPRISE
}

public enum SubscriptionStatus
{
    [PgName("ACTIVE")]
    ACTIVE,

    [PgName("EXPIRED")]
    EXPIRED,

    [PgName("PAST_DUE")]
    PAST_DUE,

    [PgName("CANCELLED")]
    CANCELLED
}
