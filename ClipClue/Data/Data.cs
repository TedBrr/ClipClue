using Microsoft.EntityFrameworkCore;

namespace ClipClue {
    public class AppDbContext : DbContext {
        public DbSet<Track> Tracks => Set<Track>();
        public DbSet<TrackBlob> TrackBlobs => Set<TrackBlob>();
        public DbSet<Album> Albums => Set<Album>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) {
            // Creates a local SQLite file named clipclue.db next to the executable
            optionsBuilder.UseSqlite("Data Source=clipclue.db");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder) {
            // Configure the Album relationship using AlbumId
            modelBuilder.Entity<Track>()
                .HasOne<Album>()
                .WithMany(a => a.Tracks)
                .HasForeignKey(s => s.AlbumId);

            // Configure TrackBlob primary key and 1-to-1 relationship with Track using TrackId
            modelBuilder.Entity<TrackBlob>().HasKey(sb => sb.TrackId);
            modelBuilder.Entity<TrackBlob>()
                .HasOne(sb => sb.Track)
                .WithOne()
                .HasForeignKey<TrackBlob>(sb => sb.TrackId);
        }
    }

    public class Album {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public List<Track> Tracks { get; set; } = new();
    }

    public class Track {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int? AlbumId { get; set; }
        public string? FilePath { get; set; }
    }

    public class TrackBlob {
        // TrackId is the Primary Key and Foreign Key
        public int TrackId { get; set; }
        public byte[] Data { get; set; } = Array.Empty<byte>();
        public Track? Track { get; set; }
    }
}