// RegisterPage.xaml.cs
namespace HypoxiaMonitor.Views
{
    public partial class RegisterPage : ContentPage
    {
        public RegisterPage(ViewModels.RegisterViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            System.Diagnostics.Debug.WriteLine("[RegisterPage] OnDisappearing");
        }
    }
}
