using Microsoft.EntityFrameworkCore;

namespace ClipClue {
    public class AppDbContext : DbContext {
        public DbSet<Song> Songs => Set<Song>();
        public DbSet<SongBlob> SongBlobs => Set<SongBlob>();
        public DbSet<Album> Albums => Set<Album>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) {
            // Creates a local SQLite file named clipclue.db next to the executable
            optionsBuilder.UseSqlite("Data Source=clipclue.db");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder) {
            // Configure Title as the primary key for Album
            modelBuilder.Entity<Album>().HasKey(a => a.Title);

            // Configure Song primary key and Album relationship using AlbumTitle
            modelBuilder.Entity<Song>().HasKey(s => s.Title);
            modelBuilder.Entity<Song>()
                .HasOne<Album>()
                .WithMany(a => a.Songs)
                .HasForeignKey(s => s.AlbumTitle);

            // Configure SongBlob primary key and 1-to-1 relationship with Song using SongTitle as foreign key
            modelBuilder.Entity<SongBlob>().HasKey(sb => sb.SongTitle);
            modelBuilder.Entity<SongBlob>()
                .HasOne(sb => sb.Song)
                .WithOne()
                .HasForeignKey<SongBlob>(sb => sb.SongTitle);
        }
    }

    public class Album {
        // Title is the Primary Key
        public string Title { get; set; } = string.Empty;
        public List<Song> Songs { get; set; } = new();
    }

    public class Song {
        // Title is the Primary Key
        public string Title { get; set; } = string.Empty;
        public string? AlbumTitle { get; set; }
    }

    public class SongBlob {
        // SongTitle is the Primary Key
        public string SongTitle { get; set; } = string.Empty;
        public byte[] Data { get; set; } = Array.Empty<byte>();
        public Song? Song { get; set; }
    }
}