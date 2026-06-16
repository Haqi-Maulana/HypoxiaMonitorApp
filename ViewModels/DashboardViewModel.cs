using System.Threading.Tasks;
using HypoxiaMonitor.Services;
using Microsoft.Maui.Controls;

namespace HypoxiaMonitor.ViewModels;

public class DashboardViewModel : BaseViewModel
{
    public AsyncRelayCommand LogoutCommand { get; }

    public DashboardViewModel()
    {
        LogoutCommand = new AsyncRelayCommand(ExecuteLogoutAsync);
    }

    private async Task ExecuteLogoutAsync()
    {
        // Kembali ke LoginPage
        await Shell.Current.GoToAsync("//LoginPage");
    }
}
