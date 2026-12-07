using ApplyTrack.Domain.Entities;

namespace ApplyTrack.Domain.Security;

public interface IJwtTokenGenerator
{
    (string Token, DateTimeOffset ExpiresAtUtc) CreateToken(User user);
}
