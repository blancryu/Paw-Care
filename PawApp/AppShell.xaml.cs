using PawApp.Pages;

namespace PawApp
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Register routes for pages that are NOT main tabs (to push them onto the stack)
            Routing.RegisterRoute(nameof(SplashPage), typeof(SplashPage));
            Routing.RegisterRoute(nameof(OpeningPage), typeof(OpeningPage));
            Routing.RegisterRoute(nameof(RegisterPage), typeof(RegisterPage));
            Routing.RegisterRoute(nameof(AddPetPage), typeof(AddPetPage));
            Routing.RegisterRoute(nameof(BookStayPage), typeof(BookStayPage));
            Routing.RegisterRoute(nameof(CompletedStaysPage), typeof(CompletedStaysPage));
            Routing.RegisterRoute(nameof(PetDetailsPage), typeof(PetDetailsPage));
            Routing.RegisterRoute(nameof(ProfilePage), typeof(ProfilePage));
            Routing.RegisterRoute(nameof(AboutAppPage), typeof(AboutAppPage));
            Routing.RegisterRoute(nameof(ForgotPasswordPage), typeof(ForgotPasswordPage));
        }
    }
}
