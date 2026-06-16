using Microsoft.Maui.Controls;

namespace HypoxiaMonitor.Views;

public partial class FaceVerificationPage : ContentPage
{
    public FaceVerificationPage(ViewModels.FaceVerificationViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Memulai kamera jika belum di-start, namun dalam arsitektur ini
        // kamera dihidupkan melalui command 'StartVerificationCommand' yang dipanggil manual.
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        // Berhenti merekam jika pengguna pindah ke halaman lain
        var vm = (ViewModels.FaceVerificationViewModel)BindingContext;
        // Hanya hentikan kamera, jangan logout
        vm.StopCameraCommand?.Execute(null);

        // Paksa mematikan instance kamera dari OS
        VerificationCameraView.Handler?.DisconnectHandler();
    }
}
