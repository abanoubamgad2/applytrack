namespace ApplyTrack.Domain.Entities;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Always stored lower-case and trimmed.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>PBKDF2 hash in the form iterations.salt.hash. Never the plain password.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public List<JobApplication> Applications { get; set; } = new();
}
