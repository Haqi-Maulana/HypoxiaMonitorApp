// =============================================================================
// HypoxiaMonitor - BaseViewModel.cs
// ViewModel: Kelas dasar MVVM dengan implementasi INotifyPropertyChanged
// =============================================================================

using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace HypoxiaMonitor.ViewModels
{
    /// <summary>
    /// Kelas dasar untuk semua ViewModel.
    /// Mengimplementasikan INotifyPropertyChanged untuk data binding dua arah (two-way binding)
    /// antara View (XAML) dan ViewModel.
    /// </summary>
    public abstract class BaseViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private bool _isBusy;
        private string _title = string.Empty;

        /// <summary>
        /// Menandakan apakah ada operasi async yang sedang berjalan.
        /// Digunakan untuk mengontrol ActivityIndicator dan mengnonaktifkan tombol.
        /// </summary>
        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        /// <summary>
        /// Judul halaman (opsional, berguna untuk NavigationBar).
        /// </summary>
        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        /// <summary>
        /// Helper method untuk mengeset properti dan memicu notifikasi perubahan.
        /// Menghindari boilerplate code pada setiap setter properti.
        /// </summary>
        protected bool SetProperty<T>(ref T backingField, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(backingField, value))
                return false;

            backingField = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Implementasi ICommand yang menerima Action dan optional predicate.
    /// Digunakan untuk menghubungkan tombol di XAML dengan method di ViewModel
    /// tanpa dependency pada framework MVVM eksternal (Community Toolkit / Prism).
    /// </summary>
    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

        public void Execute(object? parameter) => _execute();

        /// <summary>
        /// Memicu evaluasi ulang CanExecute, memperbarui status enabled/disabled tombol.
        /// Panggil ini setelah properti yang memengaruhi CanExecute berubah.
        /// </summary>
        public void RaiseCanExecuteChanged() =>
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// RelayCommand versi async untuk operasi asinkron (network, database, sensor).
    /// </summary>
    public class AsyncRelayCommand : ICommand
    {
        private readonly Func<Task> _execute;
        private readonly Func<bool>? _canExecute;
        private bool _isExecuting;

        public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) => !_isExecuting && (_canExecute?.Invoke() ?? true);

        public async void Execute(object? parameter)
        {
            if (!CanExecute(parameter)) return;

            _isExecuting = true;
            RaiseCanExecuteChanged();

            try
            {
                await _execute();
            }
            finally
            {
                _isExecuting = false;
                RaiseCanExecuteChanged();
            }
        }

        public void RaiseCanExecuteChanged() =>
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
