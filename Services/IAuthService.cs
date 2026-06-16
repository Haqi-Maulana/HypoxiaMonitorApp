// =============================================================================
// HypoxiaMonitor - IAuthService.cs & MockAuthService.cs
// Service: Kontrak dan implementasi mock untuk autentikasi pengguna
// =============================================================================

using HypoxiaMonitor.Models;

namespace HypoxiaMonitor.Services
{
    /// <summary>
    /// Interface kontrak untuk semua operasi autentikasi.
    /// Implementasi nyata akan terhubung ke REST API / Firebase / SQLite lokal.
    /// </summary>
    public interface IAuthService
    {
        Task<AuthResult> LoginWithEmailPasswordAsync(string email, string password);
        /// <summary>
        /// Memverifikasi wajah pengguna saat ini (2-Step Verification).
        /// </summary>
        Task<AuthResult> VerifyFaceAsync(float[] faceDescriptor);
        Task<AuthResult> RegisterAsync(UserModel newUser, float[] faceDescriptor);
        Task LogoutAsync();
        UserModel? CurrentUser { get; }
    }
}
