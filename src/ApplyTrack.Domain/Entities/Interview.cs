using ApplyTrack.Domain.Enums;

namespace ApplyTrack.Domain.Entities;

public class Interview
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid JobApplicationId { get; set; }

    public JobApplication? JobApplication { get; set; }

    public DateTimeOffset ScheduledAt { get; set; }

    public InterviewType Type { get; set; } = InterviewType.Video;

    public string? Notes { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
