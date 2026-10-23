using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace ClipClue {
    public class AppDbContext : DbContext {
        public DbSet<Song> Songs => Set<Song>();
        public DbSet<Album> Albums => Set<Album>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) {
            // Creates a local SQLite file named clipclue.db next to the executable
            optionsBuilder.UseSqlite("Data Source=clipclue.db");
        }
    }

    public class Album {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public List<Song> Songs { get; set; } = new();
    }

    public class Song {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public byte[] SongData { get; set; } = Array.Empty<byte>();

        // Foreign Key
        public int? AlbumId { get; set; }
        public Album? Album { get; set; }
    }
}