// =============================================================================
// HypoxiaMonitor - IAnnPredictor.cs
// Interface: Kontrak untuk Artificial Neural Network Predictor
// =============================================================================
// KONSEP ANN:
// - Feedforward Neural Network 3 layer:
//   INPUT LAYER  : SpO2 ternormalisasi, HeartRate ternormalisasi, 
//                  tren SpO2 (delta terakhir), tren HR (delta terakhir)
//   HIDDEN LAYER : 6 neuron dengan aktivasi Sigmoid
//   OUTPUT LAYER : 1 neuron (prediksi risiko 0.0–1.0 dalam 5 menit ke depan)
//
// - Weights di-hardcode berdasarkan domain knowledge medis:
//   SpO2 rendah dan turun = risiko tinggi
//   HR ekstrem dan berubah = risiko naik
// =============================================================================

namespace HypoxiaMonitor.Services.AI
{
    /// <summary>
    /// Hasil prediksi ANN untuk kondisi pasien ke depan
    /// </summary>
    public class AnnPrediction
    {
        /// <summary>Nilai risiko prediksi (0.0 = aman, 1.0 = kritis)</summary>
        public double RiskScore { get; set; }

        /// <summary>Label prediksi: AMAN, PERLU PERHATIAN, atau KRITIS</summary>
        public string PredictionLabel { get; set; } = "AMAN";

        /// <summary>Tingkat kepercayaan prediksi (0–100%)</summary>
        public double Confidence { get; set; }

        /// <summary>Warna hex untuk label prediksi</summary>
        public string LabelColor { get; set; } = "#00E676";

        /// <summary>Penjelasan teks prediksi ANN</summary>
        public string Description { get; set; } = string.Empty;
    }

    /// <summary>
    /// Interface untuk Artificial Neural Network Predictor.
    /// Memprediksi risiko kondisi pasien 5 menit ke depan berdasarkan
    /// history data SpO2 dan HeartRate menggunakan feedforward neural network.
    /// </summary>
    public interface IAnnPredictor
    {
        /// <summary>
        /// Memprediksi kondisi pasien ke depan menggunakan ANN
        /// berdasarkan history pembacaan sensor terbaru.
        /// </summary>
        /// <param name="spo2History">List history nilai SpO2 (terbaru di akhir)</param>
        /// <param name="hrHistory">List history nilai HeartRate (terbaru di akhir)</param>
        /// <returns>AnnPrediction berisi prediksi risiko dan labelnya</returns>
        AnnPrediction Predict(IList<int> spo2History, IList<int> hrHistory);
    }
}
