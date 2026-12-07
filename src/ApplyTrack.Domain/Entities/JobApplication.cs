using ApplyTrack.Domain.Enums;

namespace ApplyTrack.Domain.Entities;

public class JobApplication
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Owner. Every query is scoped by this value.</summary>
    public Guid UserId { get; set; }

    public User? User { get; set; }

    public string Company { get; set; } = string.Empty;

    public string RoleTitle { get; set; } = string.Empty;

    public string? JobLink { get; set; }

    /// <summary>Where the opening was found, e.g. LinkedIn, Wuzzuf, a referral.</summary>
    public string? Source { get; set; }

    public ApplicationStatus Status { get; set; } = ApplicationStatus.Applied;

    public DateOnly AppliedDate { get; set; }

    public string? Notes { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public List<Interview> Interviews { get; set; } = new();
}
