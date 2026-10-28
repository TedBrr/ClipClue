using ClipClue.Pages.Settings;
using System.Windows;
using System.Windows.Controls;

namespace ClipClue.Pages.Settings {
    public partial class EditSettingsPage : Page {
        private SettingsManager _settingsManager;

        public EditSettingsPage() : this(new SettingsManager()) {
        }

        public EditSettingsPage(SettingsManager settingsManager) {
            InitializeComponent();
            _settingsManager = settingsManager;
            LoadSettingsToUI();
        }

        private void LoadSettingsToUI() {
            // Map the enum value to the corresponding ComboBox item text
            string targetColourText = _settingsManager.ColourScheme switch {
                ColourTheme.Violet => "Violet",
                ColourTheme.Green => "Green",
                ColourTheme.Blue => "Blue",
                ColourTheme.Red => "Red",
                ColourTheme.ClassicBrown => "Classic Brown (Default)",
                _ => "Classic Brown (Default)"
            };

            foreach (ComboBoxItem item in ColourSchemeComboBox.Items) {
                if (item.Content?.ToString() == targetColourText) {
                    item.IsSelected = true;
                    break;
                }
            }

            StoreSongsCheckBox.IsChecked = _settingsManager.StoreSongsInDatabase;

            string targetDurationText = $"{_settingsManager.ClipDuration} Second{(_settingsManager.ClipDuration == 1 ? "" : "s")}";
            foreach (ComboBoxItem item in ClipDurationComboBox.Items) {
                if (item.Content?.ToString() == targetDurationText) {
                    item.IsSelected = true;
                    break;
                }
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e) {
            NavigationService?.GoBack();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e) {
            if (ColourSchemeComboBox.SelectedItem is ComboBoxItem selectedSchemeItem) {
                string schemeText = selectedSchemeItem.Content?.ToString() ?? "Classic Brown (Default)";

                // Map the selected ComboBox text back to the ColourTheme enum
                _settingsManager.ColourScheme = schemeText switch {
                    "Violet" => ColourTheme.Violet,
                    "Green" => ColourTheme.Green,
                    "Blue" => ColourTheme.Blue,
                    "Red" => ColourTheme.Red,
                    _ => ColourTheme.ClassicBrown
                };
            }

            bool newStoreSongsValue = StoreSongsCheckBox.IsChecked ?? false;
            if (newStoreSongsValue != _settingsManager.StoreSongsInDatabase) {
                MessageBoxResult result = MessageBox.Show(
                    "Some changes require the database to be cleared and reset, are you sure?",
                    "Confirm Database Reset",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result != MessageBoxResult.Yes) {
                    StoreSongsCheckBox.IsChecked = !StoreSongsCheckBox.IsChecked;
                    return; // Abort save if user declines
                }

                _settingsManager.StoreSongsInDatabase = newStoreSongsValue;
            }


            if (ClipDurationComboBox.SelectedItem is ComboBoxItem selectedDurationItem) {
                string durationStr = selectedDurationItem.Content?.ToString() ?? "5 Seconds";
                if (int.TryParse(durationStr.Split(' ')[0], out int duration)) {
                    _settingsManager.ClipDuration = duration;
                }
            }

            _settingsManager.ApplyColourScheme();

            NavigationService?.GoBack();
        }
    }
}