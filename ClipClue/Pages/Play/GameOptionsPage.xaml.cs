using System.Windows;
using System.Windows.Controls;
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

        public GameOptionsPage(bool isTitleMode) {
            InitializeComponent();
            _isTitleMode = isTitleMode;
            SubtitleTextBlock.Text = "Selected Mode: " + (isTitleMode ? "Title" : "Album");
        }

        private void ClipLengthSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) {
            if (ClipLengthValueText != null) {
                ClipLengthValueText.Text = $"{e.NewValue}s";
            }
        }

        private void StartGame_Click(object sender, RoutedEventArgs e) {
            int rounds = int.Parse(((ComboBoxItem)RoundsComboBox.SelectedItem).Content.ToString());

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
    }
}