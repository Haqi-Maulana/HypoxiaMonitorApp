// =============================================================================
// HypoxiaMonitor - RegisterViewModel.cs (Fixed)
//
// FIX 1: Tambah properti FaceScanProgress, FaceScanProgressText, CameraStatusLabel
//         untuk UI simulasi kamera yang lebih informatif
// FIX 2: Tambah PasswordStrength indicator
// FIX 3: Perbaiki CanExecuteRegister agar tidak terlalu ketat di mode dev
// =============================================================================

using HypoxiaMonitor.Models;
using HypoxiaMonitor.Services;
using HypoxiaMonitor.Services.Mock;

namespace HypoxiaMonitor.ViewModels
{
    public class RegisterViewModel : BaseViewModel
    {
        private readonly IAuthService _authService;
        private readonly IFaceRecognitionService _faceService;

        // ── Backing Fields: Form ──
        private string _fullName = string.Empty;
        private string _email = string.Empty;
        private string _password = string.Empty;
        private string _confirmPassword = string.Empty;
        private bool _isPasswordVisible = false;
        private bool _isConfirmPasswordVisible = false;

        // ── Backing Fields: Role ──
        private bool _isAdminRole = false;
        private bool _isUserRole = true;

        // ── Backing Fields: Face Scan ──
        private FaceScanStatus _faceScanStatus = FaceScanStatus.Idle;
        private string _faceScanMessage = "Pemindaian wajah belum selesai. Tekan tombol 'Scan Wajah'.";
        private float[]? _capturedFaceDescriptor = null;
        private bool _isFaceScanComplete = false;
        private double _faceScanProgress = 0.0;
        private string _faceScanProgressText = string.Empty;
        private bool _isCameraActive = false;

        // ── Backing Fields: Status ──
        private string _fullNameError = string.Empty;
        private string _emailError = string.Empty;
        private string _passwordError = string.Empty;
        private string _confirmPasswordError = string.Empty;
        private string _statusMessage = string.Empty;
        private bool _hasError = false;
        private bool _hasSuccess = false;

        public RegisterViewModel(IAuthService authService, IFaceRecognitionService faceService)
        {
            _authService = authService;
            _faceService = faceService;

            Title = "Buat Akun Baru";

            StartFaceScanCommand = new AsyncRelayCommand(ExecuteStartFaceScanAsync, CanExecuteFaceScan);
            RegisterCommand = new AsyncRelayCommand(ExecuteRegisterAsync, CanExecuteRegister);
            NavigateToLoginCommand = new AsyncRelayCommand(ExecuteNavigateToLoginAsync);
            TogglePasswordVisibilityCommand = new RelayCommand(() => IsPasswordVisible = !IsPasswordVisible);
            ToggleConfirmPasswordVisibilityCommand = new RelayCommand(() => IsConfirmPasswordVisible = !IsConfirmPasswordVisible);
        }

        // ═══════════════════════════════════════════
        // PROPERTI: FORM
        // ═══════════════════════════════════════════

        public string FullName
        {
            get => _fullName;
            set { if (SetProperty(ref _fullName, value)) { ValidateFullName(); RaiseRegisterCanExecute(); } }
        }

        public string Email
        {
            get => _email;
            set { if (SetProperty(ref _email, value)) { ValidateEmail(); RaiseRegisterCanExecute(); } }
        }

        public string Password
        {
            get => _password;
            set
            {
                if (SetProperty(ref _password, value))
                {
                    ValidatePassword();
                    ValidateConfirmPassword();
                    OnPropertyChanged(nameof(PasswordStrengthScore));
                    OnPropertyChanged(nameof(PasswordStrengthText));
                    OnPropertyChanged(nameof(PasswordStrengthColor));
                    OnPropertyChanged(nameof(HasPasswordStrengthInfo));
                    RaiseRegisterCanExecute();
                }
            }
        }

        public string ConfirmPassword
        {
            get => _confirmPassword;
            set { if (SetProperty(ref _confirmPassword, value)) { ValidateConfirmPassword(); RaiseRegisterCanExecute(); } }
        }

        public bool IsPasswordVisible
        {
            get => _isPasswordVisible;
            set => SetProperty(ref _isPasswordVisible, value);
        }

        public bool IsConfirmPasswordVisible
        {
            get => _isConfirmPasswordVisible;
            set => SetProperty(ref _isConfirmPasswordVisible, value);
        }

        // ═══════════════════════════════════════════
        // PROPERTI: PASSWORD STRENGTH
        // ═══════════════════════════════════════════

        public bool HasPasswordStrengthInfo => !string.IsNullOrEmpty(Password);

        public double PasswordStrengthScore
        {
            get
            {
                if (string.IsNullOrEmpty(Password)) return 0;
                int score = 0;
                if (Password.Length >= 8) score++;
                if (Password.Length >= 12) score++;
                if (Password.Any(char.IsUpper)) score++;
                if (Password.Any(char.IsDigit)) score++;
                if (Password.Any(c => !char.IsLetterOrDigit(c))) score++;
                return score / 5.0;
            }
        }

        public string PasswordStrengthText => PasswordStrengthScore switch
        {
            < 0.3 => "Lemah",
            < 0.6 => "Sedang",
            < 0.9 => "Kuat",
            _ => "Sangat Kuat ✓"
        };

        public Color PasswordStrengthColor => PasswordStrengthScore switch
        {
            < 0.3 => Color.FromArgb("#FF1744"),
            < 0.6 => Color.FromArgb("#FFD600"),
            < 0.9 => Color.FromArgb("#00B8D4"),
            _ => Color.FromArgb("#00E676")
        };

        // ═══════════════════════════════════════════
        // PROPERTI: ROLE
        // ═══════════════════════════════════════════

        public bool IsAdminRole
        {
            get => _isAdminRole;
            set { if (SetProperty(ref _isAdminRole, value) && value) IsUserRole = false; }
        }

        public bool IsUserRole
        {
            get => _isUserRole;
            set { if (SetProperty(ref _isUserRole, value) && value) IsAdminRole = false; }
        }

        public UserRole SelectedRole => IsAdminRole ? UserRole.Admin : UserRole.User;

        // ═══════════════════════════════════════════
        // PROPERTI: FACE SCAN
        // ═══════════════════════════════════════════

        public FaceScanStatus FaceScanStatus
        {
            get => _faceScanStatus;
            set
            {
                if (SetProperty(ref _faceScanStatus, value))
                {
                    OnPropertyChanged(nameof(FaceScanRingColor));
                    OnPropertyChanged(nameof(IsFaceScanning));
                    OnPropertyChanged(nameof(FaceScanButtonText));
                    OnPropertyChanged(nameof(CameraStatusLabel));
                }
            }
        }

        public bool IsCameraActive
        {
            get => _isCameraActive;
            set => SetProperty(ref _isCameraActive, value);
        }

        public string FaceScanMessage
        {
            get => _faceScanMessage;
            set => SetProperty(ref _faceScanMessage, value);
        }

        public bool IsFaceScanComplete
        {
            get => _isFaceScanComplete;
            set { if (SetProperty(ref _isFaceScanComplete, value)) RaiseRegisterCanExecute(); }
        }

        /// <summary>Progress bar value (0.0 - 1.0) untuk animasi simulasi scan</summary>
        public double FaceScanProgress
        {
            get => _faceScanProgress;
            set => SetProperty(ref _faceScanProgress, value);
        }

        /// <summary>Teks keterangan di bawah progress bar</summary>
        public string FaceScanProgressText
        {
            get => _faceScanProgressText;
            set => SetProperty(ref _faceScanProgressText, value);
        }

        // Computed properties face scan
        public Color FaceScanRingColor => FaceScanStatus switch
        {
            FaceScanStatus.Scanning or FaceScanStatus.FaceDetected => Color.FromArgb("#00D4FF"),
            FaceScanStatus.Success => Color.FromArgb("#00E676"),
            FaceScanStatus.Failed or FaceScanStatus.NoFace => Color.FromArgb("#FF1744"),
            _ => Color.FromArgb("#263547")
        };

        public bool IsFaceScanning =>
            FaceScanStatus == FaceScanStatus.Scanning ||
            FaceScanStatus == FaceScanStatus.FaceDetected;

        public string FaceScanButtonText => IsFaceScanComplete
            ? "🔄  Ulangi Scan Wajah"
            : "📷  Scan Wajah Sekarang";

        /// <summary>Label di sudut viewfinder yang menunjukkan status kamera</summary>
        public string CameraStatusLabel => FaceScanStatus switch
        {
            FaceScanStatus.Idle => "STANDBY",
            FaceScanStatus.Scanning => "INITIALIZING...",
            FaceScanStatus.FaceDetected => "FACE DETECTED",
            FaceScanStatus.Success => "SCAN COMPLETE",
            FaceScanStatus.Failed => "SCAN FAILED",
            _ => "STANDBY"
        };

        // ═══════════════════════════════════════════
        // PROPERTI: ERROR MESSAGES
        // ═══════════════════════════════════════════

        public string FullNameError
        {
            get => _fullNameError;
            set { SetProperty(ref _fullNameError, value); OnPropertyChanged(nameof(HasFullNameError)); }
        }
        public string EmailError
        {
            get => _emailError;
            set { SetProperty(ref _emailError, value); OnPropertyChanged(nameof(HasEmailError)); }
        }
        public string PasswordError
        {
            get => _passwordError;
            set { SetProperty(ref _passwordError, value); OnPropertyChanged(nameof(HasPasswordError)); }
        }
        public string ConfirmPasswordError
        {
            get => _confirmPasswordError;
            set { SetProperty(ref _confirmPasswordError, value); OnPropertyChanged(nameof(HasConfirmPasswordError)); }
        }

        public bool HasFullNameError => !string.IsNullOrEmpty(FullNameError);
        public bool HasEmailError => !string.IsNullOrEmpty(EmailError);
        public bool HasPasswordError => !string.IsNullOrEmpty(PasswordError);
        public bool HasConfirmPasswordError => !string.IsNullOrEmpty(ConfirmPasswordError);

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }
        public bool HasError
        {
            get => _hasError;
            set => SetProperty(ref _hasError, value);
        }
        public bool HasSuccess
        {
            get => _hasSuccess;
            set => SetProperty(ref _hasSuccess, value);
        }

        // ═══════════════════════════════════════════
        // COMMANDS
        // ═══════════════════════════════════════════

        public AsyncRelayCommand StartFaceScanCommand { get; }
        public AsyncRelayCommand RegisterCommand { get; }
        public AsyncRelayCommand NavigateToLoginCommand { get; }
        public RelayCommand TogglePasswordVisibilityCommand { get; }
        public RelayCommand ToggleConfirmPasswordVisibilityCommand { get; }

        // ═══════════════════════════════════════════
        // PRIVATE METHODS: VALIDASI
        // ═══════════════════════════════════════════

        private void ValidateFullName()
        {
            FullNameError = string.IsNullOrWhiteSpace(FullName) ? "Nama lengkap tidak boleh kosong"
                          : FullName.Trim().Length < 3 ? "Nama minimal 3 karakter"
                          : string.Empty;
        }

        private void ValidateEmail()
        {
            if (string.IsNullOrWhiteSpace(Email)) { EmailError = "Email tidak boleh kosong"; return; }
            var rx = new System.Text.RegularExpressions.Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
            EmailError = rx.IsMatch(Email) ? string.Empty : "Format email tidak valid";
        }

        private void ValidatePassword()
        {
            if (string.IsNullOrWhiteSpace(Password)) { PasswordError = "Password tidak boleh kosong"; return; }
            if (Password.Length < 8) { PasswordError = "Password minimal 8 karakter"; return; }
            if (!Password.Any(char.IsUpper) || !Password.Any(char.IsDigit))
            { PasswordError = "Harus mengandung huruf besar dan angka"; return; }
            PasswordError = string.Empty;
        }

        private void ValidateConfirmPassword()
        {
            ConfirmPasswordError = string.IsNullOrWhiteSpace(ConfirmPassword) ? "Konfirmasi password tidak boleh kosong"
                                 : ConfirmPassword != Password ? "Password tidak cocok"
                                 : string.Empty;
        }

        private bool IsFormValid()
        {
            ValidateFullName(); ValidateEmail();
            ValidatePassword(); ValidateConfirmPassword();
            return !HasFullNameError && !HasEmailError && !HasPasswordError && !HasConfirmPasswordError;
        }

        private bool CanExecuteFaceScan() => !IsBusy && !IsFaceScanning;

        private bool CanExecuteRegister()
        {
            return !IsBusy &&
                   !string.IsNullOrWhiteSpace(FullName) &&
                   !string.IsNullOrWhiteSpace(Email) &&
                   !string.IsNullOrWhiteSpace(Password) &&
                   !string.IsNullOrWhiteSpace(ConfirmPassword) &&
                   IsFaceScanComplete;
        }

        private void RaiseRegisterCanExecute()
        {
            RegisterCommand.RaiseCanExecuteChanged();
            StartFaceScanCommand.RaiseCanExecuteChanged();
        }

        // ═══════════════════════════════════════════
        // PRIVATE METHODS: EKSEKUSI COMMAND
        // ═══════════════════════════════════════════

        /// <summary>
        /// Simulasi proses scan wajah dengan animasi progress yang realistis.
        /// Setiap tahap ditampilkan ke user dengan delay dan pesan yang informatif.
        /// </summary>
        private async Task ExecuteStartFaceScanAsync()
        {
            try
            {
                IsBusy = true;
                IsFaceScanComplete = false;
                _capturedFaceDescriptor = null;
                HasError = false;

                // ── FASE 1: Inisialisasi kamera (0% → 20%) ──
                IsCameraActive = true;
                FaceScanStatus = FaceScanStatus.Scanning;
                FaceScanMessage = "Menginisialisasi kamera...";
                FaceScanProgressText = "Membuka koneksi kamera perangkat...";

                await AnimateProgress(0.0, 0.2, durationMs: 600);

                var cameraStarted = await _faceService.StartCameraAsync(status =>
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        FaceScanStatus = status;
                        FaceScanMessage = status switch
                        {
                            FaceScanStatus.Scanning => "🔍 Mendeteksi wajah dalam frame...",
                            FaceScanStatus.FaceDetected => "✓ Wajah terdeteksi! Memproses...",
                            FaceScanStatus.NoFace => "⚠ Tidak ada wajah terdeteksi",
                            _ => FaceScanMessage
                        };
                    });
                });

                // ── FASE 2: Deteksi wajah (20% → 50%) ──
                FaceScanProgressText = "Mendeteksi landmark wajah (68 titik)...";
                await AnimateProgress(0.2, 0.5, durationMs: 800);

                if (!cameraStarted)
                {
                    IsCameraActive = false;
                    FaceScanStatus = FaceScanStatus.Failed;
                    FaceScanMessage = "❌ Gagal mengakses kamera";
                    HasError = true;
                    return;
                }

                // ── FASE 3: Ekstraksi fitur (50% → 85%) ──
                FaceScanStatus = FaceScanStatus.FaceDetected;
                FaceScanMessage = "🧠 Mengekstrak face embedding (128-D vector)...";
                FaceScanProgressText = "Menjalankan model FaceNet inference...";
                await AnimateProgress(0.5, 0.85, durationMs: 1200);

                _capturedFaceDescriptor = await _faceService.CaptureFaceDescriptorAsync();
                await _faceService.StopCameraAsync();
                IsCameraActive = false;

                if (_capturedFaceDescriptor is null)
                {
                    FaceScanStatus = FaceScanStatus.Failed;
                    FaceScanMessage = "❌ Gagal mengekstrak data wajah. Coba lagi.";
                    HasError = true;
                    return;
                }

                // ── FASE 4: Verifikasi (85% → 100%) ──
                FaceScanProgressText = "Memverifikasi dan menyimpan descriptor...";
                await AnimateProgress(0.85, 1.0, durationMs: 400);

                // ── SUKSES ──
                FaceScanStatus = FaceScanStatus.Success;
                FaceScanMessage = $"✅ Wajah berhasil dipindai!\n128-dimensi biometric vector siap didaftarkan.";
                FaceScanProgressText = "Scan selesai";
                IsFaceScanComplete = true;

                StartFaceScanCommand.RaiseCanExecuteChanged();
                RaiseRegisterCanExecute();
            }
            catch (Exception ex)
            {
                FaceScanStatus = FaceScanStatus.Failed;
                FaceScanMessage = $"❌ Error: {ex.Message}";
                FaceScanProgressText = string.Empty;
                HasError = true;
                await _faceService.StopCameraAsync();
                IsCameraActive = false;
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>Animasi smooth progress bar dari nilai awal ke nilai akhir.</summary>
        private async Task AnimateProgress(double from, double to, int durationMs)
        {
            const int steps = 20;
            double stepDelay = durationMs / (double)steps;
            double stepValue = (to - from) / steps;

            for (int i = 0; i < steps; i++)
            {
                FaceScanProgress = from + (stepValue * i);
                await Task.Delay((int)stepDelay);
            }
            FaceScanProgress = to;
        }

        private async Task ExecuteRegisterAsync()
        {
            if (!IsFormValid()) return;
            if (!IsFaceScanComplete || _capturedFaceDescriptor is null)
            {
                StatusMessage = "Pemindaian wajah belum selesai. Tekan tombol 'Scan Wajah'.";
                HasError = true;
                return;
            }

            try
            {
                IsBusy = true;
                HasError = false;
                HasSuccess = false;
                StatusMessage = "Membuat akun, mohon tunggu...";

                var newUser = new UserModel
                {
                    FullName = FullName.Trim(),
                    Email = Email.Trim().ToLowerInvariant(),
                    PasswordHash = HashPassword(Password),
                    Role = SelectedRole,
                };

                var result = await _authService.RegisterAsync(newUser, _capturedFaceDescriptor);

                if (result.IsSuccess)
                {
                    HasSuccess = true;
                    StatusMessage = result.Message;

                    // =====================================================================
                    // [PASCA REGISTER - INTEGRASI SENSOR]
                    // Jika Role == User, buat profil threshold default:
                    //   SpO2 Normal: >= 95%, Waspada: 90-94%, Kritis: < 90%
                    //   HR Normal: 60-100 bpm
                    // =====================================================================

                    await Shell.Current.DisplayAlert("🎉 Akun Berhasil Dibuat",
                        $"Selamat, {result.User!.FullName}!\nRole: {result.User.Role}\n\nSilakan login dengan akun baru Anda.",
                        "Lanjutkan ke Login");

                    await Shell.Current.GoToAsync("..");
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

        private async Task ExecuteNavigateToLoginAsync()
            => await Shell.Current.GoToAsync("..");

        private static string HashPassword(string plain)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(plain);
            return Convert.ToBase64String(sha256.ComputeHash(bytes));
        }
    }
}
