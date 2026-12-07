namespace ApplyTrack.Domain.Enums;

/// <summary>
/// Where an application stands. Stored as a string in the database so the data
/// stays readable when you open the SQLite file.
/// </summary>
public enum ApplicationStatus
{
    Applied,
    Screening,
    Interview,
    Offer,
    Rejected,
    Withdrawn
}
