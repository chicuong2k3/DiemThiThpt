using DiemThiThpt.Core.Entities;

namespace DiemThiThpt.Core.Interfaces;

public interface ICrawlOrchestrator
{
    Task<CrawlJob> StartCrawlAsync(int year, string? provinceCode = null);
}
