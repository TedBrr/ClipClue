using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace ClipClue.Pages.Play {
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
            string clipPoint = ((ComboBoxItem)ClipPointComboBox.SelectedItem).Content.ToString();
            double clipLength = ClipLengthSlider.Value;

            // TODO: Navigate to the active gameplay page passing your options (_gameMode, rounds, clipPoint, clipLength)
            MessageBox.Show($"Starting {_isTitleMode}!\n• Rounds: {rounds}\n• Starting Point: {clipPoint}\n• Clip Length: {clipLength}s", "Game Started", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Back_Click(object sender, RoutedEventArgs e) {
            NavigationService.GoBack();
        }
    }
}