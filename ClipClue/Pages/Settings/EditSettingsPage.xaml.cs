using System.Windows;
using System.Windows.Controls;

namespace ClipClue.Pages.Settings
{
    public partial class EditSettingsPage : Page
    {
        private SettingsManager _settingsManager;

        public EditSettingsPage() : this(new SettingsManager())
        {
        }

        public EditSettingsPage(SettingsManager settingsManager)
        {
            InitializeComponent();
            _settingsManager = settingsManager;
            LoadSettingsToUI();
        }

        private void LoadSettingsToUI()
        {
            foreach (ComboBoxItem item in ColourSchemeComboBox.Items)
            {
                if (item.Content?.ToString() == _settingsManager.ColourScheme)
                {
                    item.IsSelected = true;
                    break;
                }
            }

            StoreSongsCheckBox.IsChecked = _settingsManager.StoreSongsInDatabase;

            string targetDurationText = $"{_settingsManager.ClipDuration} Second{(_settingsManager.ClipDuration == 1 ? "" : "s")}";
            foreach (ComboBoxItem item in ClipDurationComboBox.Items)
            {
                if (item.Content?.ToString() == targetDurationText)
                {
                    item.IsSelected = true;
                    break;
                }
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (ColourSchemeComboBox.SelectedItem is ComboBoxItem selectedSchemeItem)
            {
                _settingsManager.ColourScheme = selectedSchemeItem.Content?.ToString() ?? "Classic Brown (Default)";
            }

            _settingsManager.StoreSongsInDatabase = StoreSongsCheckBox.IsChecked ?? false;

            if (ClipDurationComboBox.SelectedItem is ComboBoxItem selectedDurationItem)
            {
                string durationStr = selectedDurationItem.Content?.ToString() ?? "5 Seconds";
                if (int.TryParse(durationStr.Split(' ')[0], out int duration))
                {
                    _settingsManager.ClipDuration = duration;
                }
            }

            _settingsManager.ApplyColourScheme();

            if (StoreSongsCheckBox.IsChecked == true)
            {
                // Restart requirement note if applicable
            }

            NavigationService?.GoBack();
        }
    }
}