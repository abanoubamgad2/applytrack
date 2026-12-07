using ApplyTrack.Api.Contracts;
using ApplyTrack.Api.Extensions;
using ApplyTrack.Domain.Entities;
using ApplyTrack.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApplyTrack.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/applications/{applicationId:guid}/interviews")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
public sealed class InterviewsController(AppDbContext db, TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<InterviewResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<InterviewResponse>>> List(Guid applicationId, CancellationToken cancellationToken)
    {
        if (!await OwnsApplicationAsync(applicationId, cancellationToken))
        {
            return ApplicationNotFound();
        }

        var interviews = await db.Interviews
            .AsNoTracking()
            .Where(interview => interview.JobApplicationId == applicationId)
            .OrderBy(interview => interview.ScheduledAt)
            .Select(interview => new InterviewResponse(
                interview.Id,
                interview.JobApplicationId,
                interview.ScheduledAt,
                interview.Type,
                interview.Notes,
                interview.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(interviews);
    }

    [HttpGet("{interviewId:guid}")]
    [ProducesResponseType(typeof(InterviewResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<InterviewResponse>> GetById(Guid applicationId, Guid interviewId, CancellationToken cancellationToken)
    {
        var interview = await FindAsync(applicationId, interviewId, cancellationToken);
        return interview is null ? InterviewNotFound() : Ok(InterviewResponse.From(interview));
    }

    [HttpPost]
    [ProducesResponseType(typeof(InterviewResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<InterviewResponse>> Create(Guid applicationId, InterviewRequest request, CancellationToken cancellationToken)
    {
        if (!await OwnsApplicationAsync(applicationId, cancellationToken))
        {
            return ApplicationNotFound();
        }

        var interview = new Interview
        {
            JobApplicationId = applicationId,
            ScheduledAt = request.ScheduledAt!.Value,
            Type = request.Type,
            Notes = Clean(request.Notes),
            CreatedAtUtc = timeProvider.GetUtcNow()
        };

        db.Interviews.Add(interview);
        await db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { applicationId, interviewId = interview.Id },
            InterviewResponse.From(interview));
    }

    [HttpPut("{interviewId:guid}")]
    [ProducesResponseType(typeof(InterviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<InterviewResponse>> Update(
        Guid applicationId,
        Guid interviewId,
        InterviewRequest request,
        CancellationToken cancellationToken)
    {
        var interview = await FindAsync(applicationId, interviewId, cancellationToken);
        if (interview is null)
        {
            return InterviewNotFound();
        }

        interview.ScheduledAt = request.ScheduledAt!.Value;
        interview.Type = request.Type;
        interview.Notes = Clean(request.Notes);

        await db.SaveChangesAsync(cancellationToken);

        return Ok(InterviewResponse.From(interview));
    }

    [HttpDelete("{interviewId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid applicationId, Guid interviewId, CancellationToken cancellationToken)
    {
        var interview = await FindAsync(applicationId, interviewId, cancellationToken);
        if (interview is null)
        {
            return InterviewNotFound();
        }

        db.Interviews.Remove(interview);
        await db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private Task<bool> OwnsApplicationAsync(Guid applicationId, CancellationToken cancellationToken) =>
        db.JobApplications.AnyAsync(
            application => application.Id == applicationId && application.UserId == User.GetUserId(),
            cancellationToken);

    /// <summary>Loads the interview only when it hangs off an application the caller owns.</summary>
    private Task<Interview?> FindAsync(Guid applicationId, Guid interviewId, CancellationToken cancellationToken) =>
        db.Interviews.FirstOrDefaultAsync(
            interview => interview.Id == interviewId
                && interview.JobApplicationId == applicationId
                && interview.JobApplication!.UserId == User.GetUserId(),
            cancellationToken);

    private ObjectResult ApplicationNotFound() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Application not found",
        detail: "No application with this id belongs to you.");

    private ObjectResult InterviewNotFound() => Problem(
        statusCode: StatusCodes.Status404NotFound,
        title: "Interview not found",
        detail: "No interview with this id belongs to that application.");

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
