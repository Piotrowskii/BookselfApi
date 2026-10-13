namespace Bookself.Services.Interfaces;

public interface IAchievementService
{
    Task EvaluateAsync(string memberId);
}