using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using Microsoft.EntityFrameworkCore;

namespace ClipClue.Pages {
    public partial class EditAlbumsPage : Page {
        private AppDbContext _context = new();

        public EditAlbumsPage() {
            InitializeComponent();
            LoadData();
        }

        private void LoadData() {
            _context.Database.EnsureCreated();

            // Load albums into memory for WPF data binding
            _context.Albums.Load();

            // Bind the DataGrid directly to EF Core's local collection tracking changes
            AlbumsDataGrid.ItemsSource = _context.Albums.Local.ToObservableCollection();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e) {
            // Saves any new, renamed, or deleted albums back to SQLite
            _context.SaveChanges();
            MessageBox.Show("Album changes saved successfully!", "ClipClue", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BackButton_Click(object sender, RoutedEventArgs e) {
            // Clean up the context when leaving the page
            _context.Dispose();
            NavigationService.GoBack();
        }
    }
}