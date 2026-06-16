using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using HypoxiaMonitor.Models;
using HypoxiaMonitor.Services;
using HypoxiaMonitor.Services.AI;
using Microsoft.Maui.Controls;

namespace HypoxiaMonitor.ViewModels;

/// <summary>
/// ViewModel Dashboard Admin — mengelola data pasien real-time,
/// pengaturan threshold, dan perintah NLP dengan Skema Bypass Face Recognition.
///
/// FLOWCHART KELAS INI:
///   1. Konstruktor → Inject IActiveMonitoringService, INlpCommandEngine
///   2. OnPropertyChanged saat daftar pasien berubah
///   3. Pengaturan Threshold (SaveThreshold) → simpan ke Preferences
///   4. NLP Flow:
///      a. Admin ketik perintah → SubmitNlpCommand
///      b. NlpCommandEngine.Parse() → deteksi intent
///      c. Jika RequiresFaceVerification → tampilkan panel verifikasi wajah
///      d. Wajah diverifikasi → Execute() → tampilkan respons
///      e. Jika tidak perlu verifikasi → Execute() langsung
///   5. Logout → Navigate ke LoginPage
/// </summary>
public class AdminDashboardViewModel : BaseViewModel
{
    public AsyncRelayCommand LogoutCommand { get; }
    public AsyncRelayCommand AddPatientCommand { get; }
    public AsyncRelayCommand SaveThresholdCommand { get; }
    public AsyncRelayCommand SubmitNlpCommand { get; }
    public AsyncRelayCommand ConfirmFaceBypassCommand { get; }
    public RelayCommand CancelFaceBypassCommand { get; }

    private readonly IActiveMonitoringService _monitoringService;
    private readonly INlpCommandEngine _nlpEngine;

    // NLP state (disimpan sementara saat menunggu bypass)
    private NlpParseResult? _pendingNlpResult;

    // Threshold Settings
    private string _thresholdSpO2 = Microsoft.Maui.Storage.Preferences.Get("Set_SpO2", "90");
    public string ThresholdSpO2
    {
        get => _thresholdSpO2;
        set => SetProperty(ref _thresholdSpO2, value);
    }

    private string _thresholdBPMTinggi = Microsoft.Maui.Storage.Preferences.Get("Set_BPM_Tinggi", "100");
    public string ThresholdBPMTinggi
    {
        get => _thresholdBPMTinggi;
        set => SetProperty(ref _thresholdBPMTinggi, value);
    }

    private string _thresholdBPMRendah = Microsoft.Maui.Storage.Preferences.Get("Set_BPM_Rendah", "60");
    public string ThresholdBPMRendah
    {
        get => _thresholdBPMRendah;
        set => SetProperty(ref _thresholdBPMRendah, value);
    }

    // ── NLP TERMINAL PROPERTIES ─────────────────────────────────────────────
    private string _nlpInput = string.Empty;
    public string NlpInput
    {
        get => _nlpInput;
        set => SetProperty(ref _nlpInput, value);
    }

    private string _nlpOutput = "💬 Ketik perintah NLP di atas dan tekan Kirim.\nContoh: 'cek kondisi pasien' atau 'ringkasan kondisi'\n\n🔐 Perintah kritis (simpan, ekspor, reset) memerlukan verifikasi wajah.";
    public string NlpOutput
    {
        get => _nlpOutput;
        set => SetProperty(ref _nlpOutput, value);
    }

    private bool _isFaceBypassRequired = false;
    public bool IsFaceBypassRequired
    {
        get => _isFaceBypassRequired;
        set => SetProperty(ref _isFaceBypassRequired, value);
    }

    private string _faceBypassMessage = string.Empty;
    public string FaceBypassMessage
    {
        get => _faceBypassMessage;
        set => SetProperty(ref _faceBypassMessage, value);
    }

    // ── PASIEN DATA ──────────────────────────────────────────────────────────
    public ObservableCollection<PatientMock> Patients => _monitoringService.ActivePatients;

    public int TotalPatients   => Patients.Count;
    public int WarningPatients => Patients.Count(p => p.Status == "WARNING");
    public int HypoxiaPatients => Patients.Count(p => p.Status == "HIPOKSIA");

    public string TotalPatientsDisplay   => TotalPatients.ToString("D2");
    public string WarningPatientsDisplay => WarningPatients.ToString("D2");
    public string HypoxiaPatientsDisplay => HypoxiaPatients.ToString("D2");

    public AdminDashboardViewModel(
        IActiveMonitoringService monitoringService,
        INlpCommandEngine nlpEngine)
    {
        _monitoringService = monitoringService;
        _nlpEngine         = nlpEngine;
        Title              = "Dashboard Admin";

        LogoutCommand          = new AsyncRelayCommand(ExecuteLogoutAsync);
        AddPatientCommand      = new AsyncRelayCommand(ExecuteAddPatientAsync);
        SaveThresholdCommand   = new AsyncRelayCommand(ExecuteSaveThresholdAsync);
        SubmitNlpCommand       = new AsyncRelayCommand(ExecuteSubmitNlpAsync);
        ConfirmFaceBypassCommand = new AsyncRelayCommand(ExecuteConfirmFaceBypassAsync);
        CancelFaceBypassCommand  = new RelayCommand(ExecuteCancelFaceBypass);

        _monitoringService.ActivePatients.CollectionChanged += (s, e) =>
        {
            OnPropertyChanged(nameof(TotalPatients));
            OnPropertyChanged(nameof(TotalPatientsDisplay));
            OnPropertyChanged(nameof(WarningPatients));
            OnPropertyChanged(nameof(WarningPatientsDisplay));
            OnPropertyChanged(nameof(HypoxiaPatients));
            OnPropertyChanged(nameof(HypoxiaPatientsDisplay));
        };
    }

    // ── NLP COMMAND FLOW ─────────────────────────────────────────────────────

    private async Task ExecuteSubmitNlpAsync()
    {
        if (string.IsNullOrWhiteSpace(NlpInput))
        {
            NlpOutput = "⚠️ Perintah tidak boleh kosong.";
            return;
        }

        // Parse perintah
        var parseResult = _nlpEngine.Parse(NlpInput);
        _pendingNlpResult = parseResult;

        // Tambahkan ke log output
        NlpOutput = $"[Admin] > {NlpInput}\n\n{parseResult.ResponseText}";

        if (parseResult.RequiresFaceVerification)
        {
            // Tampilkan panel face bypass
            FaceBypassMessage = $"Perintah '{NlpInput}' memerlukan verifikasi identitas.\nSilakan konfirmasi untuk melanjutkan.";
            IsFaceBypassRequired = true;
        }
        else if (parseResult.Intent != NlpIntent.Unknown)
        {
            // Eksekusi langsung (tidak perlu bypass)
            await Task.Delay(300); // Simulasi proses
            var response = _nlpEngine.Execute(parseResult.Intent, parseResult.Entity);
            NlpOutput += $"\n\n✅ Hasil:\n{response}";
        }

        NlpInput = string.Empty;
    }

    private async Task ExecuteConfirmFaceBypassAsync()
    {
        // Simulasi verifikasi wajah berhasil (pada implementasi nyata: panggil IFaceRecognitionService)
        IsFaceBypassRequired = false;
        NlpOutput += "\n\n🔐 Verifikasi wajah: BERHASIL ✓";
        await Task.Delay(400);

        if (_pendingNlpResult != null)
        {
            var response = _nlpEngine.Execute(_pendingNlpResult.Intent, _pendingNlpResult.Entity);
            NlpOutput += $"\n\n✅ Perintah dieksekusi:\n{response}";
            _pendingNlpResult = null;
        }
    }

    private void ExecuteCancelFaceBypass()
    {
        IsFaceBypassRequired = false;
        NlpOutput += "\n\n❌ Perintah dibatalkan (verifikasi wajah ditolak).";
        _pendingNlpResult = null;
    }

    // ── LAINNYA ──────────────────────────────────────────────────────────────

    private async Task ExecuteLogoutAsync()
    {
        await Shell.Current.GoToAsync("//LoginPage");
    }

    private async Task ExecuteAddPatientAsync()
    {
        await Shell.Current.DisplayAlert("Tambah Pasien", "Fitur tambah pasien akan segera hadir.", "OK");
    }

    private async Task ExecuteSaveThresholdAsync()
    {
        Microsoft.Maui.Storage.Preferences.Set("Set_SpO2", ThresholdSpO2);
        Microsoft.Maui.Storage.Preferences.Set("Set_BPM_Tinggi", ThresholdBPMTinggi);
        Microsoft.Maui.Storage.Preferences.Set("Set_BPM_Rendah", ThresholdBPMRendah);

        await Shell.Current.DisplayAlert("Berhasil",
            "Pengaturan Threshold berhasil diperbarui! Perubahan akan langsung diterapkan pada monitor pasien.",
            "OK");
    }
}

public class PatientMock
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public int SpO2 { get; set; }
    public int HeartRate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string StatusColor { get; set; } = "#FFFFFF";
    public string AvatarInitials { get; set; } = "??";

    public string StatusIcon => Status == "NORMAL" ? "✅" : (Status == "WARNING" ? "⚠️" : "🚨");
}
