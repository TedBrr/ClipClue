using System.Windows;
using System.Windows.Controls;

namespace ClipClue.Pages {
    public partial class HomePage : Page {
        public HomePage() {
            InitializeComponent();
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e) {
            NavigationService.Navigate(new Play.PlayPage());
        }

        private void EditTracksButton_Click(object sender, RoutedEventArgs e) {
            NavigationService.Navigate(new EditTracksPage());
        }

        private void EditAlbumsButton_Click(object sender, RoutedEventArgs e) {
            NavigationService.Navigate(new EditAlbumsPage());
        }

        private void EditSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new Settings.EditSettingsPage());
        }

        private void QuitButton_Click(object sender, RoutedEventArgs e) {
            Application.Current.Shutdown();
        }
    }
}