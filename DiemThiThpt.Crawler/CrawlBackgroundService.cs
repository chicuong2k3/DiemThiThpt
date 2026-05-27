using DiemThiThpt.Core.Entities;
using DiemThiThpt.Core.Interfaces;
using DiemThiThpt.Infrastructure.Data;
using DiemThiThpt.Infrastructure.Repositories;
using DiemThiThpt.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DiemThiThpt.Crawler;

public class CrawlBackgroundService : BackgroundService, ICrawlOrchestrator
{
    private readonly IServiceProvider _services;
    private readonly ILogger<CrawlBackgroundService> _logger;

    public CrawlBackgroundService(IServiceProvider services, ILogger<CrawlBackgroundService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    public async Task<CrawlJob> StartCrawlAsync(int year, string? provinceCode = null)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var job = new CrawlJob
        {
            Id = Guid.NewGuid(),
            Year = year,
            ProvinceCode = provinceCode ?? "*",
            Status = "running",
            StartedAt = DateTime.UtcNow
        };

        db.CrawlJobs.Add(job);
        await db.SaveChangesAsync();

        _ = Task.Run(() => CrawlAllAsync(job, year, provinceCode), CancellationToken.None);

        return job;
    }

    private async Task CrawlAllAsync(CrawlJob job, int year, string? provinceCode)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var clientFactory = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>();

        // Load job from this scope's context so it's tracked
        var trackedJob = await db.CrawlJobs.FindAsync([job.Id]);
        if (trackedJob == null) return;

        var sbdList = provinceCode != null
            ? SbdGenerator.Generate(provinceCode).ToArray()
            : SbdGenerator.GenerateForAllProvinces().ToArray();

        trackedJob.TotalSbd = sbdList.Length;
        await db.SaveChangesAsync();

        var crawled = 0;
        var failed = 0;
        var consecutiveNotFound = 0;
        const int maxConsecutiveNotFound = 200;
        var stop = false;

        await Parallel.ForEachAsync(sbdList, new ParallelOptions
        {
            MaxDegreeOfParallelism = 10,
            CancellationToken = CancellationToken.None
        }, async (sbd, ct) =>
        {
            if (stop || Volatile.Read(ref consecutiveNotFound) >= maxConsecutiveNotFound)
            {
                stop = true;
                return;
            }

            await Task.Delay(Random.Shared.Next(200, 500), ct);

            var httpClient = clientFactory.CreateClient("crawl");
            var crawlService = new CrawlService(httpClient);
            var result = await crawlService.CrawlAsync(sbd, year, ct);

            if (result.NotFound)
            {
                Interlocked.Increment(ref consecutiveNotFound);
            }
            else
            {
                Interlocked.Exchange(ref consecutiveNotFound, 0);

                if (result.Success && result.Data != null)
                {
                    using var innerScope = _services.CreateScope();
                    var innerRepo = new ExamScoreRepository(
                        innerScope.ServiceProvider.GetRequiredService<AppDbContext>());
                    await innerRepo.UpsertAsync(result.Data);
                    Interlocked.Increment(ref crawled);
                }
                else if (result.CaptchaDetected)
                {
                    _logger.LogWarning("Captcha detected at SBD {Sbd}", sbd);
                    Interlocked.Increment(ref failed);
                }
                else
                {
                    Interlocked.Increment(ref failed);
                }
            }
        });

        trackedJob.CrawledCount = crawled;
        trackedJob.FailedCount = failed;
        trackedJob.Status = "completed";
        trackedJob.CompletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }
}
