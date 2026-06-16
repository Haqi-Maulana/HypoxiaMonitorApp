// =============================================================================
// HypoxiaMonitor - IFaceRecognitionService.cs
// Interface: Kontrak untuk layanan Face Recognition
// =============================================================================

namespace HypoxiaMonitor.Services
{
    /// <summary>
    /// Enum status hasil pemindaian wajah
    /// </summary>
    public enum FaceScanStatus
    {
        Idle,           // Belum ada aksi
        Scanning,       // Sedang memindai
        FaceDetected,   // Wajah terdeteksi, memproses...
        Success,        // Pemindaian berhasil
        Failed,         // Wajah tidak terdeteksi / error
        NoFace,         // Tidak ada wajah dalam frame
        MultipleFaces   // Lebih dari satu wajah terdeteksi (tidak valid)
    }

    /// <summary>
    /// Interface yang mendefinisikan kontrak untuk semua operasi face recognition.
    /// Pisahkan interface ini agar mudah di-mock saat unit testing
    /// dan mudah diganti dengan implementasi library yang berbeda (MediaPipe, ML.NET, dll).
    /// </summary>
    public interface IFaceRecognitionService
    {
        /// <summary>
        /// Memulai sesi kamera dan mendeteksi wajah dalam frame secara real-time.
        /// </summary>
        /// <param name="onStatusChanged">Callback dipanggil setiap kali status berubah.</param>
        /// <returns>True jika kamera berhasil diinisialisasi.</returns>
        Task<bool> StartCameraAsync(Action<FaceScanStatus> onStatusChanged);

        /// <summary>
        /// Menghentikan sesi kamera.
        /// </summary>
        Task StopCameraAsync();

        /// <summary>
        /// Mengambil gambar wajah saat ini dan mengekstrak face descriptor (embedding).
        /// Descriptor ini yang akan disimpan ke database saat register.
        /// </summary>
        /// <returns>Array float yang merepresentasikan vektor wajah.</returns>
        Task<float[]?> CaptureFaceDescriptorAsync();

        /// <summary>
        /// Membandingkan dua face descriptor menggunakan Euclidean Distance / Cosine Similarity.
        /// </summary>
        /// <param name="descriptor1">Face descriptor pengguna yang login.</param>
        /// <param name="descriptor2">Face descriptor yang tersimpan di database.</param>
        /// <param name="threshold">Ambang batas kecocokan (default: 0.6 untuk FaceNet).</param>
        /// <returns>Tuple berisi: isMatch (bool) dan confidence score (0.0 - 1.0).</returns>
        (bool isMatch, double confidence) CompareFaceDescriptors(float[] descriptor1, float[] descriptor2, double threshold = 0.6);
    }
}
