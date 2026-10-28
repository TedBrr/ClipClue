using System.Windows;
using System.Windows.Controls;
using ClipClue.Pages.Settings;

namespace ClipClue.Pages
{
    public partial class HomePage : Page
    {
        private SettingsManager _settingsManager;

        public HomePage()
        {
            InitializeComponent();
            _settingsManager = new SettingsManager();
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new Play.PlayPage(_settingsManager));
        }

        private void EditTracksButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new EditTracksPage(_settingsManager));
        }

        private void EditAlbumsButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new EditAlbumsPage(_settingsManager));
        }

        private void EditSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new EditSettingsPage(_settingsManager));
        }

        private void QuitButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}