using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using ClipClue.Pages.Settings;

namespace ClipClue.Pages.Play
{
    public partial class GamePage : Page
    {
        private readonly bool _isTitleMode;
        private readonly int _totalRounds;
        private readonly ClipStartingPoint _clipPoint;
        private readonly double _clipLengthSeconds;
        private SettingsManager _settingsManager;
        private TimeSpan? _currentStartTime;

        private AppDbContext _context = new();
        private List<Track> _allTracks = new();
        private List<string> _allSuggestionStrings = new(); // Titles or Album names depending on mode
        private HashSet<int> _playedTrackIds = new();
        private Random _rng = new();

        private Track? _currentTrack;
        private Album? _currentAlbum;
        private int _currentRound = 0;
        private int _score = 0;
        private bool _hasGuessedThisRound = false;
        private bool _isPlaying = false;
        private KeyGesture? _backspaceGesture; // Field to store the backspace gesture

        // NAudio
        private WaveOut? _waveOut;
        private Mp3FileReader? _mp3Reader;
        private MemoryStream? _audioStream;
        private DispatcherTimer? _clipTimer;

        public GamePage(bool isTitleMode, int rounds, ClipStartingPoint clipPoint, double clipLengthSeconds)
            : this(isTitleMode, rounds, clipPoint, clipLengthSeconds, new SettingsManager()) { }

        public GamePage(bool isTitleMode, int rounds, ClipStartingPoint clipPoint, double clipLengthSeconds, SettingsManager settingsManager)
        {
            InitializeComponent();
            _isTitleMode = isTitleMode;
            _totalRounds = rounds;
            _clipPoint = clipPoint;
            _clipLengthSeconds = clipLengthSeconds;
            _settingsManager = settingsManager;

            ModeLabelText.Text = isTitleMode ? "Title Mode" : "Album Mode";
            GuessPromptText.Text = isTitleMode ? "What is the track title?" : "What is the album name?";
            UpdateProgressUI();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Remove Backspace gesture from NavigationCommands.BrowseBack so WPF never triggers navigation with it
                foreach (var gesture in NavigationCommands.BrowseBack.InputGestures)
                {
                    if (gesture is KeyGesture kg && kg.Key == Key.Back && kg.Modifiers == ModifierKeys.None)
                    {
                        _backspaceGesture = kg;
                        break;
                    }
                }
                if (_backspaceGesture != null)
                {
                    NavigationCommands.BrowseBack.InputGestures.Remove(_backspaceGesture);
                }

                _context.Database.EnsureCreated();
                _context.Tracks.Load();
                _context.Albums.Load();

                _allTracks = _context.Tracks.Local.ToList();
                if (_allTracks.Count == 0)
                {
                    MessageBox.Show("No tracks found in the database. Please add some tracks first.", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Warning);
                    NavigationService?.GoBack();
                    return;
                }

                BuildSuggestionList();
                StartNextRound();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load game data: {ex.Message}", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Error);
                NavigationService?.GoBack();
            }
        }

        private void BuildSuggestionList()
        {
            _allSuggestionStrings.Clear();
            if (_isTitleMode)
            {
                _allSuggestionStrings = _allTracks
                    .Select(t => t.Title)
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(t => t)
                    .ToList();
            }
            else
            {
                _allSuggestionStrings = _context.Albums.Local
                    .Select(a => a.Title)
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(t => t)
                    .ToList();
            }
        }

        private void StartNextRound()
        {
            if (_currentRound >= _totalRounds)
            {
                ShowGameOver();
                return;
            }

            _currentRound++;
            _hasGuessedThisRound = false;
            _currentStartTime = null;
            StopPlayback();

            // Pick a random unplayed track
            var candidates = _allTracks.Where(t => !_playedTrackIds.Contains(t.Id)).ToList();
            if (candidates.Count == 0) {
                // All played, allow repeats if somehow more rounds than tracks
                candidates = _allTracks.ToList();
            }

            _currentTrack = candidates[_rng.Next(candidates.Count)];
            _playedTrackIds.Add(_currentTrack.Id);

            _currentAlbum = null;
            if (_currentTrack.AlbumId.HasValue)
            {
                _currentAlbum = _context.Albums.Local.FirstOrDefault(a => a.Id == _currentTrack.AlbumId.Value)
                             ?? _context.Albums.FirstOrDefault(a => a.Id == _currentTrack.AlbumId.Value);
            }

            // Reset UI
            GuessTextBox.Text = string.Empty;
            GuessTextBox.IsEnabled = true;
            SuggestionsBorder.Visibility = Visibility.Collapsed;
            SuggestionsListBox.ItemsSource = null;
            SubmitGuessButton.IsEnabled = false;
            FeedbackText.Text = string.Empty;
            ClipStatusText.Text = "Ready";
            ClipInfoText.Text = $"Clip length: {_clipLengthSeconds:0.#}s · Start: {_clipPoint}";

            RevealOverlay.Visibility = Visibility.Collapsed;
            NextButton.Content = _currentRound >= _totalRounds ? "See Results →" : "Next Round →";

            UpdateProgressUI();
            PlayClipButton.IsEnabled = true;
            PlayClipButton.Content = "▶️  Play Clip";

            // Auto-play next song
            PlayClip();

            // Focus the guess text box for the new round
            Dispatcher.BeginInvoke(new Action(() => {
                GuessTextBox.Focus();
            }), DispatcherPriority.Loaded);
        }

        private void UpdateProgressUI()
        {
            RoundLabelText.Text = $"Round {_currentRound} of {_totalRounds}";
            int answered = Math.Max(0, _currentRound - 1);
            if (_hasGuessedThisRound) answered = _currentRound;
            int remaining = _totalRounds - answered;
            ProgressText.Text = $"{answered} answered · {remaining} remaining";
            ScoreText.Text = $"Score: {_score}";

            double progressPct = _totalRounds > 0 ? (double)answered / _totalRounds * 100.0 : 0;
            if (RoundProgressBar != null)
            {
                RoundProgressBar.Value = progressPct;
            }
        }

        private void PlayClipButton_Click(object sender, RoutedEventArgs e)
        {
            PlayClip();
        }

        private void PlayClip() {
            if (_currentTrack == null || _isPlaying) return;

            try {
                StopPlayback();

                if (_settingsManager.StoreSongsInDatabase) {
                    var blobRecord = _context.TrackBlobs.FirstOrDefault(b => b.TrackId == _currentTrack.Id);
                    if (blobRecord == null || blobRecord.Data == null || blobRecord.Data.Length == 0) {
                        MessageBox.Show("Track audio data is missing from the database.", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    byte[] decryptedMp3Bytes = AudioSecurityHelper.Decrypt(blobRecord.Data);
                    _audioStream = new MemoryStream(decryptedMp3Bytes);
                    _mp3Reader = new Mp3FileReader(_audioStream);
                } else {
                    if (string.IsNullOrEmpty(_currentTrack.FilePath) || !File.Exists(_currentTrack.FilePath)) {
                        MessageBox.Show("Track audio file is missing from disk.", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    _mp3Reader = new Mp3FileReader(_currentTrack.FilePath);
                }

                TimeSpan totalDuration = _mp3Reader.TotalTime;

                // Cache the start time on the first play of the round so replays use the exact same timestamp
                if (_currentStartTime == null) {
                    _currentStartTime = CalculateStartTime(totalDuration);
                }
                TimeSpan startTime = _currentStartTime.Value;

                // Ensure we don't go past the end
                TimeSpan maxStart = totalDuration - TimeSpan.FromSeconds(_clipLengthSeconds);
                if (maxStart < TimeSpan.Zero) maxStart = TimeSpan.Zero;
                if (startTime > maxStart) startTime = maxStart;

                _mp3Reader.CurrentTime = startTime;

                _waveOut = new WaveOut();
                _waveOut.Init(_mp3Reader);
                _waveOut.Play();
                _isPlaying = true;

                ClipStatusText.Text = "Playing…";
                PlayClipButton.IsEnabled = false;
                PlayClipButton.Content = "Playing…";

                _clipTimer = new DispatcherTimer {
                    Interval = TimeSpan.FromSeconds(_clipLengthSeconds)
                };
                _clipTimer.Tick += (s, args) => {
                    StopPlayback();
                    ClipStatusText.Text = "Clip finished – make your guess";
                    PlayClipButton.Content = "▶️  Replay Clip";
                    PlayClipButton.IsEnabled = true;
                };
                _clipTimer.Start();
            } catch (Exception ex) {
                MessageBox.Show($"Error playing audio: {ex.Message}", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Error);
                StopPlayback();
            }
        }

        private TimeSpan CalculateStartTime(TimeSpan totalDuration)
        {
            double totalSec = totalDuration.TotalSeconds;
            double clipSec = _clipLengthSeconds;

            return _clipPoint switch
            {
                ClipStartingPoint.Beginning => TimeSpan.Zero,
                ClipStartingPoint.Middle => TimeSpan.FromSeconds(Math.Max(0, (totalSec / 2.0) - (clipSec / 2.0))),
                ClipStartingPoint.End => TimeSpan.FromSeconds(Math.Max(0, totalSec - clipSec)),
                ClipStartingPoint.Random => TimeSpan.FromSeconds(_rng.NextDouble() * Math.Max(0, totalSec - clipSec)),
                _ => TimeSpan.Zero
            };
        }

        private void StopPlayback()
        {
            _isPlaying = false;

            _clipTimer?.Stop();
            _clipTimer = null;

            try { _waveOut?.Stop(); _waveOut?.Dispose(); } catch { }
            _waveOut = null;

            try { _mp3Reader?.Dispose(); } catch { }
            _mp3Reader = null;

            try { _audioStream?.Dispose(); } catch { }
            _audioStream = null;
        }

        private void GuessTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string query = GuessTextBox.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(query) || _hasGuessedThisRound)
            {
                SuggestionsBorder.Visibility = Visibility.Collapsed;
                SubmitGuessButton.IsEnabled = false;
                return;
            }

            var matches = _allSuggestionStrings
                .Where(s => IsMatch(s, query))
                .Take(8)
                .ToList();

            if (matches.Count > 0)
            {
                SuggestionsListBox.ItemsSource = matches;
                SuggestionsBorder.Visibility = Visibility.Visible;
            }
            else
            {
                SuggestionsBorder.Visibility = Visibility.Collapsed;
            }

            // Enable submit if the typed text matches a known suggestion (exact or normalized)
            bool exactMatch = _allSuggestionStrings.Any(s =>
                s.Equals(query, StringComparison.OrdinalIgnoreCase) ||
                NormalizeForSearch(s).Equals(NormalizeForSearch(query), StringComparison.OrdinalIgnoreCase));
            SubmitGuessButton.IsEnabled = exactMatch;
        }

        private string NormalizeForSearch(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            return input
                .Replace("'", "")
                .Replace("’", "")
                .Replace("‘", "")
                .Replace("`", "")
                .Replace("-", "")
                .Replace(" ", "");
        }

        private void SuggestionsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SuggestionsListBox.SelectedItem is string selected)
            {
                SuggestionsListBox.ScrollIntoView(selected);
            }
        }

        private void SelectSuggestion(string selected)
        {
            GuessTextBox.Text = selected;
            SuggestionsBorder.Visibility = Visibility.Collapsed;
            SubmitGuessButton.IsEnabled = true;
            GuessTextBox.Focus();
            GuessTextBox.CaretIndex = GuessTextBox.Text.Length;
        }

        private bool IsMatch(string text, string query)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(query)) return false;

            // Direct substring match
            if (text.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;

            // Flexible normalized match (ignores apostrophes, quotes, hyphens, and spaces)
            string normText = NormalizeForSearch(text);
            string normQuery = NormalizeForSearch(query);

            return normText.Contains(normQuery, StringComparison.OrdinalIgnoreCase);
        }

        private void GuessTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                // If suggestions are visible and an item is highlighted, select it
                if (SuggestionsBorder.Visibility == Visibility.Visible && SuggestionsListBox.SelectedItem is string selectedItem)
                {
                    SelectSuggestion(selectedItem);
                    e.Handled = true;
                }
                else if (SubmitGuessButton.IsEnabled)
                {
                    SubmitGuessButton_Click(sender, e);
                    e.Handled = true;
                }
            }
            else if (e.Key == Key.Tab)
            {
                if (SuggestionsBorder.Visibility == Visibility.Visible && SuggestionsListBox.Items.Count > 0)
                {
                    if (SuggestionsListBox.SelectedItem == null)
                    {
                        SuggestionsListBox.SelectedIndex = 0;
                    }
                    if (SuggestionsListBox.SelectedItem is string selected)
                    {
                        SelectSuggestion(selected);
                        e.Handled = true;
                    }
                }
            }
            else if (e.Key == Key.Escape)
            {
                if (SuggestionsBorder.Visibility == Visibility.Visible)
                {
                    SuggestionsBorder.Visibility = Visibility.Collapsed;
                    GuessTextBox.Focus();
                    e.Handled = true;
                }
            }
            else if (e.Key == Key.Down)
            {
                if (SuggestionsBorder.Visibility == Visibility.Visible && SuggestionsListBox.Items.Count > 0)
                {
                    int nextIndex = SuggestionsListBox.SelectedIndex + 1;
                    if (nextIndex >= SuggestionsListBox.Items.Count)
                    {
                        nextIndex = 0; // Wrap around to top
                    }
                    SuggestionsListBox.SelectedIndex = nextIndex;
                    if (SuggestionsListBox.SelectedItem != null)
                    {
                        SuggestionsListBox.ScrollIntoView(SuggestionsListBox.SelectedItem);
                    }
                    e.Handled = true;
                }
            }
            else if (e.Key == Key.Up)
            {
                if (SuggestionsBorder.Visibility == Visibility.Visible && SuggestionsListBox.Items.Count > 0)
                {
                    int prevIndex = SuggestionsListBox.SelectedIndex - 1;
                    if (prevIndex < 0)
                    {
                        prevIndex = SuggestionsListBox.Items.Count - 1; // Wrap around to bottom
                    }
                    SuggestionsListBox.SelectedIndex = prevIndex;
                    if (SuggestionsListBox.SelectedItem != null)
                    {
                        SuggestionsListBox.ScrollIntoView(SuggestionsListBox.SelectedItem);
                    }
                    e.Handled = true;
                }
            }
        }

        private void SuggestionsListBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter || e.Key == Key.Tab)
            {
                if (SuggestionsListBox.SelectedItem is string selected)
                {
                    SelectSuggestion(selected);
                    e.Handled = true;
                }
            }
            else if (e.Key == Key.Escape)
            {
                SuggestionsBorder.Visibility = Visibility.Collapsed;
                GuessTextBox.Focus();
                e.Handled = true;
            }
        }

        private void Page_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Block Backspace entirely unless typing inside an active TextBox
            if (e.Key == Key.Back && !(Keyboard.FocusedElement is TextBox))
            {
                e.Handled = true;
                return;
            }

            // Global shortcuts when overlays are active
            if (RevealOverlay.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Enter || e.Key == Key.Space)
                {
                    NextButton_Click(sender, e);
                    e.Handled = true;
                }
            }
            else if (GameOverOverlay.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Enter)
                {
                    BackToOptions_Click(sender, e);
                    e.Handled = true;
                }
            }
        }

        private void BrowseBack_CanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = false;
            e.Handled = true;
        }

        private void BrowseBack_Executed(object sender, ExecutedRoutedEventArgs e)
        {
            e.Handled = true;
        }

        private void SubmitGuessButton_Click(object sender, RoutedEventArgs e)
        {
            if (_hasGuessedThisRound || _currentTrack == null) return;

            string guess = GuessTextBox.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(guess)) return;

            // Validate and find matching suggestion (exact or normalized)
            var matchedSuggestion = _allSuggestionStrings.FirstOrDefault(s =>
                s.Equals(guess, StringComparison.OrdinalIgnoreCase) ||
                NormalizeForSearch(s).Equals(NormalizeForSearch(guess), StringComparison.OrdinalIgnoreCase));

            if (matchedSuggestion == null)
            {
                FeedbackText.Text = "Please select a suggestion from the list.";
                FeedbackText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"));
                return;
            }

            guess = matchedSuggestion;

            _hasGuessedThisRound = true;
            StopPlayback();
            GuessTextBox.IsEnabled = false;
            SubmitGuessButton.IsEnabled = false;
            SuggestionsBorder.Visibility = Visibility.Collapsed;
            PlayClipButton.IsEnabled = false;

            bool isCorrect;
            string correctAnswer;

            if (_isTitleMode)
            {
                correctAnswer = _currentTrack.Title;
                isCorrect = guess.Equals(correctAnswer, StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                correctAnswer = _currentAlbum?.Title ?? "(Unknown Album)";
                isCorrect = _currentAlbum != null && guess.Equals(_currentAlbum.Title, StringComparison.OrdinalIgnoreCase);
            }

            if (isCorrect)
            {
                _score++;
                ResultBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D1FAE5"));
                ResultBadge.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));
                ResultText.Text = "✓ Correct!";
                ResultText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#047857"));
            }
            else
            {
                ResultBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEE2E2"));
                ResultBadge.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));
                ResultText.Text = $"✗ Incorrect!";
                ResultText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B91C1C"));
            }

            RevealTitleText.Text = _currentTrack.Title;
            RevealAlbumText.Text = _currentAlbum != null ? _currentAlbum.Title : "No Album";

            // Load cover
            LoadCoverImage(_currentAlbum?.CoverImagePath);

            // Pop up the reveal modal overlay
            RevealOverlay.Visibility = Visibility.Visible;
            UpdateProgressUI();

            // Ensure NextButton receives focus so pressing Enter clears the popup and proceeds
            Dispatcher.BeginInvoke(new Action(() => {
                NextButton.Focus();
            }), DispatcherPriority.Loaded);
        }

        private void LoadCoverImage(string? path)
        {
            CoverImage.Source = null;
            NoCoverText.Visibility = Visibility.Visible;

            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;

            try
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.UriSource = new Uri(path, UriKind.Absolute);
                image.EndInit();
                image.Freeze();
                CoverImage.Source = image;
                NoCoverText.Visibility = Visibility.Collapsed;
            }
            catch { }
        }

        private void NextButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentRound >= _totalRounds)
            {
                ShowGameOver();
            }
            else
            {
                StartNextRound();
            }
        }

        private void ShowGameOver()
        {
            StopPlayback();
            FinalScoreText.Text = $"You scored {_score} / {_totalRounds}";
            FinalSummaryText.Text = $"You identified {_score} out of {_totalRounds} correctly.";
            GameOverOverlay.Visibility = Visibility.Visible;
        }

        private void BackToOptions_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }

        private void QuitButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Are you sure you want to quit the current game?", "Quit Game",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                StopPlayback();
                NavigationService?.GoBack();
            }
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            StopPlayback();
            try
            {
                // Restore Backspace gesture when leaving this page
                if (_backspaceGesture != null && !NavigationCommands.BrowseBack.InputGestures.Contains(_backspaceGesture))
                {
                    NavigationCommands.BrowseBack.InputGestures.Add(_backspaceGesture);
                }

                _context?.ChangeTracker.Clear();
                _context?.Dispose();
            }
            catch { }
            _context = null!;
        }
    }
}