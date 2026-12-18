namespace BizPilotAI.Domain.Common;

public interface IEntity
{
    Guid Id { get; set; }
}

public interface ITenantEntity : IEntity
{
    Guid TenantId { get; set; }
}

public abstract class BaseEntity : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public abstract class TenantEntity : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
}
