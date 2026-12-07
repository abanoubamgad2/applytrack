using System.ComponentModel.DataAnnotations;
using ApplyTrack.Domain.Entities;
using ApplyTrack.Domain.Enums;

namespace ApplyTrack.Api.Contracts;

public sealed class InterviewRequest
{
    [Required]
    public DateTimeOffset? ScheduledAt { get; set; }

    public InterviewType Type { get; set; } = InterviewType.Video;

    [MaxLength(4000)]
    public string? Notes { get; set; }
}

public sealed record InterviewResponse(
    Guid Id,
    Guid ApplicationId,
    DateTimeOffset ScheduledAt,
    InterviewType Type,
    string? Notes,
    DateTimeOffset CreatedAtUtc)
{
    public static InterviewResponse From(Interview interview) => new(
        interview.Id,
        interview.JobApplicationId,
        interview.ScheduledAt,
        interview.Type,
        interview.Notes,
        interview.CreatedAtUtc);
}
