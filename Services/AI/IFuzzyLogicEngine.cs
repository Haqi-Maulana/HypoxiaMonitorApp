// =============================================================================
// HypoxiaMonitor - IFuzzyLogicEngine.cs
// Interface: Kontrak untuk Fuzzy Logic Engine
// =============================================================================
// KONSEP FUZZY LOGIC:
// - Fuzzy Logic digunakan untuk klasifikasi kondisi medis pasien
// - Tidak seperti logika biasa (0 atau 1), fuzzy menghasilkan derajat keanggotaan (0.0–1.0)
// - Contoh: SpO2=89 bukan sepenuhnya "Hipoksia" atau "Warning", melainkan
//   40% Hipoksia dan 60% Warning → diambil yang dominan
// =============================================================================

namespace HypoxiaMonitor.Services.AI
{
    /// <summary>
    /// Hasil klasifikasi kondisi medis dari Fuzzy Logic Engine
    /// </summary>
    public class FuzzyResult
    {
        /// <summary>Label kondisi akhir: NORMAL, WARNING, atau HIPOKSIA</summary>
        public string StatusLabel { get; set; } = "NORMAL";

        /// <summary>Skor risiko gabungan (0.0 = aman, 1.0 = hipoksia berat)</summary>
        public double RiskScore { get; set; } = 0.0;

        /// <summary>Derajat keanggotaan ke kategori NORMAL (0.0–1.0)</summary>
        public double MembershipNormal { get; set; } = 0.0;

        /// <summary>Derajat keanggotaan ke kategori WARNING (0.0–1.0)</summary>
        public double MembershipWarning { get; set; } = 0.0;

        /// <summary>Derajat keanggotaan ke kategori HIPOKSIA (0.0–1.0)</summary>
        public double MembershipHypoxia { get; set; } = 0.0;

        /// <summary>Warna hex untuk status ini</summary>
        public string StatusColor { get; set; } = "#00E676";

        /// <summary>Penjelasan teks hasil analisis Fuzzy</summary>
        public string Description { get; set; } = string.Empty;
    }

    /// <summary>
    /// Interface untuk Fuzzy Logic Engine - klasifikasi kondisi hipoksia pasien
    /// berdasarkan nilai SpO2 dan Heart Rate menggunakan membership function trapezoidal.
    /// </summary>
    public interface IFuzzyLogicEngine
    {
        /// <summary>
        /// Mengklasifikasikan kondisi pasien berdasarkan nilai SpO2 dan Heart Rate.
        /// Menggunakan Mamdani Fuzzy Inference System dengan membership trapezoidal.
        /// </summary>
        /// <param name="spo2">Nilai saturasi oksigen darah (70–100%)</param>
        /// <param name="heartRate">Detak jantung per menit (30–200 BPM)</param>
        /// <returns>FuzzyResult berisi label, skor risiko, dan derajat keanggotaan</returns>
        FuzzyResult Classify(int spo2, int heartRate);
    }
}
