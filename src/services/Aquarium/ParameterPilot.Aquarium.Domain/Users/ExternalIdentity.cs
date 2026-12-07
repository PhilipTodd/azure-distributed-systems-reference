using System;
using System.Collections.Generic;
using System.Text;
using ParameterPilot.Aquarium.Domain.Common;

namespace ParameterPilot.Aquarium.Domain.Users;

/// <summary>
/// Represents a validated Entra External ID subject qualified by tenant/issuer and object ID (ADR-009 / ID-15).
/// Email addresses are intentionally excluded to prevent account-linking vulnerabilities.
/// </summary>
public sealed record ExternalIdentity
{
    public string TenantId { get; }
    public string ObjectId { get; set; }

    public ExternalIdentity(string tenantId, string objectId)
    {
        if (string.IsNullOrWhiteSpace(tenantId))
        {
            throw new DomainException("external-identity-invalid", "Tenant ID (tid) is required.");
        }

        if(string.IsNullOrWhiteSpace(objectId))
        {
            throw new DomainException("external-identity-invalid", "Object ID (oid) is required.");
        }

        TenantId = tenantId.Trim();
        ObjectId = objectId.Trim();
    }

}
