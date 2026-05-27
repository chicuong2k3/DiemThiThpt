using DiemThiThpt.Core.Interfaces;
using FastEndpoints;

namespace DiemThiThpt.Api.FastEndpoints.Crawl;

public class StartCrawlRequest
{
    public int Year { get; set; } = 2021;
    public string? ProvinceCode { get; set; }
}

public class StartCrawlEndpoint : Endpoint<StartCrawlRequest>
{
    private readonly ICrawlOrchestrator _crawler;

    public StartCrawlEndpoint(ICrawlOrchestrator crawler) => _crawler = crawler;

    public override void Configure()
    {
        Post("/api/crawl/start");
        AllowAnonymous();
    }

    public override async Task HandleAsync(StartCrawlRequest req, CancellationToken ct)
    {
        var job = await _crawler.StartCrawlAsync(req.Year, req.ProvinceCode);
        await SendOkAsync(job, ct);
    }
}
