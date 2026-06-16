// LoginPage.xaml.cs
namespace HypoxiaMonitor.Views
{
    public partial class LoginPage : ContentPage
    {
        public LoginPage(ViewModels.LoginViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }



        protected override void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is ViewModels.LoginViewModel vm)
            {
                vm.Password = string.Empty;
                vm.StatusMessage = string.Empty;
                vm.HasError = false;
            }
        }
    }
}
