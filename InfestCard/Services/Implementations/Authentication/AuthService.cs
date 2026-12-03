#if ANDROID
using Android;
using Android.App;
using Android.Content;
using Android.Gms.Auth.Api;
using Android.Gms.Auth.Api.SignIn;
using Android.Gms.Common;
using Android.OS;
using Android.Util;
using InfestCard.Services.Interfaces.Authentication;
using Java.Util.Concurrent;

namespace InfestCard.Services.Implementations.Authentication;

/// <summary>
/// Authentication service that uses Google Sign-In on Android.
/// </summary>
public sealed class AuthService : IAuthService, IDisposable
{
    private const string Tag = "AuthService";
    private const int RequestCodeGoogleSignIn = 1001;

    // Google OAuth configuration
    private const string GoogleClientId = "687164893483-50fhhh8sc5rt9n5rh9i45g21rgnlj9n3.apps.googleusercontent.com";

    private GoogleSignInClient? _googleSignInClient;
    private TaskCompletionSource<(bool Success, string? UserId, string? Error)>? _loginTcs;
    private string? _userId;
    private string? _accessToken;

    public async Task<(bool Success, string? UserId, string? Error)> LoginWithGoogleAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var activity = GetCurrentActivity();
            if (activity == null)
            {
                return (false, null, "No se encontró la actividad actual");
            }

            // Set this instance on MainActivity so it can handle the result
            MainActivity.SetAuthService(this);

            // Configure Google Sign-In options
            var gso = new GoogleSignInOptions.Builder(GoogleSignInOptions.DefaultSignIn)
                .RequestIdToken(GoogleClientId)
                .RequestEmail()
                .Build();

            _googleSignInClient = GoogleSignIn.GetClient(activity, gso);

            // Create a TaskCompletionSource to wait for the result
            _loginTcs = new TaskCompletionSource<(bool, string?, string?)>();

            // Start the sign-in intent
            var signInIntent = _googleSignInClient.SignInIntent;
            activity.StartActivityForResult(signInIntent, RequestCodeGoogleSignIn);

            // Wait for the result with cancellation support
            var resultTask = _loginTcs.Task;

            // Register cancellation
            using (cancellationToken.Register(() => _loginTcs?.TrySetCanceled()))
            {
                return await resultTask;
            }
        }
        catch (Exception ex)
        {
            Log.Error(Tag, $"Login error: {ex}");
            return (false, null, ex.Message);
        }
    }

    public void Logout()
    {
        _userId = null;
        _accessToken = null;

        var activity = GetCurrentActivity();
        if (activity != null && _googleSignInClient != null)
        {
            _googleSignInClient.SignOut();
        }
    }

    /// <summary>
    /// Called from MainActivity to handle the result of the Google Sign-In intent.
    /// </summary>
    public void HandleGoogleSignInResult(int resultCode, Intent? data)
    {
        if (_loginTcs == null) return;

        try
        {
            var task = GoogleSignIn.GetSignedInAccountFromIntent(data);
            if (task.IsSuccessful)
            {
                var account = task.Result as GoogleSignInAccount;
                if (account != null)
                {
                    _userId = account.Id;
                    _accessToken = account.IdToken;

                    _loginTcs.TrySetResult((true, _userId, null));
                    return;
                }
            }

            var exception = task.Exception;
            var errorMsg = exception?.Message ?? "Error desconocido en Google Sign-In";
            _loginTcs.TrySetResult((false, null, errorMsg));
        }
        catch (Exception ex)
        {
            _loginTcs.TrySetResult((false, null, ex.Message));
        }
    }

    private static Activity? GetCurrentActivity()
    {
        return Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
    }

    public void Dispose()
    {
        _googleSignInClient?.Dispose();
        _googleSignInClient = null;
        _loginTcs = null;
    }
}
#else
using InfestCard.Services.Interfaces.Authentication;

namespace InfestCard.Services.Implementations.Authentication;

public sealed class AuthService : IAuthService
{
    public async Task<(bool Success, string? UserId, string? Error)> LoginWithGoogleAsync(
        CancellationToken cancellationToken = default)
    {
        return await Task.FromResult<(bool, string?, string?)>((false, null, "Solo disponible en Android"));
    }

    public void Logout()
    {
    }
}
#endif
