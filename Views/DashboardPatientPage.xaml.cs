namespace HypoxiaMonitor.Views;

public partial class DashboardPatientPage : ContentPage
{
    private IDispatcherTimer _sensorTimer;
    private Random _randomizer;
    private ViewModels.PatientDashboardViewModel _viewModel;

    // Penggambar grafik
    private Views.Drawables.GrafikGarisSmooth _penggambarSpO2;
    private Views.Drawables.GrafikGarisSmooth _penggambarBPM;

    // History data
    private List<int> _historySpO2 = new();
    private List<int> _historyBPM = new();
    private const int MaxDataPoints = 60;
    private int _waktuBerjalan = 0;

    public DashboardPatientPage(ViewModels.PatientDashboardViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;

        _randomizer = new Random();

        _penggambarSpO2 = new Views.Drawables.GrafikGarisSmooth { LineColor = Color.FromArgb("#00D4FF"), MinValue = 70, MaxValue = 105 };
        _penggambarBPM = new Views.Drawables.GrafikGarisSmooth { LineColor = Color.FromArgb("#FFD600"), MinValue = 40, MaxValue = 140 };

        CanvasSpO2.Drawable = _penggambarSpO2;
        CanvasBPM.Drawable = _penggambarBPM;

        _sensorTimer = Application.Current?.Dispatcher.CreateTimer() ?? throw new InvalidOperationException("Dispatcher is null");
        _sensorTimer.Interval = TimeSpan.FromMilliseconds(50);
        _sensorTimer.Tick += OnSensorTick;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _historySpO2.Clear();
        _historyBPM.Clear();
        _sensorTimer.Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _sensorTimer.Stop();
    }

    private void OnSensorTick(object? sender, EventArgs e)
    {
        if (!_viewModel.IsMonitoring)
        {
            // Jika tidak sedang monitoring, bersihkan grafik dan abaikan update
            if (_historySpO2.Count > 0)
            {
                _historySpO2.Clear();
                _historyBPM.Clear();
                _penggambarSpO2.DataGrafik = _historySpO2.ToList();
                _penggambarBPM.DataGrafik = _historyBPM.ToList();
                CanvasSpO2.Invalidate();
                CanvasBPM.Invalidate();
            }
            return;
        }

        _waktuBerjalan++;

        // Update angka di ViewModel setiap 20 tick (1 detik)
        if (_waktuBerjalan % 20 == 0)
        {
            _viewModel.UpdateSensorData();
        }

        // Animasi grafik real-time (setiap 50ms)
        int visualSpO2 = _viewModel.CurrentSpO2 + (int)(Math.Sin(_waktuBerjalan * 0.3) * 2);
        int visualBPM = _viewModel.CurrentHeartRate;

        if (_waktuBerjalan % 20 == 0) visualBPM += 35; // R-Peak
        else if (_waktuBerjalan % 20 == 1) visualBPM -= 15; // S-Wave
        else visualBPM += _randomizer.Next(-1, 2); // Noise

        if (_historySpO2.Count >= MaxDataPoints) _historySpO2.RemoveAt(0);
        if (_historyBPM.Count >= MaxDataPoints) _historyBPM.RemoveAt(0);

        _historySpO2.Add(visualSpO2);
        _historyBPM.Add(visualBPM);

        _penggambarSpO2.DataGrafik = _historySpO2.ToList();
        CanvasSpO2.Invalidate();

        _penggambarBPM.DataGrafik = _historyBPM.ToList();
        CanvasBPM.Invalidate();
    }
}
