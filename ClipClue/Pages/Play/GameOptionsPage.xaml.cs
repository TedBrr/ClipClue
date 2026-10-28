using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using ClipClue.Pages.Settings;

namespace ClipClue.Pages.Play
{
    public enum ClipStartingPoint
    {
        Beginning,
        Middle,
        End,
        Random
    }

    public partial class GameOptionsPage : Page
    {
        private readonly bool _isTitleMode;
        private SettingsManager _settingsManager;
        private AppDbContext _context = new();
        private int _maxRounds = 5;
        private string _warningMessage = "Please enter a valid number of rounds.";

        public GameOptionsPage(bool isTitleMode) : this(isTitleMode, new SettingsManager()) { }

        public GameOptionsPage(bool isTitleMode, SettingsManager settingsManager)
        {
            InitializeComponent();
            _isTitleMode = isTitleMode;
            _settingsManager = settingsManager;
            SubtitleTextBlock.Text = "Selected Mode: " + (isTitleMode ? "Title" : "Album");

            // Apply initial setting for clip length from SettingsManager if needed
            ClipLengthSlider.Value = _settingsManager.ClipDuration;
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (_context == null)
            {
                _context = new AppDbContext();
            }
            try
            {
                _context.Database.EnsureCreated();
                _maxRounds = Math.Max(1, _context.Tracks.Count());
            }
            catch
            {
                _maxRounds = 1;
            }

            RoundsTextBox.Text = Math.Min(5, _maxRounds).ToString();
            ValidateRoundsInput();
        }

        private void RoundsTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e) {
            // Only allow typing numbers
            e.Handled = !e.Text.All(char.IsDigit);
        }

        private void RoundsTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ValidateRoundsInput();
        }

        private void ValidateRoundsInput()
        {
            if (StartGameButton == null || WarningButton == null || RoundsRangeTextBlock == null) return;

            if (int.TryParse(RoundsTextBox.Text, out int rounds) && rounds >= 1 && rounds <= _maxRounds)
            {
                StartGameButton.IsEnabled = true;
                WarningButton.Visibility = Visibility.Collapsed;
                RoundsRangeTextBlock.Text = $"Allowed: 1 - {_maxRounds} rounds";
                RoundsRangeTextBlock.Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"];
            }
            else
            {
                StartGameButton.IsEnabled = false;
                WarningButton.Visibility = Visibility.Visible;
                _warningMessage = $"Invalid input. Please enter a number between 1 and {_maxRounds} as there are {_maxRounds} tracks in the database.";
                RoundsRangeTextBlock.Text = _warningMessage;
                RoundsRangeTextBlock.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"));
            }
        }

        private void ClipLengthSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (ClipLengthValueText != null)
            {
                ClipLengthValueText.Text = $"{e.NewValue:0.#}s";
            }
        }

        private void StartGame_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(RoundsTextBox.Text, out int rounds) || rounds < 1 || rounds > _maxRounds)
            {
                return;
            }

            ClipStartingPoint clipPoint = ClipStartingPoint.Random;
            if (ClipPointBeginning.IsChecked == true) clipPoint = ClipStartingPoint.Beginning;
            else if (ClipPointMiddle.IsChecked == true) clipPoint = ClipStartingPoint.Middle;
            else if (ClipPointEnd.IsChecked == true) clipPoint = ClipStartingPoint.End;
            else if (ClipPointRandom.IsChecked == true) clipPoint = ClipStartingPoint.Random;

            double clipLength = ClipLengthSlider.Value;

            var gamePage = new GamePage(_isTitleMode, rounds, clipPoint, clipLength, _settingsManager);
            NavigationService?.Navigate(gamePage);
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.GoBack();
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _context?.Dispose();
            }
            catch { }
            _context = null!;
        }
    }
}