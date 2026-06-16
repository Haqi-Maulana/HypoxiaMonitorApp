// =============================================================================
// HypoxiaMonitor - AuthResult.cs
// Model: Hasil autentikasi yang dikembalikan oleh service
// =============================================================================

namespace HypoxiaMonitor.Models
{
    /// <summary>
    /// Encapsulates the result of any authentication operation (Login / Register).
    /// Digunakan agar ViewModel tidak perlu bergantung pada exception handling
    /// untuk menentukan keberhasilan operasi.
    /// </summary>
    public class AuthResult
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public UserModel? User { get; set; }

        // Hasil verifikasi wajah (confidence score 0.0 - 1.0)
        // 1.0 = wajah identik, 0.0 = wajah berbeda
        public double FaceMatchScore { get; set; }

        public static AuthResult Success(UserModel user, string message = "Berhasil") =>
            new() { IsSuccess = true, Message = message, User = user };

        public static AuthResult Failure(string message) =>
            new() { IsSuccess = false, Message = message };
    }
}
