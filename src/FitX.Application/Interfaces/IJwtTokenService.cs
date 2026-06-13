using FitX.Domain.Entities;

namespace FitX.Application.Interfaces;

public interface IJwtTokenService
{
    (string token, DateTime expiresAt) CreateAccessToken(Users user, string roleName, long? coachId, long? traineeId);
    string CreateRefreshToken();
}
