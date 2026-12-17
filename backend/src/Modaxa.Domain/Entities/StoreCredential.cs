using Modaxa.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Modaxa.Domain.Entities
{
    public class StoreCredential : BaseEntity
    {
        public Guid WorkspaceId { get; set; }

        public Guid StoreId { get; set; }

        public Store Store { get; set; } = null!;

        public string EncryptedAccessToken { get; set; }
            = string.Empty;

        public string? EncryptedRefreshToken { get; set; }

        public DateTimeOffset? AccessTokenExpiresAt { get; set; }

        public DateTimeOffset? RefreshTokenExpiresAt { get; set; }

        public string? Scope { get; set; }

        public string TokenType { get; set; } = "Bearer";

        public DateTimeOffset? LastRefreshedAt { get; set; }

        public byte[] RowVersion { get; set; }
            = Array.Empty<byte>();
    }
}
