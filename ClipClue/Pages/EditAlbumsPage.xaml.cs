using ClipClue.Pages.Settings;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ClipClue.Pages {
    public partial class EditAlbumsPage : Page, INotifyPropertyChanged {
        private AppDbContext _context = new();
        private ObservableCollection<AlbumViewModel> _albumsList = new();

        private Point? _dragStartPoint = null;
        private Track? _draggedTrack = null;

        public ObservableCollection<AlbumViewModel> AlbumsList {
            get => _albumsList;
            set {
                _albumsList = value;
                OnPropertyChanged(nameof(AlbumsList));
            }
        }

        private SettingsManager _settingsManager;

        public EditAlbumsPage() : this(new SettingsManager()) { }

        public EditAlbumsPage(SettingsManager settingsManager)
        {
            InitializeComponent();
            _settingsManager = settingsManager;
            this.DataContext = this;
            LoadData();
        }

        private void LoadData() {
            _context.Database.EnsureCreated();
            _context.Albums.Include(a => a.Tracks).Load();

            var dbAlbums = _context.Albums.Local.ToObservableCollection();
            _albumsList.Clear();
            foreach (var album in dbAlbums) {
                _albumsList.Add(new AlbumViewModel(album));
            }

            UpdateAlbumCount();

            if (_albumsList.Count > 0) {
                AlbumsListBox.SelectedIndex = 0;
            }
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
                MessageBox.Show($"Error saving changes: {ex.Message}", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Error);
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

            AlbumsListBox.SelectedItem = vm;
        }

        private void DeleteAlbum_Click(object sender, RoutedEventArgs e) {
            AlbumViewModel? avm = (sender as Button)?.DataContext as AlbumViewModel ?? AlbumsListBox.SelectedItem as AlbumViewModel;

            if (avm != null) {
                // If the album has tracks, prompt the user for confirmation
                if (avm.Tracks.Count > 0) {
                    MessageBoxResult result = MessageBox.Show(
                        $"This album contains {avm.Tracks.Count} track(s). Deleting '{avm.Title}' will also delete all the track(s) inside it. Are you sure you want to proceed?",
                        "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                    if (result != MessageBoxResult.Yes) {
                        return;
                    }
                }

                // Delete associated tracks
                foreach (var track in avm.Tracks.ToList()) {
                    _context.Tracks.Remove(track);
                }

                // Delete the album entity from database context
                _context.Albums.Remove(avm.AlbumEntity);

                // Clean up locally stored album cover file from disk
                try {
                    string coversDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AlbumCovers");
                    if (Directory.Exists(coversDir)) {
                        foreach (var existingFile in Directory.GetFiles(coversDir, $"{avm.Id}.*")) {
                            File.Delete(existingFile);
                        }
                    }
                } catch { }

                _albumsList.Remove(avm);
                UpdateAlbumCount();
                AutoSave();

                if (_albumsList.Count > 0) {
                    AlbumsListBox.SelectedIndex = 0;
                }
            }
        }

        private void ChangeAlbumCover_Click(object sender, MouseButtonEventArgs e) {
            if ((sender as FrameworkElement)?.DataContext is AlbumViewModel avm) {
                Microsoft.Win32.OpenFileDialog dlg = new() {
                    Filter = "Image Files (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
                };

                if (dlg.ShowDialog() == true) {
                    try {
                        SaveAlbumCover(_context, avm.AlbumEntity, null, dlg.FileName);
                        avm.CoverImagePath = avm.AlbumEntity.CoverImagePath;
                        AutoSave();
                    } catch (Exception ex) {
                        MessageBox.Show($"Error saving cover image: {ex.Message}", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Error);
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

        // --- Track Drag & Drop Handlers ---

        private void TrackListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
            if (sender is ListBox listBox) {
                var container = FindVisualParent<ListBoxItem>((DependencyObject)e.OriginalSource);
                if (container != null && listBox.ItemContainerGenerator.ItemFromContainer(container) is Track track) {

                    // Check if the click is on the CheckBox itself or its wrapper area
                    bool isCheckboxClick = FindVisualParent<CheckBox>((DependencyObject)e.OriginalSource) != null ||
                                           FindVisualParentByName<Border>((DependencyObject)e.OriginalSource, "CheckboxContainer") != null;

                    // If it's NOT a checkbox click and the track is already selected,
                    // prevent the ListBox from clearing the multi-selection so dragging works.
                    if (!isCheckboxClick && listBox.SelectedItems.Contains(track)) {
                        e.Handled = true;
                    }

                    _dragStartPoint = e.GetPosition(listBox);
                    _draggedTrack = track;
                } else {
                    _dragStartPoint = null;
                    _draggedTrack = null;
                }
            }
        }

        private static T? FindVisualParentByName<T>(DependencyObject? child, string name) where T : FrameworkElement {
            while (child != null) {
                if (child is T typed && typed.Name == name) return typed;
                child = VisualTreeHelper.GetParent(child);
            }
            return null;
        }

        private void TrackListBox_PreviewMouseMove(object sender, MouseEventArgs e) {
            if (_dragStartPoint != null && _draggedTrack != null && sender is ListBox listBox) {
                Point currentPosition = e.GetPosition(listBox);

                if (Math.Abs(currentPosition.X - _dragStartPoint.Value.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(currentPosition.Y - _dragStartPoint.Value.Y) > SystemParameters.MinimumVerticalDragDistance) {

                    var trackToDrag = _draggedTrack;
                    _dragStartPoint = null;
                    _draggedTrack = null;

                    // Collect all selected tracks if the dragged item is part of the selection, otherwise drag just that item
                    List<Track> tracksToDrag;
                    if (listBox.SelectedItems.Contains(trackToDrag)) {
                        tracksToDrag = listBox.SelectedItems.Cast<Track>().ToList();
                    } else {
                        tracksToDrag = new List<Track> { trackToDrag };
                    }

                    DragDrop.DoDragDrop(listBox, tracksToDrag, DragDropEffects.Move);
                }
            }
        }

        private void TrackListBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e) {
            _dragStartPoint = null;
            _draggedTrack = null;
        }

        private void TrackListBox_DragEnter(object sender, DragEventArgs e) {
            if (sender is ListBox listBox) {
                listBox.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EEF2FF"));
                listBox.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6366F1"));
            }
        }

        private void TrackListBox_DragLeave(object sender, DragEventArgs e) {
            if (sender is ListBox listBox) {
                listBox.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8FAFC"));
                listBox.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E2E8F0"));
            }
        }

        private void TrackListBox_DragOver(object sender, DragEventArgs e) {
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        private void TrackListBox_Drop(object sender, DragEventArgs e) {
            if (sender is ListBox targetListBox && targetListBox.DataContext is AlbumViewModel targetAlbumVm) {
                TrackListBox_DragLeave(targetListBox, e);

                if (e.Data.GetData(typeof(List<Track>)) is List<Track> draggedTracks) {
                    bool changed = false;
                    foreach (var draggedTrack in draggedTracks) {
                        AlbumViewModel? sourceAlbumVm = _albumsList.FirstOrDefault(a => a.Tracks.Contains(draggedTrack));
                        if (sourceAlbumVm != null && sourceAlbumVm != targetAlbumVm) {
                            sourceAlbumVm.Tracks.Remove(draggedTrack);
                            targetAlbumVm.Tracks.Add(draggedTrack);
                            draggedTrack.AlbumId = targetAlbumVm.Id;
                            changed = true;
                        }
                    }
                    if (changed) {
                        AutoSave();
                    }
                } else if (e.Data.GetData(typeof(Track)) is Track draggedTrack) {
                    AlbumViewModel? sourceAlbumVm = _albumsList.FirstOrDefault(a => a.Tracks.Contains(draggedTrack));
                    if (sourceAlbumVm != null && sourceAlbumVm != targetAlbumVm) {
                        sourceAlbumVm.Tracks.Remove(draggedTrack);
                        targetAlbumVm.Tracks.Add(draggedTrack);
                        draggedTrack.AlbumId = targetAlbumVm.Id;
                        AutoSave();
                    }
                }
            }
        }

        // --- Sidebar Album Drag & Drop Handlers (Using IsDragOver Property) ---

        private void AlbumItem_DragEnter(object sender, DragEventArgs e) {
            if (sender is ListBoxItem item && item.DataContext is AlbumViewModel avm) {
                avm.IsDragOver = true;
            }
        }

        private void AlbumItem_DragLeave(object sender, DragEventArgs e) {
            if (sender is ListBoxItem item && item.DataContext is AlbumViewModel avm) {
                avm.IsDragOver = false;
            }
        }

        private void AlbumItem_DragOver(object sender, DragEventArgs e) {
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        private void AlbumItem_Drop(object sender, DragEventArgs e) {
            if (sender is ListBoxItem item && item.DataContext is AlbumViewModel targetAlbumVm) {
                targetAlbumVm.IsDragOver = false;

                if (e.Data.GetData(typeof(List<Track>)) is List<Track> draggedTracks) {
                    bool changed = false;
                    foreach (var draggedTrack in draggedTracks) {
                        AlbumViewModel? sourceAlbumVm = _albumsList.FirstOrDefault(a => a.Tracks.Contains(draggedTrack));
                        if (sourceAlbumVm != null && sourceAlbumVm != targetAlbumVm) {
                            sourceAlbumVm.Tracks.Remove(draggedTrack);
                            targetAlbumVm.Tracks.Add(draggedTrack);
                            draggedTrack.AlbumId = targetAlbumVm.Id;
                            changed = true;
                        }
                    }
                    if (changed) {
                        AutoSave();
                    }
                } else if (e.Data.GetData(typeof(Track)) is Track draggedTrack) {
                    AlbumViewModel? sourceAlbumVm = _albumsList.FirstOrDefault(a => a.Tracks.Contains(draggedTrack));
                    if (sourceAlbumVm != null && sourceAlbumVm != targetAlbumVm) {
                        sourceAlbumVm.Tracks.Remove(draggedTrack);
                        targetAlbumVm.Tracks.Add(draggedTrack);
                        draggedTrack.AlbumId = targetAlbumVm.Id;
                        AutoSave();
                    }
                }
            }
        }

        private static T? FindVisualParent<T>(DependencyObject? child) where T : DependencyObject {
            while (child != null) {
                if (child is T typed) return typed;
                child = VisualTreeHelper.GetParent(child);
            }
            return null;
        }

        private void AlbumTitle_LostFocus(object sender, RoutedEventArgs e) {
            if (sender is TextBox textBox && textBox.DataContext is AlbumViewModel avm) {
                if (avm.Title != avm.OriginalTitle) {
                    avm.OriginalTitle = avm.Title;
                    AutoSave();
                }
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e) {
            _context.Dispose();
            NavigationService?.GoBack();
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

        private bool _isDragOver;
        public bool IsDragOver {
            get => _isDragOver;
            set {
                if (_isDragOver != value) {
                    _isDragOver = value;
                    OnPropertyChanged(nameof(IsDragOver));
                }
            }
        }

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
                    image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.UriSource = new Uri(_album.CoverImagePath, UriKind.Absolute);
                    image.EndInit();
                    image.Freeze();
                    return image;
                } catch {
                    return null;
                }
            }
        }

        public ObservableCollection<Track> Tracks { get; set; }

        public AlbumViewModel(Album album) {
            _album = album;
            OriginalTitle = album.Title;
            Tracks = new ObservableCollection<Track>(album.Tracks ?? new List<Track>());
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}