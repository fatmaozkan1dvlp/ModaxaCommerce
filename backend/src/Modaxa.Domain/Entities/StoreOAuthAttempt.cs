using Modaxa.Domain.Common;
using Modaxa.Domain.Enums;

namespace Modaxa.Domain.Entities;

/// <summary>
/// One OAuth authorization request. Only the SHA-256 hash of the random
/// state token is persisted, never the bearer state token itself.
/// </summary>
public sealed class StoreOAuthAttempt : BaseEntity
{
    public Guid WorkspaceId { get; set; }
    public Guid StoreId { get; set; }
    public Store Store { get; set; } = null!;
    public Guid UserId { get; set; }
    public MarketplaceProvider Provider { get; set; }

    public string StateHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
