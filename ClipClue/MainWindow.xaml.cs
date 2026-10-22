using System.Windows;

namespace ClipClue {
    public partial class MainWindow : Window {
        public MainWindow() {
            InitializeComponent();

            // Navigate to the initial home menu page upon startup
            MainFrame.Navigate(new Pages.HomePage());
        }
    }
}