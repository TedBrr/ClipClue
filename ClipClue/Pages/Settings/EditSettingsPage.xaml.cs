using System.Windows;
using System.Windows.Controls;

namespace ClipClue.Pages.Settings
{
    public partial class EditSettingsPage : Page
    {
        public EditSettingsPage()
        {
            InitializeComponent();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            // Handle navigation back or discarding changes
            NavigationService?.GoBack();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            // Handle saving settings logic (e.g., updating configuration files or app properties)

            // If StoreSongsCheckBox state changed, remind the user about the restart requirement
            if (StoreSongsCheckBox.IsChecked == true)
            {
                // Optional notification
            }

            NavigationService?.GoBack();
        }
    }
}