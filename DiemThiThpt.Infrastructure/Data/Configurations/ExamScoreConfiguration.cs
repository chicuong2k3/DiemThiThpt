using DiemThiThpt.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DiemThiThpt.Infrastructure.Data.Configurations;

public class ExamScoreConfiguration : IEntityTypeConfiguration<ExamScore>
{
    public void Configure(EntityTypeBuilder<ExamScore> builder)
    {
        builder.HasKey(x => new { x.Sbd, x.Year });
        builder.Property(x => x.Sbd).HasMaxLength(8);
        builder.Property(x => x.ProvinceCode).HasMaxLength(2);
        builder.Property(x => x.ProvinceName).HasMaxLength(100);

        builder.OwnsMany(x => x.Subjects, sb =>
        {
            sb.Property(s => s.Name).HasMaxLength(50);
        });
    }
}
