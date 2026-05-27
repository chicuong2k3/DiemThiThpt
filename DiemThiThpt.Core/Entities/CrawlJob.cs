namespace DiemThiThpt.Core.Entities;

public class CrawlJob
{
    public Guid Id { get; set; }
    public int Year { get; set; }
    public string ProvinceCode { get; set; } = string.Empty;
    public int TotalSbd { get; set; }
    public int CrawledCount { get; set; }
    public int FailedCount { get; set; }
    public string Status { get; set; } = "pending";
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
