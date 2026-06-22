using ImportadorArchivosApi.Models;
using Microsoft.EntityFrameworkCore;

namespace ImportadorArchivosApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<ImportedFile> ImportedFiles => Set<ImportedFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ImportedFile>(entity =>
        {
            entity.ToTable("ImportedFiles");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.FileName)
                .HasMaxLength(300)
                .IsRequired();

            entity.Property(x => x.FileSizeBytes)
                .IsRequired();

            entity.Property(x => x.FileType)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.ImportedAt)
                .IsRequired();

            entity.HasIndex(x => x.FileName);
        });
    }
}