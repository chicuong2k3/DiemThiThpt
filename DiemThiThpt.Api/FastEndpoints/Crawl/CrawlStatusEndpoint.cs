using DiemThiThpt.Infrastructure.Data;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace DiemThiThpt.Api.FastEndpoints.Crawl;

public class CrawlStatusEndpoint : EndpointWithoutRequest
{
    private readonly AppDbContext _db;

    public CrawlStatusEndpoint(AppDbContext db) => _db = db;

    public override void Configure()
    {
        Get("/api/crawl/status/{jobId:guid}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var jobId = Route<Guid>("jobId");
        var job = await _db.CrawlJobs.FindAsync([jobId], cancellationToken: ct);
        if (job == null)
        {
            await SendNotFoundAsync(ct);
            return;
        }
        await SendOkAsync(job, ct);
    }
}
