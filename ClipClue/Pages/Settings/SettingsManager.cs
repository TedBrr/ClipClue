using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Media;

namespace ClipClue.Pages.Settings {
    public enum ColourTheme {
        ClassicBrown,
        Violet,
        Green,
        Blue,
        Red
    }

    public class SettingsManager : INotifyPropertyChanged {
        private const string FilePath = "AppOptions.json";

        private ColourTheme _colourScheme = ColourTheme.ClassicBrown;
        public ColourTheme ColourScheme {
            get => _colourScheme;
            set {
                if (_colourScheme != value) {
                    _colourScheme = value;
                    OnPropertyChanged(nameof(ColourScheme));
                    ApplyColourScheme();
                    Save();
                }
            }
        }

        private bool _storeSongsInDatabase = true;
        public bool StoreSongsInDatabase {
            get => _storeSongsInDatabase;
            set {
                if (_storeSongsInDatabase != value) {
                    _storeSongsInDatabase = value;
                    OnPropertyChanged(nameof(StoreSongsInDatabase));
                    Save();
                    WipeDatabase();
                }
            }
        }

        public static void WipeDatabase() {
            try {
                // Clear all records from the database and reset SQLite autoincrement sequences[cite: 4, 13]
                using (var context = new AppDbContext()) {
                    context.Database.EnsureCreated();
                    context.TrackBlobs.RemoveRange(context.TrackBlobs);
                    context.Tracks.RemoveRange(context.Tracks);
                    context.Albums.RemoveRange(context.Albums);
                    context.SaveChanges();

                    // Reset SQLite autoincrement primary key sequences back to 0
                    context.Database.ExecuteSqlRaw("DELETE FROM sqlite_sequence;");

                    // Reclaim physical disk space and shrink the database file size
                    context.Database.ExecuteSqlRaw("VACUUM;");
                }

                // Clear files inside AlbumCovers folder[cite: 13]
                string coversDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AlbumCovers");
                if (Directory.Exists(coversDir)) {
                    foreach (var file in Directory.GetFiles(coversDir)) {
                        try { File.Delete(file); } catch { }
                    }
                }
            } catch (Exception) {
                // Handle or ignore cleanup errors[cite: 2, 13]
            }
        }

        private int _clipDuration = 5;
        public int ClipDuration {
            get => _clipDuration;
            set {
                if (_clipDuration != value) {
                    _clipDuration = value;
                    OnPropertyChanged(nameof(ClipDuration));
                    Save();
                }
            }
        }

        public SettingsManager() {
            Load();
            ApplyColourScheme();
        }

        public void Load() {
            try {
                if (File.Exists(FilePath)) {
                    string json = File.ReadAllText(FilePath);
                    var options = JsonSerializer.Deserialize<SettingsData>(json, new JsonSerializerOptions {
                        Converters = { new JsonStringEnumConverter() }
                    });

                    if (options != null) {
                        _colourScheme = options.ColourScheme;
                        _storeSongsInDatabase = options.StoreSongsInDatabase;
                        _clipDuration = options.ClipDuration;
                    }
                }
            } catch (Exception) {
                // Fallback to default values if the file is missing or corrupted
            }
        }

        public void Save() {
            try {
                var options = new SettingsData {
                    ColourScheme = _colourScheme,
                    StoreSongsInDatabase = _storeSongsInDatabase,
                    ClipDuration = _clipDuration
                };

                string json = JsonSerializer.Serialize(options, new JsonSerializerOptions {
                    WriteIndented = true,
                    Converters = { new JsonStringEnumConverter() }
                });

                File.WriteAllText(FilePath, json);
            } catch (Exception) {
                // Handle or log serialization errors if necessary
            }
        }

        public void ApplyColourScheme() {
            Color primary, primaryHover, primaryPressed;
            Color bg, cardBg, textPrimary, textSecondary, border, lightBg;

            switch (_colourScheme) {
                case ColourTheme.Violet:
                    primary = (Color)ColorConverter.ConvertFromString("#7c3aed");
                    primaryHover = (Color)ColorConverter.ConvertFromString("#6d28d9");
                    primaryPressed = (Color)ColorConverter.ConvertFromString("#5b21b6");
                    bg = (Color)ColorConverter.ConvertFromString("#f8fafc");
                    cardBg = (Color)ColorConverter.ConvertFromString("#ffffff");
                    textPrimary = (Color)ColorConverter.ConvertFromString("#0f172a");
                    textSecondary = (Color)ColorConverter.ConvertFromString("#64748b");
                    border = (Color)ColorConverter.ConvertFromString("#e2e8f0");
                    lightBg = (Color)ColorConverter.ConvertFromString("#f1f5f9");
                    break;
                case ColourTheme.Green:
                    primary = (Color)ColorConverter.ConvertFromString("#16a34a");
                    primaryHover = (Color)ColorConverter.ConvertFromString("#15803d");
                    primaryPressed = (Color)ColorConverter.ConvertFromString("#166534");
                    bg = (Color)ColorConverter.ConvertFromString("#f0fdf4");
                    cardBg = (Color)ColorConverter.ConvertFromString("#ffffff");
                    textPrimary = (Color)ColorConverter.ConvertFromString("#052e16");
                    textSecondary = (Color)ColorConverter.ConvertFromString("#166534");
                    border = (Color)ColorConverter.ConvertFromString("#bbf7d0");
                    lightBg = (Color)ColorConverter.ConvertFromString("#dcfce7");
                    break;
                case ColourTheme.Blue:
                    primary = (Color)ColorConverter.ConvertFromString("#2563eb");
                    primaryHover = (Color)ColorConverter.ConvertFromString("#1d4ed8");
                    primaryPressed = (Color)ColorConverter.ConvertFromString("#1e40af");
                    bg = (Color)ColorConverter.ConvertFromString("#eff6ff");
                    cardBg = (Color)ColorConverter.ConvertFromString("#ffffff");
                    textPrimary = (Color)ColorConverter.ConvertFromString("#1e3a8a");
                    textSecondary = (Color)ColorConverter.ConvertFromString("#3b82f6");
                    border = (Color)ColorConverter.ConvertFromString("#bfdbfe");
                    lightBg = (Color)ColorConverter.ConvertFromString("#dbeafe");
                    break;
                case ColourTheme.Red:
                    primary = (Color)ColorConverter.ConvertFromString("#dc2626");
                    primaryHover = (Color)ColorConverter.ConvertFromString("#b91c1c");
                    primaryPressed = (Color)ColorConverter.ConvertFromString("#991b1b");
                    bg = (Color)ColorConverter.ConvertFromString("#fef2f2");
                    cardBg = (Color)ColorConverter.ConvertFromString("#ffffff");
                    textPrimary = (Color)ColorConverter.ConvertFromString("#450a0a");
                    textSecondary = (Color)ColorConverter.ConvertFromString("#7f1d1d");
                    border = (Color)ColorConverter.ConvertFromString("#fecaca");
                    lightBg = (Color)ColorConverter.ConvertFromString("#fee2e2");
                    break;
                case ColourTheme.ClassicBrown:
                default:
                    primary = (Color)ColorConverter.ConvertFromString("#cd6e00");
                    primaryHover = (Color)ColorConverter.ConvertFromString("#b56200");
                    primaryPressed = (Color)ColorConverter.ConvertFromString("#9e5500");
                    bg = (Color)ColorConverter.ConvertFromString("#FDFCFB");
                    cardBg = (Color)ColorConverter.ConvertFromString("#ffffff");
                    textPrimary = (Color)ColorConverter.ConvertFromString("#1A120B");
                    textSecondary = (Color)ColorConverter.ConvertFromString("#716051");
                    border = (Color)ColorConverter.ConvertFromString("#E3DDD7");
                    lightBg = (Color)ColorConverter.ConvertFromString("#F1EDE9");
                    break;
            }

            var res = Application.Current.Resources;
            res["PrimaryBrush"] = new SolidColorBrush(primary);
            res["PrimaryHoverBrush"] = new SolidColorBrush(primaryHover);
            res["PrimaryPressedBrush"] = new SolidColorBrush(primaryPressed);
            res["BackgroundBrush"] = new SolidColorBrush(bg);
            res["CardBackgroundBrush"] = new SolidColorBrush(cardBg);
            res["TextPrimaryBrush"] = new SolidColorBrush(textPrimary);
            res["TextSecondaryBrush"] = new SolidColorBrush(textSecondary);
            res["BorderBrushKey"] = new SolidColorBrush(border);
            res["LightBackgroundBrush"] = new SolidColorBrush(lightBg);
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public class SettingsData {
        public ColourTheme ColourScheme { get; set; } = ColourTheme.ClassicBrown;
        public bool StoreSongsInDatabase { get; set; } = false;
        public int ClipDuration { get; set; } = 5;
    }
}