using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;

namespace ClipClue.Pages.Play {
    public enum ClipStartingPoint {
        Beginning,
        Middle,
        End,
        Random
    }

    public partial class GameOptionsPage : Page {
        private readonly bool _isTitleMode;
        private AppDbContext _context = new();
        private int _maxRounds = 5;
        private string _warningMessage = "Please enter a valid number of rounds.";

        public GameOptionsPage(bool isTitleMode) {
            InitializeComponent();
            _isTitleMode = isTitleMode;
            SubtitleTextBlock.Text = "Selected Mode: " + (isTitleMode ? "Title" : "Album");
        }

        private void Page_Loaded(object sender, RoutedEventArgs e) {
            if (_context == null) {
                _context = new AppDbContext();
            }
            try {
                _context.Database.EnsureCreated();
                _maxRounds = Math.Max(1, _context.Tracks.Count());
            } catch {
                _maxRounds = 1;
            }

            RoundsTextBox.Text = Math.Min(5, _maxRounds).ToString();
            ValidateRoundsInput();
        }

        private void RoundsTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e) {
            // Only allow typing numbers
            e.Handled = !e.Text.All(char.IsDigit);
        }

        private void RoundsTextBox_TextChanged(object sender, TextChangedEventArgs e) {
            ValidateRoundsInput();
        }

        private void ValidateRoundsInput() {
            if (StartGameButton == null || WarningButton == null || RoundsRangeTextBlock == null) return;

            if (int.TryParse(RoundsTextBox.Text, out int rounds) && rounds >= 1 && rounds <= _maxRounds) {
                StartGameButton.IsEnabled = true;
                WarningButton.Visibility = Visibility.Collapsed;
                RoundsRangeTextBlock.Text = $"Allowed: 1 - {_maxRounds} rounds";
                RoundsRangeTextBlock.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6B7280"));
            } else {
                StartGameButton.IsEnabled = false;
                WarningButton.Visibility = Visibility.Visible;
                _warningMessage = $"Invalid input. Please enter a number between 1 and {_maxRounds} as there are {_maxRounds} tracks in the database.";
                RoundsRangeTextBlock.Text = _warningMessage;
                RoundsRangeTextBlock.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"));
            }
        }

        private void ClipLengthSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) {
            if (ClipLengthValueText != null) {
                ClipLengthValueText.Text = $"{e.NewValue}s";
            }
        }

        private void StartGame_Click(object sender, RoutedEventArgs e) {
            if (!int.TryParse(RoundsTextBox.Text, out int rounds) || rounds < 1 || rounds > _maxRounds) {
                return;
            }

            // Determine selected clip starting point using the enum
            ClipStartingPoint clipPoint = ClipStartingPoint.Random;
            if (ClipPointBeginning.IsChecked == true) clipPoint = ClipStartingPoint.Beginning;
            else if (ClipPointMiddle.IsChecked == true) clipPoint = ClipStartingPoint.Middle;
            else if (ClipPointEnd.IsChecked == true) clipPoint = ClipStartingPoint.End;
            else if (ClipPointRandom.IsChecked == true) clipPoint = ClipStartingPoint.Random;

            double clipLength = ClipLengthSlider.Value;

            // TODO: Navigate to the active gameplay page passing your options (_gameMode, rounds, clipPoint, clipLength)
            MessageBox.Show($"Starting {_isTitleMode}!\n• Rounds: {rounds}\n• Starting Point: {clipPoint}\n• Clip Length: {clipLength}s", "Game Started", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Back_Click(object sender, RoutedEventArgs e) {
            NavigationService.GoBack();
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e) {
            try {
                _context?.Dispose();
            } catch { }
            _context = null!;
        }
    }
}