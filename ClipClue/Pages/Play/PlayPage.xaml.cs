using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace ClipClue.Pages.Play {
    public partial class PlayPage : Page {
        private AppDbContext _context = new();
        private bool _hasSongs;

        public PlayPage() {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e) {
            if (_context == null) {
                _context = new AppDbContext();
            }
            _context.Database.EnsureCreated();
            CheckSongsAndShowError();
        }

        private void CheckSongsAndShowError() {
            try {
                _hasSongs = _context.Songs.Any();
            } catch {
                _hasSongs = false;
            }

            if (!_hasSongs) {
                NoSongsWarningBanner.Visibility = Visibility.Visible;
                GuessSongButton.IsEnabled = false;
                GuessAlbumButton.IsEnabled = false;
            } else {
                NoSongsWarningBanner.Visibility = Visibility.Collapsed;
                GuessSongButton.IsEnabled = true;
                GuessAlbumButton.IsEnabled = true;
            }
        }

        private void GuessSong_Click(object sender, RoutedEventArgs e) {
            if (!_hasSongs) return;
            NavigationService.Navigate(new GameOptionsPage(true));
        }

        private void GuessAlbum_Click(object sender, RoutedEventArgs e) {
            if (!_hasSongs) return;
            NavigationService.Navigate(new GameOptionsPage(false));
        }

        private void Back_Click(object sender, RoutedEventArgs e) => NavigationService.GoBack();

        private void Page_Unloaded(object sender, RoutedEventArgs e) {
            try {
                _context?.Dispose();
            } catch { }
            _context = null!;
        }
    }
}