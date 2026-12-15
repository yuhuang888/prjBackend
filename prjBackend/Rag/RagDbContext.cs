using Microsoft.EntityFrameworkCore;

namespace prjBackend.Rag
{
    /// <summary>
    /// 只管 RagChunks 這張表。跟 AppDbContext 連同一個資料庫，但分開管理。
    /// </summary>
    public class RagDbContext : DbContext
    {
        public RagDbContext(DbContextOptions<RagDbContext> options)
            : base(options)
        {
        }

        public DbSet<RagChunkEntity> RagChunks { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<RagChunkEntity>(entity =>
            {
                entity.ToTable("RagChunks");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id).HasMaxLength(200);
                entity.Property(e => e.SourceType).HasMaxLength(20);
                entity.Property(e => e.SourceId).HasMaxLength(200);
                entity.Property(e => e.Title).HasMaxLength(300);
                entity.Property(e => e.Url).HasMaxLength(1000);
                entity.Property(e => e.CarBrand).HasMaxLength(50);
                entity.Property(e => e.CarModel).HasMaxLength(50);
                entity.Property(e => e.ContentHash).HasColumnType("char(64)");
                entity.Property(e => e.Embedding).HasColumnType("vector(1024)");
                entity.Property(e => e.EmbeddingModel).HasMaxLength(50);
                entity.Property(e => e.UpdatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            });
        }
    }
}