namespace InfestCard.Services.Interfaces.Authentication;

public interface IAuthService
{
    Task<(bool Success, string? UserId, string? Error)> LoginWithGoogleAsync(
        CancellationToken cancellationToken = default);
    void Logout();
}