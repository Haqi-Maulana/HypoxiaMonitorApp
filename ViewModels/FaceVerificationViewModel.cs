using HypoxiaMonitor.Models;
using HypoxiaMonitor.Services;
using Microsoft.Maui.Dispatching;
using System.Threading.Tasks;

namespace HypoxiaMonitor.ViewModels;

public class FaceVerificationViewModel : BaseViewModel
{
    private readonly IAuthService _authService;
    private readonly IFaceRecognitionService _faceService;

    private string _faceStatusMessage = "Mempersiapkan kamera...";
    public string FaceStatusMessage
    {
        get => _faceStatusMessage;
        set => SetProperty(ref _faceStatusMessage, value);
    }

    private FaceScanStatus _faceScanStatus = FaceScanStatus.Idle;
    public FaceScanStatus FaceScanStatus
    {
        get => _faceScanStatus;
        set
        {
            if (SetProperty(ref _faceScanStatus, value))
            {
                OnPropertyChanged(nameof(FaceScanRingColor));
                OnPropertyChanged(nameof(FaceScanIconSource));
                OnPropertyChanged(nameof(IsFaceScanning));
            }
        }
    }

    public Color FaceScanRingColor => FaceScanStatus switch
    {
        FaceScanStatus.Scanning or FaceScanStatus.FaceDetected => Color.FromArgb("#00D4FF"),
        FaceScanStatus.Success => Color.FromArgb("#00E676"),
        FaceScanStatus.Failed or FaceScanStatus.NoFace => Color.FromArgb("#FF1744"),
        _ => Color.FromArgb("#455A73")
    };

    public string FaceScanIconSource => FaceScanStatus switch
    {
        FaceScanStatus.Success => "icon_face_success.png",
        FaceScanStatus.Failed or FaceScanStatus.NoFace => "icon_face_failed.png",
        _ => "icon_face_scan.png"
    };

    public bool IsFaceScanning =>
        FaceScanStatus == FaceScanStatus.Scanning ||
        FaceScanStatus == FaceScanStatus.FaceDetected;

    public AsyncRelayCommand StartVerificationCommand { get; }
    public AsyncRelayCommand CancelCommand { get; }
    public AsyncRelayCommand StopCameraCommand { get; }

    public FaceVerificationViewModel(IAuthService authService, IFaceRecognitionService faceService)
    {
        _authService = authService;
        _faceService = faceService;

        StartVerificationCommand = new AsyncRelayCommand(ExecuteStartVerificationAsync);
        CancelCommand = new AsyncRelayCommand(ExecuteCancelAsync);
        StopCameraCommand = new AsyncRelayCommand(ExecuteStopCameraAsync);
    }

    private async Task ExecuteStartVerificationAsync()
    {
        try
        {
            IsBusy = true;

            FaceStatusMessage = "Memulai kamera...";
            FaceScanStatus = FaceScanStatus.Scanning;

            var cameraStarted = await _faceService.StartCameraAsync(status =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    FaceScanStatus = status;
                    FaceStatusMessage = status switch
                    {
                        FaceScanStatus.Scanning => "Arahkan wajah Anda ke kamera...",
                        FaceScanStatus.FaceDetected => "Wajah terdeteksi! Memverifikasi...",
                        FaceScanStatus.NoFace => "Tidak ada wajah terdeteksi",
                        FaceScanStatus.MultipleFaces => "Lebih dari satu wajah terdeteksi",
                        _ => FaceStatusMessage
                    };
                });
            });

            if (!cameraStarted)
            {
                FaceScanStatus = FaceScanStatus.Failed;
                FaceStatusMessage = "Gagal mengakses kamera";
                return;
            }

            // Tunggu sedikit agar animasi terlihat
            await Task.Delay(2000);

            FaceStatusMessage = "Mengekstrak fitur wajah...";
            var descriptor = await _faceService.CaptureFaceDescriptorAsync();
            await _faceService.StopCameraAsync();

            if (descriptor is null)
            {
                FaceScanStatus = FaceScanStatus.Failed;
                FaceStatusMessage = "Gagal menangkap wajah. Coba lagi.";
                return;
            }

            FaceStatusMessage = "Memverifikasi identitas...";
            var result = await _authService.VerifyFaceAsync(descriptor);

            if (result.IsSuccess)
            {
                FaceScanStatus = FaceScanStatus.Success;
                FaceStatusMessage = "Verifikasi wajah berhasil!";

                await Task.Delay(1000);

                // Lanjut ke Dashboard sesuai role
                if (_authService.CurrentUser?.Role == UserRole.Admin)
                {
                    await Shell.Current.GoToAsync("DashboardAdminPage");
                }
                else
                {
                    await Shell.Current.GoToAsync("DashboardPatientPage");
                }
            }
            else
            {
                FaceScanStatus = FaceScanStatus.Failed;
                FaceStatusMessage = result.Message;
            }
        }
        catch (System.Exception ex)
        {
            FaceScanStatus = FaceScanStatus.Failed;
            FaceStatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ExecuteCancelAsync()
    {
        await _faceService.StopCameraAsync();
        await _authService.LogoutAsync();
        await Shell.Current.GoToAsync("//LoginPage");
    }

    private async Task ExecuteStopCameraAsync()
    {
        await _faceService.StopCameraAsync();
    }
}
