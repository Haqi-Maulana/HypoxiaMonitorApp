// =============================================================================
// HypoxiaMonitor - INlpCommandEngine.cs
// Interface: Kontrak untuk NLP Command Engine
// =============================================================================
// KONSEP NLP:
// - NLP (Natural Language Processing) di sini menggunakan pendekatan
//   Rule-Based / Keyword Extraction (tanpa ML model eksternal)
// - Admin mengetik perintah dalam bahasa alami (Indonesia)
//   Contoh: "cek kondisi pasien", "tampilkan data monitoring", "reset threshold"
// - Sistem mengekstrak intent dan entitas dari teks tersebut
// - BYPASS SECURITY: Setiap perintah NLP yang bersifat kritis (aksi data)
//   wajib divalidasi dengan verifikasi wajah (Face Recognition) terlebih dahulu
//   → ini disebut "NLP Bypass Scheme" / Skema Bypass NLP via Face Recog
// =============================================================================

namespace HypoxiaMonitor.Services.AI
{
    /// <summary>Enum intent/tujuan perintah NLP yang dikenali sistem</summary>
    public enum NlpIntent
    {
        Unknown,            // Perintah tidak dikenali
        CheckPatientStatus, // "cek kondisi pasien X"
        ShowMonitoringData, // "tampilkan data monitoring"
        GetSummary,         // "ringkasan kondisi" / "summary"
        ResetThreshold,     // "reset threshold" → butuh bypass
        ExportData,         // "ekspor data" → butuh bypass
        ForceSave,          // "simpan data sekarang" → butuh bypass
        Help,               // "bantuan" / "perintah apa saja"
    }

    /// <summary>
    /// Hasil parsing perintah NLP
    /// </summary>
    public class NlpParseResult
    {
        /// <summary>Intent/tujuan yang terdeteksi</summary>
        public NlpIntent Intent { get; set; } = NlpIntent.Unknown;

        /// <summary>Tingkat keyakinan pengenalan intent (0.0–1.0)</summary>
        public double Confidence { get; set; } = 0.0;

        /// <summary>Entitas yang diekstrak (misalnya nama pasien)</summary>
        public string? Entity { get; set; }

        /// <summary>Apakah perintah ini memerlukan verifikasi wajah (Face Bypass)?</summary>
        public bool RequiresFaceVerification { get; set; } = false;

        /// <summary>Respons teks yang akan ditampilkan ke pengguna</summary>
        public string ResponseText { get; set; } = string.Empty;
    }

    /// <summary>
    /// Interface NLP Command Engine — memproses perintah bahasa alami dari Admin
    /// dan mengimplementasikan Skema Bypass (verifikasi wajah sebelum aksi kritis).
    /// </summary>
    public interface INlpCommandEngine
    {
        /// <summary>
        /// Mem-parse perintah teks dan mengidentifikasi intent + entitas.
        /// </summary>
        /// <param name="input">Teks perintah dari pengguna</param>
        /// <returns>NlpParseResult berisi intent, entitas, dan flag bypass</returns>
        NlpParseResult Parse(string input);

        /// <summary>
        /// Mengeksekusi intent yang sudah terverifikasi (setelah bypass wajah jika diperlukan).
        /// </summary>
        /// <param name="intent">Intent yang akan dieksekusi</param>
        /// <param name="entity">Entitas opsional (nama pasien, dll)</param>
        /// <returns>Teks respons hasil eksekusi</returns>
        string Execute(NlpIntent intent, string? entity = null);
    }
}
