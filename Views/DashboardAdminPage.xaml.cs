namespace HypoxiaMonitor.Views;

public partial class DashboardAdminPage : ContentPage
{
    public DashboardAdminPage(ViewModels.AdminDashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
