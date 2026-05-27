using DiemThiThpt.Core.Entities;
using DiemThiThpt.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DiemThiThpt.Infrastructure.Repositories;

public class ExamScoreRepository
{
    private readonly AppDbContext _db;

    public ExamScoreRepository(AppDbContext db) => _db = db;

    public async Task<ExamScore?> GetBySbdAsync(string sbd, int year)
    {
        return await _db.ExamScores
            .FirstOrDefaultAsync(x => x.Sbd == sbd && x.Year == year);
    }

    public async Task<List<ExamScore>> SearchAsync(
        int? year = null,
        string? provinceCode = null,
        string? subject = null,
        double? minScore = null,
        int page = 1,
        int size = 20)
    {
        var query = _db.ExamScores.AsQueryable();

        if (year.HasValue)
            query = query.Where(x => x.Year == year.Value);
        if (!string.IsNullOrEmpty(provinceCode))
            query = query.Where(x => x.ProvinceCode == provinceCode);
        if (!string.IsNullOrEmpty(subject) && minScore.HasValue)
            query = query.Where(x =>
                x.Subjects.Any(s => s.Name == subject && s.Score >= minScore.Value));

        return await query
            .OrderBy(x => x.Sbd)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync();
    }

    public async Task UpsertAsync(ExamScore score)
    {
        var existing = await _db.ExamScores
            .FirstOrDefaultAsync(x => x.Sbd == score.Sbd && x.Year == score.Year);

        if (existing != null)
        {
            existing.ProvinceName = score.ProvinceName;
            existing.Subjects = score.Subjects;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            await _db.ExamScores.AddAsync(score);
        }

        await _db.SaveChangesAsync();
    }

    public async Task<int> CountAsync(int year, string? provinceCode = null)
    {
        var query = _db.ExamScores.Where(x => x.Year == year);
        if (!string.IsNullOrEmpty(provinceCode))
            query = query.Where(x => x.ProvinceCode == provinceCode);
        return await query.CountAsync();
    }
}
