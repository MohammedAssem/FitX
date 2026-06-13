namespace FitX.Application.Interfaces;

public interface ICurrentUserService
{
    long? UserId { get; }
    long? GymId { get; }
    long? CoachId { get; }
    long? TraineeId { get; }
    string? Role { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string role);
}
