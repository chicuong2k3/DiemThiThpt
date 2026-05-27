using DiemThiThpt.Core.Entities;
using DiemThiThpt.Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;

namespace DiemThiThpt.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public DbSet<ExamScore> ExamScores => Set<ExamScore>();
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<CrawlJob> CrawlJobs => Set<CrawlJob>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new ExamScoreConfiguration());
        modelBuilder.ApplyConfiguration(new ProvinceConfiguration());

        modelBuilder.Entity<CrawlJob>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).HasMaxLength(20);
            e.Property(x => x.ProvinceCode).HasMaxLength(2);
        });
    }
}
