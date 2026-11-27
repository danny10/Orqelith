using System;
using OrqelithCommon.Security;
namespace OrqelithClientes.Tests;

public sealed class TenantTestScope : ITenantScope
{
    public static readonly TenantTestScope Default = new(new Guid("11111111-2222-4333-8444-555555555555"));
    public TenantTestScope(Guid organizationId, bool isGlobal = false)
    {
        OrganizationId = organizationId;
        IsGlobal = isGlobal;
    }
    public Guid? OrganizationId
    {
        get;
    }
    public Guid? ActorId => new Guid("aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee");
    public bool IsGlobal
    {
        get;
    }
    public Guid RequireOrganization() => OrganizationId ?? throw new InvalidOperationException("Tenant requerido.");
}
