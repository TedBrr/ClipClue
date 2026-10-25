using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace ClipClue.Pages.Play {
    public partial class PlayPage : Page {
        public PlayPage() {
            InitializeComponent();
        }

        private void GuessSong_Click(object sender, RoutedEventArgs e) {
            NavigationService.Navigate(new GameOptionsPage(true));
        }

        private void GuessAlbum_Click(object sender, RoutedEventArgs e) {
            NavigationService.Navigate(new GameOptionsPage(false));
        }

        private void Back_Click(object sender, RoutedEventArgs e) => NavigationService.GoBack();
    }
}