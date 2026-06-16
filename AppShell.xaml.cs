// AppShell.xaml.cs
using HypoxiaMonitor.Views;
using Microsoft.Maui.Controls;

namespace HypoxiaMonitor
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            Routing.RegisterRoute(nameof(DashboardAdminPage), typeof(DashboardAdminPage));
            Routing.RegisterRoute(nameof(DashboardPatientPage), typeof(DashboardPatientPage));
            Routing.RegisterRoute(nameof(RegisterPage), typeof(RegisterPage));
            Routing.RegisterRoute(nameof(FaceVerificationPage), typeof(FaceVerificationPage));
        }
    }
}