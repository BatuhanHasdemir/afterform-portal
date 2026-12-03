using Microsoft.AspNetCore.Identity;

namespace Afterform.Web.Data;

public sealed class PortalUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public string DisplayNameSearch { get; set; } = "";
    public long CredentialVersion { get; set; } = 1;
    public DateTime CreatedAt { get; set; }
}

public sealed class DemoSubmission
{
    public string Id { get; set; } = Guid.NewGuid().ToString("D");
    public string OwnerId { get; set; } = "";
    public string Title { get; set; } = "";
    public string TitleSearch { get; set; } = "";
    public byte[] TitleSortKey { get; set; } = [];
    public string Genre { get; set; } = "";
    public string Note { get; set; } = "";
    public string Status { get; set; } = "pending";
    public string? StatusNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string StorageKey { get; set; } = Guid.NewGuid().ToString("D");
    public string OriginalName { get; set; } = "";
    public long SizeBytes { get; set; }
    public string ContentType { get; set; } = "audio/mpeg";
    public byte[] Sha256 { get; set; } = [];
    public long Revision { get; set; } = 1;
}

public sealed class RecoveryToken
{
    public byte[] TokenDigest { get; set; } = [];
    public string UserId { get; set; } = "";
    public long CredentialVersion { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? ConsumedAt { get; set; }
}

public sealed class ActiveSession
{
    public byte[] SessionKeyDigest { get; set; } = [];
    public string UserId { get; set; } = "";
    public long CredentialVersion { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    public DateTime IdleExpiresAt { get; set; }
    public DateTime AbsoluteExpiresAt { get; set; }
}
