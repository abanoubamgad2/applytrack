using System.ComponentModel.DataAnnotations;
using ApplyTrack.Domain.Entities;
using ApplyTrack.Domain.Enums;

namespace ApplyTrack.Api.Contracts;

public sealed class ApplicationRequest
{
    [Required]
    [MaxLength(200)]
    public string Company { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string RoleTitle { get; set; } = string.Empty;

    [Url]
    [MaxLength(1000)]
    public string? JobLink { get; set; }

    [MaxLength(100)]
    public string? Source { get; set; }

    public ApplicationStatus Status { get; set; } = ApplicationStatus.Applied;

    /// <summary>Defaults to today when omitted.</summary>
    public DateOnly? AppliedDate { get; set; }

    [MaxLength(4000)]
    public string? Notes { get; set; }
}

public sealed record ApplicationResponse(
    Guid Id,
    string Company,
    string RoleTitle,
    string? JobLink,
    string? Source,
    ApplicationStatus Status,
    DateOnly AppliedDate,
    string? Notes,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc)
{
    public static ApplicationResponse From(JobApplication application) => new(
        application.Id,
        application.Company,
        application.RoleTitle,
        application.JobLink,
        application.Source,
        application.Status,
        application.AppliedDate,
        application.Notes,
        application.CreatedAtUtc,
        application.UpdatedAtUtc);
}

public sealed record ApplicationStatsResponse(int Total, IReadOnlyDictionary<string, int> ByStatus);
