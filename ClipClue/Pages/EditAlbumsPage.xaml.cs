using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Windows.Media.Imaging;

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

        private void AutoSave() {
            try {
                _context.SaveChanges();
            } catch (Exception ex) {
                MessageBox.Show($"Error auto-saving changes: {ex.Message}", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Error);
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
            AutoSave();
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
                    AutoSave();
                }
            }
        }

        private void ChangeAlbumCover_Click(object sender, MouseButtonEventArgs e) {
            if (sender is FrameworkElement fe && fe.DataContext is AlbumViewModel avm) {
                Microsoft.Win32.OpenFileDialog dlg = new() {
                    Filter = "Image Files (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
                };

                if (dlg.ShowDialog() == true) {
                    try {
                        SaveAlbumCover(_context, avm.AlbumEntity, null, dlg.FileName);
                        avm.CoverImagePath = avm.AlbumEntity.CoverImagePath;
                        AutoSave();
                    } catch (Exception ex) {
                        MessageBox.Show($"Error saving image: {ex.Message}", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private static void SaveAlbumCover(AppDbContext context, Album album, byte[]? coverBytes, string? sourceFilePath = null) {
            string coversDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AlbumCovers");
            Directory.CreateDirectory(coversDir);

            foreach (var existingFile in Directory.GetFiles(coversDir, $"{album.Id}.*")) {
                try { File.Delete(existingFile); } catch { }
            }

            string extension = ".jpg";
            if (!string.IsNullOrEmpty(sourceFilePath)) {
                extension = Path.GetExtension(sourceFilePath);
                if (string.IsNullOrEmpty(extension)) extension = ".jpg";
            }

            string fileName = $"{album.Id}{extension}";
            string fullPath = Path.Combine(coversDir, fileName);

            if (coverBytes != null && coverBytes.Length > 0) {
                File.WriteAllBytes(fullPath, coverBytes);
            } else if (!string.IsNullOrEmpty(sourceFilePath)) {
                File.Copy(sourceFilePath, fullPath, true);
            }

            album.CoverImagePath = fullPath;
            context.SaveChanges();
        }

        private void SongListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
            if (sender is ListBox listBox && listBox.SelectedItem is Song song) {
                DragDrop.DoDragDrop(listBox, song, DragDropEffects.Move);
            }
        }

        private void SongListBox_DragEnter(object sender, DragEventArgs e) {
            if (sender is ListBox listBox) {
                // Live view highlight when a dragged item enters the list box area
                listBox.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EEF2FF"));
                listBox.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4F46E5"));
                listBox.BorderThickness = new Thickness(2);
            }
        }

        private void SongListBox_DragLeave(object sender, DragEventArgs e) {
            if (sender is ListBox listBox) {
                // Revert highlight when item leaves list box area
                listBox.Background = Brushes.White;
                listBox.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E5E7EB"));
                listBox.BorderThickness = new Thickness(1);
            }
        }

        private void SongListBox_DragOver(object sender, DragEventArgs e) {
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        private void SongListBox_Drop(object sender, DragEventArgs e) {
            if (sender is ListBox targetListBox && targetListBox.DataContext is AlbumViewModel targetAlbumVm) {
                // Reset styling back to normal
                SongListBox_DragLeave(targetListBox, e);

                if (e.Data.GetData(typeof(Song)) is Song draggedSong) {
                    // Find source album view model
                    AlbumViewModel? sourceAlbumVm = _albumsList.FirstOrDefault(a => a.Songs.Contains(draggedSong));

                    if (sourceAlbumVm != null && sourceAlbumVm != targetAlbumVm) {
                        sourceAlbumVm.Songs.Remove(draggedSong);
                        targetAlbumVm.Songs.Add(draggedSong);

                        // Update entity relationship using AlbumId
                        draggedSong.AlbumId = targetAlbumVm.Id;

                        // Auto-save changes when an item has been moved
                        AutoSave();
                    }
                }
            }
        }

        private void AlbumTitle_LostFocus(object sender, RoutedEventArgs e) {
            if (sender is TextBox textBox && textBox.DataContext is AlbumViewModel avm) {
                if (avm.Title != avm.OriginalTitle) {
                    avm.OriginalTitle = avm.Title;
                    // Auto-save changes when title has finished being changed
                    AutoSave();
                }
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

        public int Id => _album.Id;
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

        public string? CoverImagePath {
            get => _album.CoverImagePath;
            set {
                // Allow triggering property changed even if path string is identical (useful when overwriting the same ID file)
                _album.CoverImagePath = value;
                OnPropertyChanged(nameof(CoverImagePath));
                OnPropertyChanged(nameof(CoverImageSource));
            }
        }

        public ImageSource? CoverImageSource {
            get {
                if (string.IsNullOrEmpty(_album.CoverImagePath) || !File.Exists(_album.CoverImagePath)) return null;
                try {
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;

                    // Use a FileStream to load bytes into memory and release the lock immediately, bypassing URI caching
                    using (var stream = new FileStream(_album.CoverImagePath, FileMode.Open, FileAccess.Read, FileShare.Read)) {
                        image.StreamSource = stream;
                        image.EndInit();
                    }
                    image.Freeze();
                    return image;
                } catch {
                    return null;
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