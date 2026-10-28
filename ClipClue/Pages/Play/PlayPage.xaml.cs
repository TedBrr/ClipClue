using ClipClue.Pages.Settings;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace ClipClue.Pages.Play
{
    public partial class PlayPage : Page
    {
        private AppDbContext _context = new();
        private bool _hasTracks;
        private SettingsManager _settingsManager;

        public PlayPage() : this(new SettingsManager()) { }

        public PlayPage(SettingsManager settingsManager)
        {
            _settingsManager = settingsManager;
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (_context == null)
            {
                _context = new AppDbContext();
            }
            _context.Database.EnsureCreated();
            CheckTracksAndShowError();
        }

        private void CheckTracksAndShowError()
        {
            try
            {
                _hasTracks = _context.Tracks.Any();
            }
            catch
            {
                _hasTracks = false;
            }

            if (!_hasTracks)
            {
                NoTracksWarningBanner.Visibility = Visibility.Visible;
                GuessTrackButton.IsEnabled = false;
                GuessAlbumButton.IsEnabled = false;
            }
            else
            {
                NoTracksWarningBanner.Visibility = Visibility.Collapsed;
                GuessTrackButton.IsEnabled = true;
                GuessAlbumButton.IsEnabled = true;
            }
        }

        private void GuessTrack_Click(object sender, RoutedEventArgs e)
        {
            if (!_hasTracks) return;
            NavigationService.Navigate(new GameOptionsPage(true, _settingsManager));
        }

        private void GuessAlbum_Click(object sender, RoutedEventArgs e)
        {
            if (!_hasTracks) return;
            NavigationService.Navigate(new GameOptionsPage(false, _settingsManager));
        }

        private void Back_Click(object sender, RoutedEventArgs e) => NavigationService.GoBack();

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