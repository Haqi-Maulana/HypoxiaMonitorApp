// MauiProgram.cs
using HypoxiaMonitor.Services;
using HypoxiaMonitor.Services.AI;
using HypoxiaMonitor.Services.Mock;
using Microsoft.Extensions.Logging;
using CommunityToolkit.Maui;

namespace HypoxiaMonitor
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkitCamera()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // ── Daftarkan services (Mock untuk development) ──
            builder.Services.AddSingleton<IAuthService, MockAuthService>();
            builder.Services.AddSingleton<IFaceRecognitionService, MockFaceRecognitionService>();
            builder.Services.AddSingleton<IActiveMonitoringService, ActiveMonitoringService>();

            // ── Daftarkan AI Services ──
            builder.Services.AddSingleton<IFuzzyLogicEngine, FuzzyLogicEngine>();
            builder.Services.AddSingleton<IAnnPredictor, AnnPredictor>();
            builder.Services.AddSingleton<INlpCommandEngine, NlpCommandEngine>();

            // ── Daftarkan Pages & ViewModels ──
            builder.Services.AddTransient<ViewModels.LoginViewModel>();
            builder.Services.AddTransient<ViewModels.RegisterViewModel>();
            builder.Services.AddTransient<ViewModels.FaceVerificationViewModel>();
            builder.Services.AddTransient<ViewModels.AdminDashboardViewModel>();
            builder.Services.AddTransient<ViewModels.PatientDashboardViewModel>();
            builder.Services.AddTransient<Views.LoginPage>();
            builder.Services.AddTransient<Views.RegisterPage>();
            builder.Services.AddTransient<Views.FaceVerificationPage>();
            builder.Services.AddTransient<Views.DashboardAdminPage>();
            builder.Services.AddTransient<Views.DashboardPatientPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
