// =============================================================================
// HypoxiaMonitor - UserModel.cs
// Model: Representasi data pengguna dalam aplikasi
// =============================================================================

namespace HypoxiaMonitor.Models
{
    /// <summary>
    /// Enum untuk mendefinisikan peran pengguna dalam sistem.
    /// - Admin: Tenaga Medis / Peneliti yang mengelola data dan konfigurasi sensor.
    /// - User : Pasien / Subjek Pantau yang datanya dimonitor.
    /// </summary>
    public enum UserRole
    {
        Admin, // Tenaga Medis / Peneliti
        User   // Pasien / Subjek Pantau
    }

    /// <summary>
    /// Model data utama pengguna.
    /// Properti FaceDescriptor digunakan sebagai placeholder untuk menyimpan
    /// vektor hasil ekstraksi fitur wajah dari library face recognition.
    /// </summary>
    public class UserModel
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public UserRole Role { get; set; } = UserRole.User;

        // =====================================================================
        // [INTEGRASI FACE RECOGNITION]
        // FaceDescriptor: Menyimpan representasi vektor wajah (face embedding)
        // hasil dari model ML (misalnya FaceNet, ArcFace, atau MediaPipe).
        // Pada implementasi nyata, array ini akan diisi oleh FaceRecognitionService
        // dan dibandingkan pada proses login menggunakan cosine similarity / euclidean distance.
        // =====================================================================
        public float[]? FaceDescriptor { get; set; }
        public bool IsFaceRegistered { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginAt { get; set; }
    }
}
