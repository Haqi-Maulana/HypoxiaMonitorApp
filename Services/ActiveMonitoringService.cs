// =============================================================================
// HypoxiaMonitor - ActiveMonitoringService.cs
// Service: Manajemen state sensor pasien yang sedang aktif secara global
// =============================================================================

using System.Collections.ObjectModel;
using HypoxiaMonitor.Models;
using HypoxiaMonitor.ViewModels;

namespace HypoxiaMonitor.Services
{
    public interface IActiveMonitoringService
    {
        ObservableCollection<PatientMock> ActivePatients { get; }
        void AddOrUpdatePatient(string userId, string name, int spo2, int hr, string status, string color);
        void RemovePatient(string userId);
    }

    public class ActiveMonitoringService : IActiveMonitoringService
    {
        public ObservableCollection<PatientMock> ActivePatients { get; } = new();

        public void AddOrUpdatePatient(string userId, string name, int spo2, int hr, string status, string color)
        {
            var existing = ActivePatients.FirstOrDefault(p => p.Id == userId);
            
            if (existing != null)
            {
                existing.SpO2 = spo2;
                existing.HeartRate = hr;
                existing.Status = status;
                existing.StatusColor = color;
                
                // Trigger property changed kalau bisa, 
                // Karena PatientMock di sini kita asumsikan sederhana,
                // untuk memicu UI update secara mudah di MAUI:
                var index = ActivePatients.IndexOf(existing);
                ActivePatients[index] = existing;
            }
            else
            {
                var initials = name.Length >= 2 ? name.Substring(0, 2).ToUpper() : "XX";
                ActivePatients.Add(new PatientMock 
                { 
                    Id = userId,
                    Name = name, 
                    SpO2 = spo2, 
                    HeartRate = hr, 
                    Status = status, 
                    StatusColor = color,
                    AvatarInitials = initials
                });
            }
        }

        public void RemovePatient(string userId)
        {
            var existing = ActivePatients.FirstOrDefault(p => p.Id == userId);
            if (existing != null)
            {
                ActivePatients.Remove(existing);
            }
        }
    }
}
