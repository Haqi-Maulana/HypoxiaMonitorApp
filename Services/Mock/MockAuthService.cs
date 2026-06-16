// =============================================================================
// HypoxiaMonitor - MockAuthService.cs
// Service: Implementasi MOCK untuk AuthService (Development/Testing)
// =============================================================================
// CATATAN PENGEMBANGAN:
// Ganti class ini dengan implementasi nyata yang terhubung ke:
//   - REST API backend (ASP.NET Core / FastAPI)
//   - Firebase Authentication + Firestore
//   - SQLite lokal (Microsoft.Maui.Storage atau SQLite-net-pcl)
// =============================================================================

using HypoxiaMonitor.Models;
using HypoxiaMonitor.Services;

namespace HypoxiaMonitor.Services.Mock
{
    public class MockAuthService : IAuthService
    {
        // Simulasi "database" pengguna terdaftar (in-memory)
        private readonly List<UserModel> _mockUsers = new();
        private UserModel? _currentUser;

        public UserModel? CurrentUser => _currentUser;

        public MockAuthService()
        {
            // Database in-memory dibiarkan kosong agar pengguna harus register.
        }

        /// <inheritdoc />
        public async Task<AuthResult> LoginWithEmailPasswordAsync(string email, string password)
        {
            // Simulasi network latency
            await Task.Delay(1800);

            var safeEmail = email?.Trim() ?? string.Empty;
            var safePassword = password ?? string.Empty;

            if (!_mockUsers.Any())
                return AuthResult.Failure("Database kosong! Data hilang karena aplikasi di-restart (menggunakan in-memory). Silakan daftar lagi tanpa menutup aplikasi.");

            var hashed = HashPassword(safePassword);
            var user = _mockUsers.FirstOrDefault(u =>
                u.Email.Equals(safeEmail, StringComparison.OrdinalIgnoreCase));

            if (user is null)
                return AuthResult.Failure($"Email '{safeEmail}' tidak ditemukan.");

            if (user.PasswordHash != hashed)
                return AuthResult.Failure("Password salah.");

            _currentUser = user;
            _currentUser.LastLoginAt = DateTime.UtcNow;

            // =====================================================================
            // [TITIK INTEGRASI SENSOR & THRESHOLDING]
            // Setelah autentikasi berhasil:
            // 1. Inisialisasi koneksi ke perangkat sensor SpO2 & Heart Rate via BLE/WiFi
            //    await SensorConnectionService.ConnectToDeviceAsync(deviceId: _currentUser.Id);
            //
            // 2. Muat profil threshold hipoksia untuk pengguna ini dari database:
            //    var profile = await ThresholdProfileRepository.GetByUserIdAsync(_currentUser.Id);
            //    - SpO2 Normal: >= 95%
            //    - SpO2 Hipoksia Ringan: 90-94%
            //    - SpO2 Hipoksia Berat: < 90% -> Trigger ALERT
            //    - Heart Rate Normal: 60-100 bpm
            //
            // 3. Mulai monitoring loop (background service)
            //    MonitoringBackgroundService.StartAsync(profile);
            // =====================================================================

            return AuthResult.Success(_currentUser, $"Selamat datang, {_currentUser.FullName}!");
        }

        /// <inheritdoc />
        public async Task<AuthResult> VerifyFaceAsync(float[] faceDescriptor)
        {
            await Task.Delay(2000);

            if (_currentUser == null)
            {
                return AuthResult.Failure("Tidak ada user yang sedang login.");
            }

            // Simulasi verifikasi wajah: kita anggap wajah valid jika tidak null
            // Pada implementasi nyata, cocokkan faceDescriptor parameter dengan _currentUser.FaceDescriptor
            if (_currentUser.IsFaceRegistered)
            {
                return AuthResult.Success(_currentUser, "Verifikasi wajah berhasil!");
            }

            return AuthResult.Failure("Wajah tidak cocok dengan akun ini.");
        }

        /// <inheritdoc />
        public async Task<AuthResult> RegisterAsync(UserModel newUser, float[] faceDescriptor)
        {
            await Task.Delay(2000);

            // Validasi: cek duplikat email
            if (_mockUsers.Any(u => u.Email.Equals(newUser.Email, StringComparison.OrdinalIgnoreCase)))
                return AuthResult.Failure("Email sudah terdaftar dalam sistem.");

            // Simpan face descriptor ke pengguna
            newUser.FaceDescriptor = faceDescriptor;
            newUser.IsFaceRegistered = true;

            // =====================================================================
            // [INTEGRASI PENYIMPANAN DATA]
            // Implementasi nyata:
            // await _userRepository.SaveAsync(newUser);
            // await _faceDescriptorStore.SaveEncryptedAsync(newUser.Id, faceDescriptor);
            // Enkripsi descriptor wajah sebelum disimpan ke database karena
            // ini merupakan data biometrik sensitif (compliance GDPR/UU PDP Indonesia).
            // =====================================================================

            _mockUsers.Add(newUser);
            _currentUser = newUser;

            return AuthResult.Success(newUser, "Akun berhasil dibuat!");
        }

        /// <inheritdoc />
        public async Task LogoutAsync()
        {
            await Task.Delay(500);
            // =====================================================================
            // [INTEGRASI SENSOR - STOP MONITORING]
            // await MonitoringBackgroundService.StopAsync();
            // await SensorConnectionService.DisconnectAsync();
            // =====================================================================
            _currentUser = null;
        }

        private static string HashPassword(string plain)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var bytes = System.Text.Encoding.UTF8.GetBytes(plain);
            return Convert.ToBase64String(sha256.ComputeHash(bytes));
        }
    }
}
