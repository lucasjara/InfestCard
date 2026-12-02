using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using InfestCard.Services.Implementations.Authentication;

namespace InfestCard
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        // Store reference to AuthService for handling Google Sign-In result
        private static AuthService? _authService;

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
        }

        protected override void OnResume()
        {
            base.OnResume();
        }

        protected override void OnPause()
        {
            base.OnPause();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
        }

        protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
        {
            base.OnActivityResult(requestCode, resultCode, data);

            // Handle Google Sign-In result
            if (requestCode == 1001 && _authService != null)
            {
                _authService.HandleGoogleSignInResult((int)resultCode, data);
            }
        }

        /// <summary>
        /// Set the AuthService instance to handle Google Sign-In results.
        /// Called from the AuthService before starting the sign-in flow.
        /// </summary>
        public static void SetAuthService(AuthService? authService)
        {
            _authService = authService;
        }
    }
}