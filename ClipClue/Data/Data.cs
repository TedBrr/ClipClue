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
            // Configure the Album relationship using AlbumId
            modelBuilder.Entity<Song>()
                .HasOne<Album>()
                .WithMany(a => a.Songs)
                .HasForeignKey(s => s.AlbumId);

            // Configure SongBlob primary key and 1-to-1 relationship with Song using SongId
            modelBuilder.Entity<SongBlob>().HasKey(sb => sb.SongId);
            modelBuilder.Entity<SongBlob>()
                .HasOne(sb => sb.Song)
                .WithOne()
                .HasForeignKey<SongBlob>(sb => sb.SongId);
        }
    }

    public class Album {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? CoverImagePath { get; set; }
        public List<Song> Songs { get; set; } = new();
    }

    public class Song {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int? AlbumId { get; set; }
    }

    public class SongBlob {
        // SongId is the Primary Key and Foreign Key
        public int SongId { get; set; }
        public byte[] Data { get; set; } = Array.Empty<byte>();
        public Song? Song { get; set; }
    }
}