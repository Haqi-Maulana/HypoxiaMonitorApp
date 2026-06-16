# UML & Flowchart — HypoxiaMonitor (.NET MAUI)

> Dokumentasi arsitektur sistem, class diagram utama, dan flowchart setiap kelas.

---

## 1. UML UTAMA — Class Diagram

```mermaid
classDiagram
    direction TB

    %% ─────────── MODELS ───────────
    class UserModel {
        +string Id
        +string FullName
        +string Email
        +string PasswordHash
        +UserRole Role
        +float[] FaceDescriptor
        +bool IsFaceRegistered
        +DateTime CreatedAt
        +DateTime LastLoginAt
    }

    class PatientMock {
        +string Id
        +string Name
        +int SpO2
        +int HeartRate
        +string Status
        +string StatusColor
        +string AvatarInitials
        +string StatusIcon
    }

    class AuthResult {
        +bool IsSuccess
        +UserModel User
        +string ErrorMessage
    }

    class FuzzyResult {
        +string StatusLabel
        +double RiskScore
        +double MembershipNormal
        +double MembershipWarning
        +double MembershipHypoxia
        +string StatusColor
        +string Description
    }

    class AnnPrediction {
        +double RiskScore
        +string PredictionLabel
        +double Confidence
        +string LabelColor
        +string Description
    }

    class NlpParseResult {
        +NlpIntent Intent
        +double Confidence
        +string Entity
        +bool RequiresFaceVerification
        +string ResponseText
    }

    %% ─────────── INTERFACES ───────────
    class IAuthService {
        <<interface>>
        +UserModel CurrentUser
        +LoginWithEmailPasswordAsync(email, password) AuthResult
        +RegisterAsync(user, faceDescriptor) bool
        +VerifyFaceAsync(descriptor) bool
        +LogoutAsync()
    }

    class IFaceRecognitionService {
        <<interface>>
        +StartCameraAsync(callback) bool
        +StopCameraAsync()
        +CaptureFaceDescriptorAsync() float[]
        +CompareFaceDescriptors(d1, d2, threshold) (bool, double)
    }

    class IActiveMonitoringService {
        <<interface>>
        +ObservableCollection ActivePatients
        +AddOrUpdatePatient(id, name, spo2, hr, status, color)
        +RemovePatient(id)
    }

    class IFuzzyLogicEngine {
        <<interface>>
        +Classify(spo2, heartRate) FuzzyResult
    }

    class IAnnPredictor {
        <<interface>>
        +Predict(spo2History, hrHistory) AnnPrediction
    }

    class INlpCommandEngine {
        <<interface>>
        +Parse(input) NlpParseResult
        +Execute(intent, entity) string
    }

    %% ─────────── IMPLEMENTATIONS ───────────
    class MockAuthService {
        -List~UserModel~ _mockUsers
        -UserModel _currentUser
        +LoginWithEmailPasswordAsync()
        +RegisterAsync()
        +VerifyFaceAsync()
        +LogoutAsync()
        -HashPassword(pw) string
    }

    class MockFaceRecognitionService {
        -bool _isCameraRunning
        +StartCameraAsync()
        +StopCameraAsync()
        +CaptureFaceDescriptorAsync()
        +CompareFaceDescriptors()
    }

    class ActiveMonitoringService {
        +ObservableCollection~PatientMock~ ActivePatients
        +AddOrUpdatePatient()
        +RemovePatient()
    }

    class FuzzyLogicEngine {
        -SpO2_Low(x) double
        -SpO2_Medium(x) double
        -SpO2_High(x) double
        -HR_Low(x) double
        -HR_Normal(x) double
        -HR_High(x) double
        +Classify(spo2, hr) FuzzyResult
        -TrapezoidMF(x,a,b,c,d) double
    }

    class AnnPredictor {
        -double[,] _W1
        -double[] _B1
        -double[] _W2
        -double _B2
        +Predict(spo2Hist, hrHist) AnnPrediction
        -Sigmoid(x) double
        -ComputeTrend(data) double
        -ComputeStdDev(data) double
    }

    class NlpCommandEngine {
        -HashSet~string~ _stopwords
        -Dict _intentKeywords
        -HashSet~NlpIntent~ _criticalIntents
        -IActiveMonitoringService _monitoringService
        +Parse(input) NlpParseResult
        +Execute(intent, entity) string
        -Tokenize(input) List~string~
        -ExtractEntity(tokens) string
    }

    %% ─────────── VIEWMODELS ───────────
    class LoginViewModel {
        +string Email
        +string Password
        +AsyncRelayCommand LoginCommand
        -ExecuteLoginAsync()
    }

    class RegisterViewModel {
        +string FullName
        +string Email
        +string Password
        +UserRole Role
        +AsyncRelayCommand RegisterCommand
        +AsyncRelayCommand ScanFaceCommand
        -ExecuteRegisterAsync()
        -HashPassword(pw) string
    }

    class FaceVerificationViewModel {
        -IAuthService _authService
        -IFaceRecognitionService _faceService
        +AsyncRelayCommand StartVerificationCommand
        +AsyncRelayCommand CancelCommand
        +AsyncRelayCommand StopCameraCommand
        -ExecuteVerificationAsync()
    }

    class PatientDashboardViewModel {
        -IAuthService _authService
        -IActiveMonitoringService _monitoringService
        -IFuzzyLogicEngine _fuzzyEngine
        -IAnnPredictor _annPredictor
        +bool IsMonitoring
        +int CurrentSpO2
        +int CurrentHeartRate
        +string HealthStatus
        +double FuzzyRiskScore
        +string AnnPrediction
        +RelayCommand StartMonitoringCommand
        +RelayCommand StopMonitoringCommand
        +AsyncRelayCommand SaveDataCommand
        +UpdateSensorData()
    }

    class AdminDashboardViewModel {
        -IActiveMonitoringService _monitoringService
        -INlpCommandEngine _nlpEngine
        +string NlpInput
        +string NlpOutput
        +bool IsFaceBypassRequired
        +ObservableCollection~PatientMock~ Patients
        +AsyncRelayCommand SubmitNlpCommand
        +AsyncRelayCommand ConfirmFaceBypassCommand
        +RelayCommand CancelFaceBypassCommand
        -ExecuteSubmitNlpAsync()
        -ExecuteConfirmFaceBypassAsync()
    }

    %% ─────────── RELATIONS ───────────
    IAuthService <|.. MockAuthService
    IFaceRecognitionService <|.. MockFaceRecognitionService
    IActiveMonitoringService <|.. ActiveMonitoringService
    IFuzzyLogicEngine <|.. FuzzyLogicEngine
    IAnnPredictor <|.. AnnPredictor
    INlpCommandEngine <|.. NlpCommandEngine

    FuzzyLogicEngine ..> FuzzyResult : returns
    AnnPredictor ..> AnnPrediction : returns
    NlpCommandEngine ..> NlpParseResult : returns
    NlpCommandEngine --> IActiveMonitoringService : uses

    PatientDashboardViewModel --> IAuthService
    PatientDashboardViewModel --> IActiveMonitoringService
    PatientDashboardViewModel --> IFuzzyLogicEngine
    PatientDashboardViewModel --> IAnnPredictor

    AdminDashboardViewModel --> IActiveMonitoringService
    AdminDashboardViewModel --> INlpCommandEngine

    LoginViewModel --> IAuthService
    RegisterViewModel --> IAuthService
    RegisterViewModel --> IFaceRecognitionService
    FaceVerificationViewModel --> IAuthService
    FaceVerificationViewModel --> IFaceRecognitionService

    MockAuthService --> UserModel
    ActiveMonitoringService --> PatientMock
    IAuthService ..> AuthResult : returns
```

---

## 2. FLOWCHART — FuzzyLogicEngine

```mermaid
flowchart TD
    A([START: Classify\nspo2, heartRate]) --> B[Hitung derajat keanggotaan SpO₂\nLow / Medium / High\nbasis Trapezoidal MF]
    B --> C[Hitung derajat keanggotaan HeartRate\nLow / Normal / High\nbasis Trapezoidal MF]
    C --> D[Evaluasi 7 Fuzzy Rules\nR1–R7 menggunakan MIN operator]
    D --> E[Agregasi output:\nmembershipNormal = max rules Normal\nmembershipWarning = max rules Warning\nmembershipHypoxia = max rules Hipoksia]
    E --> F[Defuzzifikasi:\nCenter of Gravity\nriskScore = weighted average]
    F --> G{Mana derajat\nkeanggotaan tertinggi?}
    G -->|Hipoksia dominan| H[StatusLabel = HIPOKSIA\nStatusColor = #FF1744]
    G -->|Warning dominan| I[StatusLabel = WARNING\nStatusColor = #FFD600]
    G -->|Normal dominan| J[StatusLabel = NORMAL\nStatusColor = #00E676]
    H & I & J --> K([RETURN: FuzzyResult])
```

---

## 3. FLOWCHART — AnnPredictor

```mermaid
flowchart TD
    A([START: Predict\nspo2History, hrHistory]) --> B{Cukup data?\n>= 3 poin}
    B -->|Tidak| C([RETURN: DATA KURANG])
    B -->|Ya| D[Feature Extraction:\nx1 = avgSpO2 / 100\nx2 = avgHR / 200\nx3 = tren SpO2 slope\nx4 = std dev HR / 50]
    D --> E[Forward Pass Layer 1:\nhidden_i = Sigmoid\nSum W1_ih * x_i + B1_h]
    E --> F[Forward Pass Layer 2:\noutput = Sigmoid\nSum W2_h * hidden_h + B2]
    F --> G{output riskScore}
    G -->|>= 0.65| H[Label = KRITIS\nColor = #FF1744]
    G -->|0.40–0.65| I[Label = PERLU PERHATIAN\nColor = #FFD600]
    G -->|< 0.40| J[Label = AMAN\nColor = #00E676]
    H & I & J --> K([RETURN: AnnPrediction])
```

---

## 4. FLOWCHART — NlpCommandEngine (dengan Skema Bypass)

```mermaid
flowchart TD
    A([START: Parse\ninput]) --> B{Input kosong?}
    B -->|Ya| C([RETURN: Perintah kosong])
    B -->|Tidak| D[Preprocessing:\nLowercase → Tokenize → Remove Stopwords]
    D --> E[Intent Scoring:\nHitung skor kecocokan keyword\ntiap NlpIntent]
    E --> F{Ada intent\nyang cocok?}
    F -->|Tidak| G([RETURN: Unknown intent])
    F -->|Ya| H[Ambil intent tertinggi\nHitung confidence score]
    H --> I[Entity Extraction:\nCari nama setelah kata 'pasien']
    I --> J{Intent kritis?\nResetThreshold /\nExportData / ForceSave}
    J -->|Ya| K[RequiresFaceVerification = true\nRespond: Verifikasi wajah diperlukan]
    J -->|Tidak| L[RequiresFaceVerification = false]
    K & L --> M([RETURN: NlpParseResult])

    subgraph BYPASS [Skema Bypass NLP via Face Recognition]
        N[Admin menerima NlpParseResult] --> O{RequiresFaceVerification?}
        O -->|Ya| P[Tampilkan panel\nVerifikasi Wajah]
        P --> Q{Wajah\nterverifikasi?}
        Q -->|Tidak| R([Perintah dibatalkan])
        Q -->|Ya| S[Execute perintah]
        O -->|Tidak| S
        S --> T([Tampilkan respons ke Admin])
    end
```

---

## 5. FLOWCHART — PatientDashboardViewModel

```mermaid
flowchart TD
    A([START: Masuk Dashboard Pasien]) --> B[IsMonitoring = false\nTampilkan tombol MULAI MONITORING]
    B --> C{User tekan\nMulai Monitoring?}
    C -->|Tidak| C
    C -->|Ya| D[IsMonitoring = true\nReset history buffer]
    D --> E[Timer Tick setiap 50ms]
    E --> F{IsMonitoring = true?}
    F -->|Tidak| G[Bersihkan grafik\nReset display]
    G --> E
    F -->|Ya| H[Generate nilai sensor\nSpO2 & HeartRate simulasi]
    H --> I[FuzzyLogicEngine.Classify\nSpO2, HeartRate]
    I --> J[Update HealthStatus\nStatusColor\nFuzzyRiskScore]
    J --> K[Tambah ke history buffer]
    K --> L{history % 5 == 0\ndan >= 3 data?}
    L -->|Ya| M[AnnPredictor.Predict\nhist_spo2, hist_hr]
    M --> N[Update AnnPrediction display]
    L -->|Tidak| O[Push ke ActiveMonitoringService\nAdmin menerima update]
    N --> O
    O --> E

    E2[User tekan HENTIKAN] --> P[IsMonitoring = false\nReset nilai ke 0]
    P --> Q[Push data terakhir ke Admin]
    Q --> B

    E3[User tekan SIMPAN DATA] --> R[Force push ke ActiveMonitoringService\nTampilkan notifikasi berhasil]
```

---

## 6. FLOWCHART — AdminDashboardViewModel (NLP Flow)

```mermaid
flowchart TD
    A([START: Admin buka Dashboard]) --> B[Load daftar pasien\ndari ActiveMonitoringService]
    B --> C[Tampilkan daftar pasien real-time\nThreshold settings\nNLP Terminal]

    C --> D{Admin ketik perintah\ndan tekan Kirim}
    D --> E[NlpCommandEngine.Parse\ninput text]
    E --> F{Intent\nterdeteksi?}
    F -->|Unknown| G[Tampilkan: Perintah tidak dikenali]
    G --> D
    F -->|Ya| H{RequiresFace\nVerification?}
    H -->|Tidak| I[Execute langsung\nTampilkan hasil]
    I --> D
    H -->|Ya| J[Tampilkan panel\nFace Bypass]
    J --> K{Admin konfirmasi\nverifikasi wajah?}
    K -->|Batalkan| L[Tampilkan: Perintah dibatalkan]
    L --> D
    K -->|Konfirmasi| M[Simulasi Face Verification\nBerhasil]
    M --> N[NlpCommandEngine.Execute\nperintah yang ditunda]
    N --> O[Tampilkan hasil eksekusi]
    O --> D
```

---

## 7. FLOWCHART — MockAuthService

```mermaid
flowchart TD
    A([START: RegisterAsync]) --> B[Cek email sudah terdaftar?]
    B -->|Ya| C([RETURN: false - Email duplikat])
    B -->|Tidak| D[HashPassword menggunakan SHA256]
    D --> E[Buat UserModel baru\ndengan FaceDescriptor]
    E --> F[Tambahkan ke _mockUsers]
    F --> G([RETURN: true - Berhasil])

    A2([START: LoginAsync]) --> H[Cari user berdasarkan email]
    H --> I{User ditemukan?}
    I -->|Tidak| J([RETURN: AuthResult failed])
    I -->|Ya| K[HashPassword input\nbandingkan dengan stored hash]
    K --> L{Hash cocok?}
    L -->|Tidak| M([RETURN: AuthResult failed])
    L -->|Ya| N[Set _currentUser]
    N --> O([RETURN: AuthResult success])

    A3([START: VerifyFaceAsync]) --> P{CurrentUser ada\ndan FaceDescriptor terdaftar?}
    P -->|Tidak| Q([RETURN: false])
    P -->|Ya| R[CompareFaceDescriptors\nEuclidean distance]
    R --> S{Similarity >= threshold?}
    S -->|Tidak| T([RETURN: false])
    S -->|Ya| U([RETURN: true])
```

---

## 8. FLOWCHART — FaceVerificationViewModel

```mermaid
flowchart TD
    A([START: Halaman dibuka]) --> B[Tampilkan ikon wajah\nTombol Mulai Verifikasi]
    B --> C{User tekan\nMulai Verifikasi?}
    C -->|Tidak| C
    C -->|Ya| D[IsFaceScanning = true\nStartCameraAsync]
    D --> E[Camera aktif\nStatus = Scanning]
    E --> F[CaptureFaceDescriptorAsync\nAmbil descriptor wajah]
    F --> G[AuthService.VerifyFaceAsync\ndescriptor vs stored]
    G --> H{Verifikasi\nberhasil?}
    H -->|Tidak| I[Tampilkan error\nCoba lagi]
    I --> B
    H -->|Ya| J{Role user?}
    J -->|Admin| K[Navigate ke DashboardAdminPage]
    J -->|User| L[Navigate ke DashboardPatientPage]

    M[OnDisappearing dipanggil] --> N[StopCameraAsync]
    N --> O[DisconnectHandler kamera OS]
```

---

## Ringkasan Arsitektur

| Layer | Kelas | Teknologi |
|---|---|---|
| **View** | Login, Register, FaceVerification, DashboardAdmin, DashboardPatient | .NET MAUI XAML |
| **ViewModel** | Login, Register, FaceVerification, Admin, Patient | MVVM + CommunityToolkit |
| **AI Services** | FuzzyLogicEngine, AnnPredictor, NlpCommandEngine | Pure C# |
| **Core Services** | MockAuthService, MockFaceRecognitionService, ActiveMonitoringService | Singleton DI |
| **Models** | UserModel, PatientMock, FuzzyResult, AnnPrediction, NlpParseResult | POCO |

> **Catatan**: Semua AI service (Fuzzy, ANN, NLP) diimplementasikan dalam pure C# tanpa library eksternal, sesuai dengan framework .NET MAUI yang self-contained.
