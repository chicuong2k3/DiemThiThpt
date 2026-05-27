using DiemThiThpt.Infrastructure.Data;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace DiemThiThpt.Api.FastEndpoints.Crawl;

public class CrawlStatsEndpoint : EndpointWithoutRequest
{
    private readonly AppDbContext _db;

    public CrawlStatsEndpoint(AppDbContext db) => _db = db;

    public override void Configure()
    {
        Get("/api/crawl/stats");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var year = Query<int>("year");
        var total = await _db.ExamScores.CountAsync(x => x.Year == year, ct);
        var byProvince = await _db.ExamScores
            .Where(x => x.Year == year)
            .GroupBy(x => x.ProvinceCode)
            .Select(g => new { ProvinceCode = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        await SendOkAsync(new { Total = total, ByProvince = byProvince }, ct);
    }
}
