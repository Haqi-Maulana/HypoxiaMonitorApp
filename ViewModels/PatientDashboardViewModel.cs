using System.Threading.Tasks;
using HypoxiaMonitor.Models;
using HypoxiaMonitor.Services;
using HypoxiaMonitor.Services.AI;
using Microsoft.Maui.Controls;

namespace HypoxiaMonitor.ViewModels;

/// <summary>
/// ViewModel Dashboard Pasien — mengelola monitoring sensor real-time,
/// klasifikasi kondisi berbasis Fuzzy Logic, dan prediksi ANN.
///
/// FLOWCHART KELAS INI:
///   1. Konstruktor → Inject IAuthService, IActiveMonitoringService, 
///                    IFuzzyLogicEngine, IAnnPredictor
///   2. StartMonitoring → Set IsMonitoring=true
///   3. UpdateSensorData() dipanggil timer (setiap ~1 detik):
///      a. Generate nilai sensor (simulasi)
///      b. Fuzzy Classify(SpO2, HR) → StatusLabel, RiskScore, StatusColor
///      c. Tambahkan ke history buffer
///      d. ANN Predict(history_spo2, history_hr) → PredictionLabel
///      e. Push ke ActiveMonitoringService (sync ke Admin)
///   4. StopMonitoring → Set IsMonitoring=false, reset nilai
///   5. SaveData → Force push ke monitoring service
///   6. Logout → Navigate ke LoginPage
/// </summary>
public class PatientDashboardViewModel : BaseViewModel
{
    private readonly IAuthService _authService;
    private readonly IActiveMonitoringService _monitoringService;
    private readonly IFuzzyLogicEngine _fuzzyEngine;
    private readonly IAnnPredictor _annPredictor;

    public AsyncRelayCommand LogoutCommand { get; }
    public AsyncRelayCommand SaveDataCommand { get; }
    public RelayCommand StartMonitoringCommand { get; }
    public RelayCommand StopMonitoringCommand { get; }

    public string PatientName => _authService.CurrentUser?.FullName ?? "Pasien";

    private bool _isMonitoring = false;
    public bool IsMonitoring
    {
        get => _isMonitoring;
        set { if (SetProperty(ref _isMonitoring, value)) OnPropertyChanged(nameof(IsNotMonitoring)); }
    }
    public bool IsNotMonitoring => !IsMonitoring;

    private int _currentSpO2 = 0;
    public int CurrentSpO2
    {
        get => _currentSpO2;
        set { if (SetProperty(ref _currentSpO2, value)) OnPropertyChanged(nameof(SpO2Progress)); }
    }

    private int _currentHeartRate = 0;
    public int CurrentHeartRate
    {
        get => _currentHeartRate;
        set { if (SetProperty(ref _currentHeartRate, value)) OnPropertyChanged(nameof(HeartRateProgress)); }
    }

    private string _healthStatus = "MENUNGGU SENSOR...";
    public string HealthStatus
    {
        get => _healthStatus;
        set => SetProperty(ref _healthStatus, value);
    }

    private Color _statusColor = Color.FromArgb("#10B981");
    public Color StatusColor
    {
        get => _statusColor;
        set => SetProperty(ref _statusColor, value);
    }

    // ── FUZZY OUTPUT ────────────────────────────────────────────────────────
    private double _fuzzyRiskScore = 0.0;
    public double FuzzyRiskScore
    {
        get => _fuzzyRiskScore;
        set => SetProperty(ref _fuzzyRiskScore, value);
    }

    private string _fuzzyDescription = "-";
    public string FuzzyDescription
    {
        get => _fuzzyDescription;
        set => SetProperty(ref _fuzzyDescription, value);
    }

    // ── ANN OUTPUT ──────────────────────────────────────────────────────────
    private string _annPrediction = "Menunggu data...";
    public string AnnPrediction
    {
        get => _annPrediction;
        set => SetProperty(ref _annPrediction, value);
    }

    private string _annPredictionColor = "#607D8B";
    public string AnnPredictionColor
    {
        get => _annPredictionColor;
        set => SetProperty(ref _annPredictionColor, value);
    }

    // Properti untuk gauge progress bar (nilai 0.0 - 1.0)
    public double SpO2Progress => CurrentSpO2 / 100.0;
    public double HeartRateProgress => CurrentHeartRate / 200.0;

    // History buffer untuk ANN
    private readonly List<int> _spo2History = new();
    private readonly List<int> _hrHistory = new();
    private const int MaxHistorySize = 30;

    private Random _randomizer = new Random();

    public PatientDashboardViewModel(
        IAuthService authService,
        IActiveMonitoringService monitoringService,
        IFuzzyLogicEngine fuzzyEngine,
        IAnnPredictor annPredictor)
    {
        _authService     = authService;
        _monitoringService = monitoringService;
        _fuzzyEngine     = fuzzyEngine;
        _annPredictor    = annPredictor;
        Title            = "Dashboard Pasien";

        LogoutCommand         = new AsyncRelayCommand(ExecuteLogoutAsync);
        SaveDataCommand       = new AsyncRelayCommand(ExecuteSaveDataAsync);
        StartMonitoringCommand= new RelayCommand(ExecuteStartMonitoring);
        StopMonitoringCommand = new RelayCommand(ExecuteStopMonitoring);
    }

    /// <summary>
    /// Dipanggil oleh timer di code-behind (~1 detik sekali saat IsMonitoring=true).
    /// Alur: Sensor → Fuzzy Classify → ANN Predict → Push ke Admin
    /// </summary>
    public void UpdateSensorData()
    {
        // ── 1. Simulasi pembacaan sensor ──────────────────────────────────
        CurrentSpO2     = _randomizer.Next(84, 100);
        CurrentHeartRate= _randomizer.Next(50, 115);

        // ── 2. Klasifikasi dengan Fuzzy Logic ─────────────────────────────
        var fuzzyResult = _fuzzyEngine.Classify(CurrentSpO2, CurrentHeartRate);
        HealthStatus    = $"[FUZZY] {fuzzyResult.StatusLabel} — Risiko: {fuzzyResult.RiskScore:F2}";
        StatusColor     = Color.FromArgb(fuzzyResult.StatusColor);
        FuzzyRiskScore  = fuzzyResult.RiskScore;
        FuzzyDescription= fuzzyResult.Description;

        // ── 3. Update history buffer ───────────────────────────────────────
        _spo2History.Add(CurrentSpO2);
        _hrHistory.Add(CurrentHeartRate);
        if (_spo2History.Count > MaxHistorySize) _spo2History.RemoveAt(0);
        if (_hrHistory.Count > MaxHistorySize)   _hrHistory.RemoveAt(0);

        // ── 4. Prediksi ANN (setiap 5 data poin baru) ────────────────────
        if (_spo2History.Count >= 3 && _spo2History.Count % 5 == 0)
        {
            var annResult   = _annPredictor.Predict(_spo2History, _hrHistory);
            AnnPrediction   = annResult.Description;
            AnnPredictionColor = annResult.LabelColor;
        }

        // ── 5. Push ke Global State (dibaca Admin) ────────────────────────
        if (_authService.CurrentUser != null)
        {
            _monitoringService.AddOrUpdatePatient(
                _authService.CurrentUser.Id,
                _authService.CurrentUser.FullName,
                CurrentSpO2,
                CurrentHeartRate,
                fuzzyResult.StatusLabel,
                fuzzyResult.StatusColor
            );
        }
    }

    private void ExecuteStartMonitoring()
    {
        _spo2History.Clear();
        _hrHistory.Clear();
        AnnPrediction = "Mengumpulkan data...";
        AnnPredictionColor = "#607D8B";
        IsMonitoring  = true;
        HealthStatus  = "MENYAMBUNGKAN KE SENSOR...";
    }

    private void ExecuteStopMonitoring()
    {
        IsMonitoring  = false;
        HealthStatus  = "SENSOR NONAKTIF";
        StatusColor   = Color.FromArgb("#607D8B");
        CurrentSpO2   = 0;
        CurrentHeartRate = 0;
        FuzzyRiskScore = 0.0;
        FuzzyDescription = "-";
        AnnPrediction = "Monitoring dihentikan.";
    }

    private async Task ExecuteSaveDataAsync()
    {
        if (_authService.CurrentUser != null)
        {
            _monitoringService.AddOrUpdatePatient(
                _authService.CurrentUser.Id,
                _authService.CurrentUser.FullName,
                CurrentSpO2,
                CurrentHeartRate,
                HealthStatus.Contains("NORMAL") ? "NORMAL" : (HealthStatus.Contains("HIPOKSIA") ? "HIPOKSIA" : "WARNING"),
                StatusColor.ToHex()
            );
        }
        await Shell.Current.DisplayAlert("Data Tersimpan",
            $"Data sensor disimpan ke Dashboard Admin.\nSpO₂: {CurrentSpO2}% | HR: {CurrentHeartRate} BPM\n{FuzzyDescription}",
            "OK");
    }

    private async Task ExecuteLogoutAsync()
    {
        await Shell.Current.GoToAsync("//LoginPage");
    }
}
