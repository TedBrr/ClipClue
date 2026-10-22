using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using Microsoft.EntityFrameworkCore;

namespace ClipClue.Pages {
    public partial class EditSongsPage : Page, INotifyPropertyChanged {
        private AppDbContext _context = new();
        private ObservableCollection<Album> _albumsList = new();

        public ObservableCollection<Album> AlbumsList {
            get => _albumsList;
            set {
                _albumsList = value;
                OnPropertyChanged(nameof(AlbumsList));
            }
        }

        public EditSongsPage() {
            InitializeComponent();
            this.DataContext = this;

            // Load database and data when the page is instantiated
            _context.Database.EnsureCreated();

            _context.Albums.Load();
            AlbumsList = _context.Albums.Local.ToObservableCollection();

            _context.Songs.Load();
            SongsDataGrid.ItemsSource = _context.Songs.Local.ToObservableCollection();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e) {
            _context.SaveChanges();
            MessageBox.Show("Changes saved successfully!", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BackButton_Click(object sender, RoutedEventArgs e) {
            _context?.Dispose();
            NavigationService.GoBack();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        private void SongsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            _context.Database.EnsureCreated();

            _context.Albums.Load();
            AlbumsList = _context.Albums.Local.ToObservableCollection();

            _context.Songs.Load();
            SongsDataGrid.ItemsSource = _context.Songs.Local.ToObservableCollection();
        }
    }
}