// =============================================================================
// HypoxiaMonitor - LoginViewModel.cs
// ViewModel: Logika bisnis untuk halaman Login
// Arsitektur: MVVM (Model-View-ViewModel)
// =============================================================================

using HypoxiaMonitor.Models;
using HypoxiaMonitor.Services;
using HypoxiaMonitor.Services.Mock;
using HypoxiaMonitor.Views; // Tambahkan ini agar RegisterPage dapat dikenali oleh nameof()

namespace HypoxiaMonitor.ViewModels
{
    /// <summary>
    /// ViewModel untuk LoginPage.
    /// Menangani dua metode autentikasi:
    ///   1. Email + Password (tradisional)
    ///   2. Face Recognition (biometrik)
    ///
    /// State management dilakukan via properti yang di-bind ke UI,
    /// sehingga View tidak perlu mengandung logika apapun (separation of concerns).
    /// </summary>
    public class LoginViewModel : BaseViewModel
    {
        // =========================================================================
        // DEPENDENCIES (via Constructor Injection)
        // =========================================================================
        private readonly IAuthService _authService;

        // =========================================================================
        // BACKING FIELDS
        // =========================================================================
        private string _email = string.Empty;
        private string _password = string.Empty;
        private bool _isPasswordVisible = false;
        private string _statusMessage = string.Empty;
        private bool _hasError = false;

        // =========================================================================
        // KONSTRUKTOR
        // =========================================================================
        public LoginViewModel(IAuthService authService)
        {
            _authService = authService;

            Title = "Hypoxia Monitor";

            // Inisialisasi Commands
            LoginCommand = new AsyncRelayCommand(ExecuteLoginAsync, CanExecuteLogin);
            TogglePasswordVisibilityCommand = new RelayCommand(ExecuteTogglePasswordVisibility);
            NavigateToRegisterCommand = new AsyncRelayCommand(ExecuteNavigateToRegisterAsync);
        }

        // =========================================================================
        // PROPERTI YANG DI-BIND KE VIEW
        // =========================================================================

        /// <summary>Email pengguna, terhubung ke Entry di XAML.</summary>
        public string Email
        {
            get => _email;
            set
            {
                if (SetProperty(ref _email, value))
                    (LoginCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }

        /// <summary>Password pengguna, terhubung ke Entry IsPassword di XAML.</summary>
        public string Password
        {
            get => _password;
            set
            {
                if (SetProperty(ref _password, value))
                    (LoginCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }

        /// <summary>Mengontrol visibilitas teks password (toggle show/hide).</summary>
        public bool IsPasswordVisible
        {
            get => _isPasswordVisible;
            set => SetProperty(ref _isPasswordVisible, value);
        }

        /// <summary>Pesan status yang ditampilkan di bawah form (error atau info).</summary>
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        /// <summary>True jika StatusMessage adalah pesan error (ubah warna teks ke merah).</summary>
        public bool HasError
        {
            get => _hasError;
            set => SetProperty(ref _hasError, value);
        }

        // =========================================================================
        // PROPERTI KOMPUTASI (Computed Properties) - tidak ada backing field
        // =========================================================================

        // =========================================================================
        // COMMANDS
        // =========================================================================
        public AsyncRelayCommand LoginCommand { get; }
        public RelayCommand TogglePasswordVisibilityCommand { get; }
        public AsyncRelayCommand NavigateToRegisterCommand { get; }

        // =========================================================================
        // PRIVATE METHODS (Logika Bisnis)
        // =========================================================================

        /// <summary>
        /// Predikat untuk mengaktifkan/menonaktifkan tombol Login.
        /// Tombol hanya aktif jika email dan password terisi dan tidak ada proses berjalan.
        /// </summary>
        private bool CanExecuteLogin()
        {
            return !IsBusy &&
                   !string.IsNullOrWhiteSpace(Email) &&
                   !string.IsNullOrWhiteSpace(Password) &&
                   Email.Contains('@'); // Validasi format email sederhana
        }

        /// <summary>
        /// Eksekusi login dengan email dan password.
        /// Memanggil AuthService dan menangani hasil serta navigasi.
        /// </summary>
        private async Task ExecuteLoginAsync()
        {
            try
            {
                IsBusy = true;
                HasError = false;
                StatusMessage = "Mengautentikasi...";

                var result = await _authService.LoginWithEmailPasswordAsync(Email, Password);

                if (result.IsSuccess)
                {
                    StatusMessage = result.Message;

                    // =====================================================================
                    // [TITIK NAVIGASI PASCA LOGIN]
                    // Arahkan pengguna ke halaman yang sesuai berdasarkan Role:
                    //   - UserRole.Admin -> DashboardAdminPage (kelola pasien, lihat semua data sensor)
                    //   - UserRole.User  -> DashboardPatientPage (lihat data SpO2 & HR diri sendiri)
                    //
                    // await Shell.Current.GoToAsync(result.User!.Role == UserRole.Admin
                    //     ? "//DashboardAdmin"
                    //     : "//DashboardPatient");
                    // =====================================================================

                    await Shell.Current.DisplayAlert("✅ Login Berhasil",
                        $"{result.Message}\n\nRole: {result.User!.Role}", "Lanjutkan");

                    // Navigasi ke halaman Verifikasi Wajah (2-Step Verification)
                    await Shell.Current.GoToAsync(nameof(FaceVerificationPage));
                }
                else
                {
                    HasError = true;
                    StatusMessage = result.Message;
                }
            }
            catch (Exception ex)
            {
                HasError = true;
                StatusMessage = $"Terjadi kesalahan: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void ExecuteTogglePasswordVisibility()
        {
            IsPasswordVisible = !IsPasswordVisible;
        }

        /// <summary>
        /// Mengarahkan pengguna dari halaman Login ke halaman Register.
        /// </summary>
        private async Task ExecuteNavigateToRegisterAsync()
        {
            // Menjalankan navigasi menggunakan rute Shell .NET MAUI ke RegisterPage
            await Shell.Current.GoToAsync(nameof(RegisterPage));
        }
    }
}