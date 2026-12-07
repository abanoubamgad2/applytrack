using ApplyTrack.Api.Contracts;
using ApplyTrack.Api.Extensions;
using ApplyTrack.Domain.Entities;
using ApplyTrack.Domain.Enums;
using ApplyTrack.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApplyTrack.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/applications")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class ApplicationsController(AppDbContext db, TimeProvider timeProvider) : ControllerBase
{
    /// <summary>List the signed-in user's applications, newest first, with optional filters and paging.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ApplicationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ApplicationResponse>>> List(
        [FromQuery] ApplicationStatus? status,
        [FromQuery(Name = "from")] DateOnly? fromDate,
        [FromQuery(Name = "to")] DateOnly? toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = OwnedApplications(User.GetUserId());

        if (status is not null)
        {
            query = query.Where(application => application.Status == status);
        }

        if (fromDate is not null)
        {
            query = query.Where(application => application.AppliedDate >= fromDate);
        }

        if (toDate is not null)
        {
            query = query.Where(application => application.AppliedDate <= toDate);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(application => application.AppliedDate)
            .ThenByDescending(application => application.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(application => new ApplicationResponse(
                application.Id,
                application.Company,
                application.RoleTitle,
                application.JobLink,
                application.Source,
                application.Status,
                application.AppliedDate,
                application.Notes,
                application.CreatedAtUtc,
                application.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<ApplicationResponse>(items, page, pageSize, totalCount));
    }

    /// <summary>How many applications sit in each status. Every status is present, zeros included.</summary>
    [HttpGet("stats")]
    [ProducesResponseType(typeof(ApplicationStatsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApplicationStatsResponse>> Stats(CancellationToken cancellationToken)
    {
        var counts = await OwnedApplications(User.GetUserId())
            .GroupBy(application => application.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        var byStatus = Enum.GetValues<ApplicationStatus>()
            .ToDictionary(
                status => status.ToString(),
                status => counts.FirstOrDefault(count => count.Status == status)?.Count ?? 0);

        return Ok(new ApplicationStatsResponse(counts.Sum(count => count.Count), byStatus));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApplicationResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var application = await OwnedApplications(User.GetUserId())
            .FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        return application is null ? ApplicationNotFound() : Ok(ApplicationResponse.From(application));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ApplicationResponse>> Create(ApplicationRequest request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var application = new JobApplication
        {
            UserId = User.GetUserId(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        Apply(request, application, now);

        db.JobApplications.Add(application);
        await db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = application.Id }, ApplicationResponse.From(application));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApplicationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApplicationResponse>> Update(Guid id, ApplicationRequest request, CancellationToken cancellationToken)
    {
        var application = await OwnedApplications(User.GetUserId())
            .FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        if (application is null)
        {
            return ApplicationNotFound();
        }

        Apply(request, application, timeProvider.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);

        return Ok(ApplicationResponse.From(application));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var application = await OwnedApplications(User.GetUserId())
            .FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        if (application is null)
        {
            return ApplicationNotFound();
        }

        db.JobApplications.Remove(application);
        await db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    /// <summary>Every read and write starts here, so one user's data is never reachable by another.</summary>
    private IQueryable<JobApplication> OwnedApplications(Guid userId) =>
        db.JobApplications.Where(application => application.UserId == userId);

    private ObjectResult ApplicationNotFound() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Application not found",
        detail: "No application with this id belongs to you.");

    private static void Apply(ApplicationRequest request, JobApplication application, DateTimeOffset now)
    {
        application.Company = request.Company.Trim();
        application.RoleTitle = request.RoleTitle.Trim();
        application.JobLink = Clean(request.JobLink);
        application.Source = Clean(request.Source);
        application.Status = request.Status;
        application.AppliedDate = request.AppliedDate ?? DateOnly.FromDateTime(now.UtcDateTime);
        application.Notes = Clean(request.Notes);
        application.UpdatedAtUtc = now;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
