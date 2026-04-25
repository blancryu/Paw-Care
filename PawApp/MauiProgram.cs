using Microsoft.Extensions.Logging;
using PawApp.Pages;
using PawApp.Services;
using PawApp.Shared.Interfaces;
using Plugin.LocalNotification;

namespace PawApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseLocalNotification()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // Shared context for Firebase auth token
            builder.Services.AddSingleton<FirebaseContext>();

            // Services
            builder.Services.AddSingleton<IAuthService, AuthService>();
            builder.Services.AddSingleton<IPetService, PetService>();
            builder.Services.AddSingleton<IBookingService, BookingService>();
            builder.Services.AddSingleton<PawApp.Services.INotificationService, NotificationService>();
            builder.Services.AddSingleton<IEmailService, EmailService>();
            builder.Services.AddSingleton<IOtpService, OtpService>();
            builder.Services.AddSingleton<OnboardingService>();

            // Pages
            builder.Services.AddTransient<SplashPage>();
            builder.Services.AddTransient<OpeningPage>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<RegisterPage>();
            builder.Services.AddTransient<DashboardPage>();
            builder.Services.AddTransient<AddPetPage>();
            builder.Services.AddTransient<MyPetsPage>();
            builder.Services.AddTransient<BookStayPage>();
            builder.Services.AddTransient<BookingStatusPage>();
            builder.Services.AddTransient<AdminDashboardPage>();
            builder.Services.AddTransient<PendingRequestsPage>();
            builder.Services.AddTransient<OngoingStaysPage>();
            builder.Services.AddTransient<CompletedStaysPage>();
            builder.Services.AddTransient<PetsInStorePage>();
            builder.Services.AddTransient<PetDetailsPage>();
            builder.Services.AddTransient<ProfilePage>();
            builder.Services.AddTransient<AboutAppPage>();
            builder.Services.AddTransient<ForgotPasswordPage>();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
