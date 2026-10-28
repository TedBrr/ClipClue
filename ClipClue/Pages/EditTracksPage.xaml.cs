using ClipClue.Pages.Settings;
using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Navigation;
using System.Windows.Threading;

namespace ClipClue.Pages {
    public partial class EditTracksPage : Page, INotifyPropertyChanged {
        private AppDbContext _context = new();
        private ObservableCollection<Album> _albumsList = new();
        private DispatcherTimer? _clipPlaybackTimer;
        private CollectionViewSource? _tracksViewSource;

        // NAudio components for in-memory playback
        private WaveOut? _waveOut;
        private Mp3FileReader? _mp3Reader;
        private MemoryStream? _audioStream;

        //---------------------------------

        public ObservableCollection<Album> AlbumsList {
            get => _albumsList;
            set {
                _albumsList = value;
                OnPropertyChanged(nameof(AlbumsList));
            }
        }

        private SettingsManager _settingsManager;
        public EditTracksPage() : this(new SettingsManager()) { }

        public EditTracksPage(SettingsManager settingsManager) {
            InitializeComponent();
            _settingsManager = settingsManager;
            this.DataContext = this;

            // Load database and data when the page is instantiated
            _context.Database.EnsureCreated();

            _context.Albums.Load();
            AlbumsList = _context.Albums.Local.ToObservableCollection();

            // Load tracks metadata and attach to CollectionViewSource for live search filtering
            _context.Tracks.Load();

            _tracksViewSource = new CollectionViewSource {
                Source = _context.Tracks.Local.ToObservableCollection()
            };

            _tracksViewSource.View.Filter = item => {
                if (item is not Track track) return false;
                if (string.IsNullOrWhiteSpace(SearchTextBox.Text)) return true;

                string query = SearchTextBox.Text.Trim();
                bool matchesTitle = track.Title != null && track.Title.Contains(query, StringComparison.OrdinalIgnoreCase);

                bool matchesAlbum = false;
                if (track.AlbumId.HasValue) {
                    var album = _context.Albums.Local.FirstOrDefault(a => a.Id == track.AlbumId.Value)
                             ?? _context.Albums.FirstOrDefault(a => a.Id == track.AlbumId.Value);
                    if (album != null && album.Title != null) {
                        matchesAlbum = album.Title.Contains(query, StringComparison.OrdinalIgnoreCase);
                    }
                }

                return matchesTitle || matchesAlbum;
            };

            TracksItemsControl.ItemsSource = _tracksViewSource.View;
            UpdateTrackCount();
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e) {
            // Show or hide the clear 'X' button based on whether text is present
            if (ClearSearchButton != null) {
                ClearSearchButton.Visibility = string.IsNullOrEmpty(SearchTextBox.Text)
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }

            _tracksViewSource?.View.Refresh();
            UpdateTrackCount();
        }

        private void ClearSearchButton_Click(object sender, RoutedEventArgs e) {
            SearchTextBox.Text = string.Empty;
            SearchTextBox.Focus();
        }

        private void UpdateTrackCount() {
            int count = 0;
            if (_tracksViewSource?.View != null) {
                foreach (var _ in _tracksViewSource.View) {
                    count++;
                }
            }
            TrackCountText.Text = $"{count} Track{(count == 1 ? "" : "s")}";
        }

        private void AddTrackButton_Click(object sender, RoutedEventArgs e) {
            Microsoft.Win32.OpenFileDialog dlg = new() {
                Filter = "MP3 Files (*.mp3)|*.mp3",
                Multiselect = true
            };

            if (dlg.ShowDialog() == true) {
                foreach (string filePath in dlg.FileNames) {
                    string? savedFilePath = null;
                    byte[]? encryptedTrackData = null;

                    if (_settingsManager.StoreSongsInDatabase) {
                        byte[] rawTrackData = File.ReadAllBytes(filePath);
                        encryptedTrackData = AudioSecurityHelper.Encrypt(rawTrackData);
                    } else {
                        savedFilePath = filePath; // Store the original file path on disk directly
                    }

                    var (metaTitle, metaAlbum, metaCover) = ExtractMp3Metadata(filePath);

                    // Default to filename if track title metadata is missing
                    string trackTitle = string.IsNullOrWhiteSpace(metaTitle)
                        ? Path.GetFileNameWithoutExtension(filePath)
                        : metaTitle;

                    // Ensure unique track title
                    string uniqueTitle = trackTitle;
                    int counter = 1;
                    while (_context.Tracks.Local.Any(s => s.Title.Equals(uniqueTitle, StringComparison.OrdinalIgnoreCase)) ||
                           _context.Tracks.Any(s => s.Title.ToLower() == uniqueTitle.ToLower())) {
                        uniqueTitle = $"{trackTitle} ({counter++})";
                    }

                    // Default to "New Album" if album metadata is missing
                    string albumNameToUse = string.IsNullOrWhiteSpace(metaAlbum) ? "New Album" : metaAlbum;

                    int? albumId = null;
                    string lowerAlbum = albumNameToUse.ToLower();
                    var existingAlbum = _context.Albums.Local.FirstOrDefault(a => a.Title.Equals(albumNameToUse, StringComparison.OrdinalIgnoreCase))
                                      ?? _context.Albums.FirstOrDefault(a => a.Title.ToLower() == lowerAlbum);

                    Album albumToUse;
                    if (existingAlbum != null) {
                        albumToUse = existingAlbum;
                        albumId = albumToUse.Id;

                        // If the album doesn't have a cover image yet, but this track contains one, save it using Album ID
                        if (string.IsNullOrEmpty(albumToUse.CoverImagePath) && metaCover != null && metaCover.Length > 0) {
                            SaveAlbumCover(_context, albumToUse, metaCover);
                        }
                    } else {
                        var newAlbum = new Album {
                            Title = albumNameToUse
                        };
                        _context.Albums.Add(newAlbum);
                        _context.SaveChanges(); // Generates Album Id

                        albumToUse = newAlbum;
                        albumId = albumToUse.Id;

                        if (metaCover != null && metaCover.Length > 0) {
                            SaveAlbumCover(_context, albumToUse, metaCover);
                        }
                    }

                    var newTrack = new Track { Title = uniqueTitle, AlbumId = albumId, FilePath = savedFilePath };
                    _context.Tracks.Add(newTrack);

                    if (_settingsManager.StoreSongsInDatabase && encryptedTrackData != null) {
                        var newBlob = new TrackBlob { Track = newTrack, Data = encryptedTrackData };
                        _context.TrackBlobs.Add(newBlob);
                    }
                }

                _context.SaveChanges();
                _tracksViewSource?.View.Refresh();
                UpdateTrackCount();
            }
        }

        private static void SaveAlbumCover(AppDbContext context, Album album, byte[]? coverBytes, string? sourceFilePath = null) {
            string coversDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AlbumCovers");
            Directory.CreateDirectory(coversDir);

            // Delete any existing cover files for this album ID to overwrite/cleanup old images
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

        private void ChangeSourceTrack_Click(object sender, RoutedEventArgs e) {
            if (sender is Button btn && btn.DataContext is Track track) {
                Microsoft.Win32.OpenFileDialog dlg = new() {
                    Filter = "MP3 Files (*.mp3)|*.mp3|All Files (*.*)|*.*",
                    Multiselect = false
                };

                if (dlg.ShowDialog() == true) {
                    try {
                        // Stop any ongoing playback before replacing the file
                        StopPlayback();

                        var blobRecord = _context.TrackBlobs.FirstOrDefault(b => b.TrackId == track.Id);

                        if (_settingsManager.StoreSongsInDatabase) {
                            byte[] rawTrackData = File.ReadAllBytes(dlg.FileName);
                            byte[] encryptedTrackData = AudioSecurityHelper.Encrypt(rawTrackData);

                            if (blobRecord != null) {
                                blobRecord.Data = encryptedTrackData;
                            } else {
                                var newBlob = new TrackBlob { TrackId = track.Id, Data = encryptedTrackData };
                                _context.TrackBlobs.Add(newBlob);
                            }
                            track.FilePath = null;
                        } else {
                            if (blobRecord != null) {
                                _context.TrackBlobs.Remove(blobRecord);
                            }

                            track.FilePath = dlg.FileName;
                        }

                        _context.SaveChanges();
                        MessageBox.Show($"Successfully updated the audio source for '{track.Title}'.", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Information);
                    } catch (Exception ex) {
                        MessageBox.Show($"Error changing track source: {ex.Message}", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private static (string title, string album, byte[]? coverImage) ExtractMp3Metadata(string filePath) {
            try {
                byte[] bytes = File.ReadAllBytes(filePath);
                string title = string.Empty;
                string album = string.Empty;
                byte[]? coverImage = null;

                // Check ID3v2 at start
                if (bytes.Length > 10 && bytes[0] == 'I' && bytes[1] == 'D' && bytes[2] == '3') {
                    int size = (bytes[6] << 21) | (bytes[7] << 14) | (bytes[8] << 7) | bytes[9];
                    int cursor = 10;
                    while (cursor < size + 10 && cursor < bytes.Length - 10) {
                        string frameId = Encoding.ASCII.GetString(bytes, cursor, 4);
                        int frameSize = (bytes[cursor + 4] << 24) | (bytes[cursor + 5] << 16) | (bytes[cursor + 6] << 8) | bytes[cursor + 7];
                        if (frameSize <= 0 || cursor + 10 + frameSize > bytes.Length) break;

                        if (frameId == "TIT2" || frameId == "TT2") {
                            int encoding = bytes[cursor + 10];
                            Encoding enc = encoding == 1 ? Encoding.Unicode : Encoding.UTF8;
                            title = enc.GetString(bytes, cursor + 11, frameSize - 1).Trim('\0', ' ');
                        } else if (frameId == "TALB" || frameId == "TAL") {
                            int encoding = bytes[cursor + 10];
                            Encoding enc = encoding == 1 ? Encoding.Unicode : Encoding.UTF8;
                            album = enc.GetString(bytes, cursor + 11, frameSize - 1).Trim('\0', ' ');
                        } else if (frameId == "APIC") {
                            try {
                                int picDataOffset = cursor + 10;
                                int encoding = bytes[picDataOffset];
                                int currentPos = picDataOffset + 1;

                                int mimeEnd = currentPos;
                                while (mimeEnd < picDataOffset + frameSize && bytes[mimeEnd] != 0) {
                                    mimeEnd++;
                                }
                                currentPos = mimeEnd + 1;

                                if (currentPos < picDataOffset + frameSize) {
                                    byte pictureType = bytes[currentPos];
                                    currentPos++;

                                    if (encoding == 1 || encoding == 2) {
                                        while (currentPos < picDataOffset + frameSize - 1 && !(bytes[currentPos] == 0 && bytes[currentPos + 1] == 0)) {
                                            currentPos += 2;
                                        }
                                        currentPos += 2;
                                    } else {
                                        while (currentPos < picDataOffset + frameSize && bytes[currentPos] != 0) {
                                            currentPos++;
                                        }
                                        currentPos += 1;
                                    }

                                    int imgDataLength = (picDataOffset + frameSize) - currentPos;
                                    if (imgDataLength > 0) {
                                        coverImage = new byte[imgDataLength];
                                        Array.Copy(bytes, currentPos, coverImage, 0, imgDataLength);
                                    }
                                }
                            } catch { }
                        }
                        cursor += 10 + frameSize;
                    }
                }

                // Check ID3v1 at end if needed
                if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(album)) {
                    if (bytes.Length >= 128) {
                        int tagStart = bytes.Length - 128;
                        if (bytes[tagStart] == 'T' && bytes[tagStart + 1] == 'A' && bytes[tagStart + 2] == 'G') {
                            if (string.IsNullOrWhiteSpace(title)) {
                                title = Encoding.Default.GetString(bytes, tagStart + 3, 30).Trim('\0', ' ');
                            }
                            if (string.IsNullOrWhiteSpace(album)) {
                                album = Encoding.Default.GetString(bytes, tagStart + 63, 30).Trim('\0', ' ');
                            }
                        }
                    }
                }

                return (
                    string.IsNullOrWhiteSpace(title) ? string.Empty : title,
                    string.IsNullOrWhiteSpace(album) ? string.Empty : album,
                    coverImage
                );
            } catch {
                return (string.Empty, string.Empty, null);
            }
        }

        private void PlayTrack_Click(object sender, RoutedEventArgs e) {
            if (sender is Button btn && btn.DataContext is Track track) {
                try {
                    StopPlayback();

                    if (_settingsManager.StoreSongsInDatabase) {
                        var blobRecord = _context.TrackBlobs.FirstOrDefault(b => b.TrackId == track.Id);
                        if (blobRecord == null || blobRecord.Data == null || blobRecord.Data.Length == 0) {
                            MessageBox.Show("Track audio data is missing from the database.", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        byte[] decryptedMp3Bytes = AudioSecurityHelper.Decrypt(blobRecord.Data);
                        _audioStream = new MemoryStream(decryptedMp3Bytes);
                        _mp3Reader = new Mp3FileReader(_audioStream);
                    } else {
                        if (string.IsNullOrEmpty(track.FilePath) || !File.Exists(track.FilePath)) {
                            MessageBox.Show("Track audio file is missing from disk.", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                        _mp3Reader = new Mp3FileReader(track.FilePath);
                    }

                    // Calculate middle point, then back up 2.5 seconds to center the 5-second clip
                    TimeSpan totalDuration = _mp3Reader.TotalTime;
                    TimeSpan middle = TimeSpan.FromTicks(totalDuration.Ticks / 2);
                    TimeSpan clipStart = middle > TimeSpan.FromSeconds(2.5) ? middle - TimeSpan.FromSeconds(2.5) : TimeSpan.Zero;

                    _mp3Reader.CurrentTime = clipStart;

                    _waveOut = new WaveOut();
                    _waveOut.Init(_mp3Reader);
                    _waveOut.Play();

                    // Stop playback after 5 seconds
                    _clipPlaybackTimer = new DispatcherTimer {
                        Interval = TimeSpan.FromSeconds(5)
                    };
                    _clipPlaybackTimer.Tick += (s, args) => {
                        StopPlayback();
                    };
                    _clipPlaybackTimer.Start();
                } catch (Exception ex) {
                    MessageBox.Show($"Error playing audio: {ex.Message}", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void StopPlayback() {
            _clipPlaybackTimer?.Stop();
            _clipPlaybackTimer = null;

            try {
                _waveOut?.Stop();
                _waveOut?.Dispose();
            } catch { }
            _waveOut = null;

            try {
                _mp3Reader?.Dispose();
            } catch { }
            _mp3Reader = null;

            try {
                _audioStream?.Dispose();
            } catch { }
            _audioStream = null;
        }

        private void DeleteTrack_Click(object sender, RoutedEventArgs e) {
            if (sender is Button btn && btn.DataContext is Track track) {
                MessageBoxResult result = MessageBox.Show($"Are you sure you want to delete '{track.Title}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result == MessageBoxResult.Yes) {
                    StopPlayback();
                    var blob = _context.TrackBlobs.FirstOrDefault(b => b.TrackId == track.Id);
                    if (blob != null) _context.TrackBlobs.Remove(blob);

                    _context.Tracks.Remove(track);
                    _context.SaveChanges();

                    _tracksViewSource?.View.Refresh();
                    UpdateTrackCount();
                }
            }
        }

        // Auto-save handler for title text box when losing focus
        private void TrackTitle_LostFocus(object sender, RoutedEventArgs e) {
            if (sender is TextBox textBox && textBox.DataContext is Track) {
                try {
                    _context.SaveChanges();
                } catch (Exception ex) {
                    MessageBox.Show($"Error auto-saving track title: {ex.Message}", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Auto-save handler for album selection changes
        private void AlbumComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            if (sender is ComboBox comboBox && comboBox.DataContext is Track) {
                if (comboBox.IsLoaded) {
                    try {
                        _context.SaveChanges();
                    } catch (Exception ex) {
                        MessageBox.Show($"Error auto-saving album change: {ex.Message}", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e) {
            NavigationService.GoBack();
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e) {
            try {
                StopPlayback();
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
}