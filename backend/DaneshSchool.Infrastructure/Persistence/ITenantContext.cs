namespace DaneshSchool.Infrastructure.Persistence;

public interface ITenantContext
{
    int TenantId { get; }
    void SetTenantId(int tenantId);
}

public sealed class ScopedTenantContext : ITenantContext
{
    public int TenantId { get; private set; } = 1;
    public void SetTenantId(int tenantId)
    {
        if (tenantId <= 0) throw new ArgumentOutOfRangeException(nameof(tenantId));
        TenantId = tenantId;
    }
}
