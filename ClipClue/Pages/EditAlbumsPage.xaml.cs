using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using Microsoft.EntityFrameworkCore;

namespace ClipClue.Pages {
    public partial class EditAlbumsPage : Page, INotifyPropertyChanged {
        private AppDbContext _context = new();
        private ObservableCollection<AlbumViewModel> _albumsList = new();

        public ObservableCollection<AlbumViewModel> AlbumsList {
            get => _albumsList;
            set {
                _albumsList = value;
                OnPropertyChanged(nameof(AlbumsList));
            }
        }

        public EditAlbumsPage() {
            InitializeComponent();
            this.DataContext = this;
            LoadData();
        }

        private void LoadData() {
            _context.Database.EnsureCreated();

            // Load albums along with their related songs
            _context.Albums.Include(a => a.Songs).Load();

            var dbAlbums = _context.Albums.Local.ToObservableCollection();
            _albumsList.Clear();
            foreach (var album in dbAlbums) {
                _albumsList.Add(new AlbumViewModel(album));
            }
            AlbumsItemsControl.ItemsSource = _albumsList;
            UpdateAlbumCount();
        }

        private void UpdateAlbumCount() {
            int count = _albumsList.Count;
            if (AlbumCountText != null) {
                AlbumCountText.Text = $"{count} Album{(count == 1 ? "" : "s")}";
            }
        }

        private void AddAlbumButton_Click(object sender, RoutedEventArgs e) {
            string baseTitle = "New Album";
            string uniqueTitle = baseTitle;
            int counter = 1;
            while (_context.Albums.Local.Any(a => a.Title.Equals(uniqueTitle, StringComparison.OrdinalIgnoreCase)) ||
                   _context.Albums.Any(a => a.Title.ToLower() == uniqueTitle.ToLower()) ||
                   _albumsList.Any(a => a.Title.Equals(uniqueTitle, StringComparison.OrdinalIgnoreCase))) {
                uniqueTitle = $"{baseTitle} ({counter++})";
            }

            var newAlbum = new Album { Title = uniqueTitle };
            _context.Albums.Add(newAlbum);

            var vm = new AlbumViewModel(newAlbum);
            _albumsList.Add(vm);
            UpdateAlbumCount();
        }

        private void DeleteAlbum_Click(object sender, RoutedEventArgs e) {
            if (sender is Button btn && btn.DataContext is AlbumViewModel avm) {
                if (avm.Songs.Count > 0) {
                    MessageBox.Show("Only empty albums can be deleted. Please remove or drag all songs out of this album first.", "Cannot Delete Album", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                MessageBoxResult result = MessageBox.Show($"Are you sure you want to delete empty album '{avm.Title}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result == MessageBoxResult.Yes) {
                    _context.Albums.Remove(avm.AlbumEntity);
                    _albumsList.Remove(avm);
                    UpdateAlbumCount();
                }
            }
        }

        private void SongListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
            if (sender is ListBox listBox && listBox.SelectedItem is Song song) {
                DragDrop.DoDragDrop(listBox, song, DragDropEffects.Move);
            }
        }

        private void SongListBox_Drop(object sender, DragEventArgs e) {
            if (sender is ListBox targetListBox && targetListBox.DataContext is AlbumViewModel targetAlbumVm) {
                if (e.Data.GetData(typeof(Song)) is Song draggedSong) {
                    // Find source album view model
                    AlbumViewModel? sourceAlbumVm = _albumsList.FirstOrDefault(a => a.Songs.Contains(draggedSong));

                    if (sourceAlbumVm != null && sourceAlbumVm != targetAlbumVm) {
                        sourceAlbumVm.Songs.Remove(draggedSong);
                        targetAlbumVm.Songs.Add(draggedSong);

                        // Update entity relationship
                        draggedSong.AlbumTitle = targetAlbumVm.Title;
                    }
                }
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e) {
            try {
                // Update foreign keys for any renamed albums
                foreach (var avm in _albumsList) {
                    if (avm.OriginalTitle != avm.Title) {
                        foreach (var song in avm.AlbumEntity.Songs) {
                            song.AlbumTitle = avm.Title;
                        }
                    }
                }

                _context.SaveChanges();

                // Update original titles after successful save
                foreach (var avm in _albumsList) {
                    avm.OriginalTitle = avm.Title;
                }

                MessageBox.Show("Album changes saved successfully!", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Information);
            } catch (Exception ex) {
                MessageBox.Show($"Error saving changes: {ex.Message}", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e) {
            _context.Dispose();
            NavigationService.GoBack();
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e) {
            try {
                if (_context != null) {
                    _context.ChangeTracker.Clear();
                    _context.Dispose();
                }
            } catch { }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public class AlbumViewModel : INotifyPropertyChanged {
        private Album _album;
        public Album AlbumEntity => _album;

        public string OriginalTitle { get; set; }

        public string Title {
            get => _album.Title;
            set {
                if (_album.Title != value) {
                    _album.Title = value;
                    OnPropertyChanged(nameof(Title));
                }
            }
        }

        public ObservableCollection<Song> Songs { get; set; }

        public AlbumViewModel(Album album) {
            _album = album;
            OriginalTitle = album.Title;
            Songs = new ObservableCollection<Song>(album.Songs ?? new List<Song>());
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}