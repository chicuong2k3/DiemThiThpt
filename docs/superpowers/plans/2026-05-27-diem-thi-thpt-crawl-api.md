# DiemThiThpt Crawl & API Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a system to crawl exam scores from vietnamnet.vn, store in PostgreSQL, and expose FastEndpoints API for lookup.

**Architecture:** .NET 10 monolith with Core/Infrastructure/Crawler/Api layers. FastEndpoints replaces controllers. PostgreSQL via Docker Compose. HtmlAgilityPack for HTML parsing. Polly for retry.

**Tech Stack:** .NET 10, FastEndpoints, EF Core + Npgsql, HtmlAgilityPack, Polly, Docker Compose

---

## File Structure

```
DiemThiThpt/
├── DiemThiThpt.Core/
│   ├── DiemThiThpt.Core.csproj
│   └── Entities/
│       ├── ExamScore.cs
│       ├── Province.cs
│       └── CrawlJob.cs
├── DiemThiThpt.Infrastructure/
│   ├── DiemThiThpt.Infrastructure.csproj
│   ├── Data/
│   │   ├── AppDbContext.cs
│   │   └── Configurations/
│   │       ├── ExamScoreConfiguration.cs
│   │       └── ProvinceConfiguration.cs
│   ├── Services/
│   │   ├── SbdGenerator.cs
│   │   ├── CrawlService.cs
│   │   └── ProvinceSeedData.cs
│   └── Repositories/
│       ├── ExamScoreRepository.cs
│       └── ProvinceRepository.cs
├── DiemThiThpt.Crawler/
│   ├── DiemThiThpt.Crawler.csproj
│   └── CrawlBackgroundService.cs
├── DiemThiThpt.Api/
│   ├── DiemThiThpt.Api.csproj (modified)
│   ├── Program.cs (modified)
│   ├── appsettings.json (modified)
│   ├── FastEndpoints/
│   │   ├── Scores/
│   │   │   ├── GetScoreBySbdEndpoint.cs
│   │   │   └── SearchScoresEndpoint.cs
│   │   ├── Provinces/
│   │   │   └── ListProvincesEndpoint.cs
│   │   └── Crawl/
│   │       ├── StartCrawlEndpoint.cs
│   │       ├── CrawlStatusEndpoint.cs
│   │       └── CrawlStatsEndpoint.cs
│   └── Dockerfile
├── docker-compose.yml
└── DiemThiThpt.slnx (modified)
```

### Task 1: Create Core project with entities

**Files:**
- Create: `DiemThiThpt.Core/DiemThiThpt.Core.csproj`
- Create: `DiemThiThpt.Core/Entities/ExamScore.cs`
- Create: `DiemThiThpt.Core/Entities/Province.cs`
- Create: `DiemThiThpt.Core/Entities/CrawlJob.cs`

- [ ] **Step 1: Create Core csproj**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

- [ ] **Step 2: Create ExamScore entity**

```csharp
namespace DiemThiThpt.Core.Entities;

public class ExamScore
{
    public string Sbd { get; set; } = string.Empty;
    public int Year { get; set; }
    public string ProvinceCode { get; set; } = string.Empty;
    public string ProvinceName { get; set; } = string.Empty;
    public List<SubjectScore> Subjects { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class SubjectScore
{
    public string Name { get; set; } = string.Empty;
    public double? Score { get; set; }
}
```

- [ ] **Step 3: Create Province entity**

```csharp
namespace DiemThiThpt.Core.Entities;

public class Province
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
```

- [ ] **Step 4: Create CrawlJob entity**

```csharp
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
```

### Task 2: Create Infrastructure project

**Files:**
- Create: `DiemThiThpt.Infrastructure/DiemThiThpt.Infrastructure.csproj`
- Create: `DiemThiThpt.Infrastructure/Data/AppDbContext.cs`
- Create: `DiemThiThpt.Infrastructure/Data/Configurations/ExamScoreConfiguration.cs`
- Create: `DiemThiThpt.Infrastructure/Data/Configurations/ProvinceConfiguration.cs`
- Create: `DiemThiThpt.Infrastructure/Services/ProvinceSeedData.cs`
- Create: `DiemThiThpt.Infrastructure/Services/SbdGenerator.cs`
- Create: `DiemThiThpt.Infrastructure/Services/CrawlService.cs`
- Create: `DiemThiThpt.Infrastructure/Repositories/ExamScoreRepository.cs`
- Create: `DiemThiThpt.Infrastructure/Repositories/ProvinceRepository.cs`

- [ ] **Step 1: Create Infrastructure csproj**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore" Version="10.0.0-preview.*" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="10.0.0-preview.*" />
    <PackageReference Include="HtmlAgilityPack" Version="1.11.*" />
    <PackageReference Include="Polly.Core" Version="8.*" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\DiemThiThpt.Core\DiemThiThpt.Core.csproj" />
  </ItemGroup>
</Project>
```

Use `dotnet add package` commands to resolve exact versions.

- [ ] **Step 2: Create AppDbContext**

```csharp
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
```

- [ ] **Step 3: Create ExamScoreConfiguration**

```csharp
using DiemThiThpt.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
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
```

- [ ] **Step 4: Create ProvinceConfiguration**

```csharp
using DiemThiThpt.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DiemThiThpt.Infrastructure.Data.Configurations;

public class ProvinceConfiguration : IEntityTypeConfiguration<Province>
{
    public void Configure(EntityTypeBuilder<Province> builder)
    {
        builder.HasKey(x => x.Code);
        builder.Property(x => x.Code).HasMaxLength(2);
        builder.Property(x => x.Name).HasMaxLength(100);
    }
}
```

- [ ] **Step 5: Create ProvinceSeedData**

```csharp
using DiemThiThpt.Core.Entities;

namespace DiemThiThpt.Infrastructure.Services;

public static class ProvinceSeedData
{
    public static readonly Province[] All = [
        new() { Code = "01", Name = "Hà Nội" },
        new() { Code = "02", Name = "TP. Hồ Chí Minh" },
        new() { Code = "03", Name = "Hải Phòng" },
        new() { Code = "04", Name = "Đà Nẵng" },
        new() { Code = "05", Name = "Hà Giang" },
        new() { Code = "06", Name = "Cao Bằng" },
        new() { Code = "07", Name = "Lai Châu" },
        new() { Code = "08", Name = "Lào Cai" },
        new() { Code = "09", Name = "Tuyên Quang" },
        new() { Code = "10", Name = "Lạng Sơn" },
        new() { Code = "11", Name = "Bắc Kạn" },
        new() { Code = "12", Name = "Thái Nguyên" },
        new() { Code = "13", Name = "Yên Bái" },
        new() { Code = "14", Name = "Sơn La" },
        new() { Code = "15", Name = "Phú Thọ" },
        new() { Code = "16", Name = "Vĩnh Phúc" },
        new() { Code = "17", Name = "Quảng Ninh" },
        new() { Code = "18", Name = "Bắc Giang" },
        new() { Code = "19", Name = "Bắc Ninh" },
        new() { Code = "21", Name = "Hải Dương" },
        new() { Code = "22", Name = "Hưng Yên" },
        new() { Code = "23", Name = "Hòa Bình" },
        new() { Code = "24", Name = "Hà Nam" },
        new() { Code = "25", Name = "Nam Định" },
        new() { Code = "26", Name = "Thái Bình" },
        new() { Code = "27", Name = "Ninh Bình" },
        new() { Code = "28", Name = "Thanh Hóa" },
        new() { Code = "29", Name = "Nghệ An" },
        new() { Code = "30", Name = "Hà Tĩnh" },
        new() { Code = "31", Name = "Quảng Bình" },
        new() { Code = "32", Name = "Quảng Trị" },
        new() { Code = "33", Name = "Thừa Thiên Huế" },
        new() { Code = "34", Name = "Quảng Nam" },
        new() { Code = "35", Name = "Quảng Ngãi" },
        new() { Code = "36", Name = "Kon Tum" },
        new() { Code = "37", Name = "Bình Định" },
        new() { Code = "38", Name = "Gia Lai" },
        new() { Code = "39", Name = "Phú Yên" },
        new() { Code = "40", Name = "Đắk Lắk" },
        new() { Code = "41", Name = "Khánh Hòa" },
        new() { Code = "42", Name = "Lâm Đồng" },
        new() { Code = "43", Name = "Bình Phước" },
        new() { Code = "44", Name = "Bình Dương" },
        new() { Code = "45", Name = "Ninh Thuận" },
        new() { Code = "46", Name = "Tây Ninh" },
        new() { Code = "47", Name = "Bình Thuận" },
        new() { Code = "48", Name = "Đồng Nai" },
        new() { Code = "49", Name = "Long An" },
        new() { Code = "50", Name = "Đồng Tháp" },
        new() { Code = "51", Name = "An Giang" },
        new() { Code = "52", Name = "Bà Rịa - Vũng Tàu" },
        new() { Code = "53", Name = "Tiền Giang" },
        new() { Code = "54", Name = "Kiên Giang" },
        new() { Code = "55", Name = "Cần Thơ" },
        new() { Code = "56", Name = "Bến Tre" },
        new() { Code = "57", Name = "Vĩnh Long" },
        new() { Code = "58", Name = "Trà Vinh" },
        new() { Code = "59", Name = "Sóc Trăng" },
        new() { Code = "60", Name = "Bạc Liêu" },
        new() { Code = "61", Name = "Cà Mau" },
        new() { Code = "62", Name = "Điện Biên" },
        new() { Code = "63", Name = "Đắk Nông" },
        new() { Code = "64", Name = "Hậu Giang" },
    ];
}
```

- [ ] **Step 6: Create SbdGenerator**

```csharp
namespace DiemThiThpt.Infrastructure.Services;

public class SbdGenerator
{
    /// <summary>
    /// Sinh tất cả SBD có thể có cho một tỉnh (provinceCode + 000001..999999).
    /// Thực tế mỗi tỉnh chỉ có ~10k-30k thí sinh, nhưng ta dùng range lớn.
    /// </summary>
    public static IEnumerable<string> Generate(string provinceCode)
    {
        for (int i = 1; i <= 999_999; i++)
        {
            yield return $"{provinceCode}{i:D6}";
        }
    }

    /// <summary>
    /// Sinh SBD cho nhiều tỉnh cùng lúc.
    /// </summary>
    public static IEnumerable<string> GenerateForAllProvinces()
    {
        string[] codes = [
            "01","02","03","04","05","06","07","08","09","10",
            "11","12","13","14","15","16","17","18","19","21",
            "22","23","24","25","26","27","28","29","30","31",
            "32","33","34","35","36","37","38","39","40","41",
            "42","43","44","45","46","47","48","49","50","51",
            "52","53","54","55","56","57","58","59","60","61",
            "62","63","64"
        ];
        foreach (var code in codes)
        {
            foreach (var sbd in Generate(code))
            {
                yield return sbd;
            }
        }
    }
}
```

- [ ] **Step 7: Create CrawlService (HTML parser)**

```csharp
using System.Net;
using DiemThiThpt.Core.Entities;
using HtmlAgilityPack;

namespace DiemThiThpt.Infrastructure.Services;

public class CrawlResult
{
    public bool Success { get; set; }
    public bool NotFound { get; set; }
    public bool CaptchaDetected { get; set; }
    public ExamScore? Data { get; set; }
    public string? Error { get; set; }
}

public class CrawlService
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl = "https://vietnamnet.vn/giao-duc/diem-thi/tra-cuu-diem-thi-tot-nghiep-thpt";

    public CrawlService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<CrawlResult> CrawlAsync(string sbd, int year, CancellationToken ct = default)
    {
        try
        {
            var url = $"{_baseUrl}/{year}/{sbd}.html";
            var response = await _httpClient.GetAsync(url, ct);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new CrawlResult { NotFound = true };
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                return new CrawlResult { Success = false, Error = "Rate limited" };
            }

            response.EnsureSuccessStatusCode();

            var html = await response.Content.ReadAsStringAsync(ct);

            // Detect captcha
            if (html.Contains("captcha", StringComparison.OrdinalIgnoreCase))
            {
                return new CrawlResult { CaptchaDetected = true };
            }

            return ParseHtml(html, sbd, year);
        }
        catch (HttpRequestException ex)
        {
            return new CrawlResult { Success = false, Error = ex.Message };
        }
    }

    private static CrawlResult ParseHtml(string html, string sbd, int year)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        // Tìm tên tỉnh: "SỞ GD&ĐT TỈNH ..."
        var provinceNode = doc.DocumentNode
            .SelectSingleNode("//p[contains(text(),'SỞ GD&ĐT') or contains(text(),'SỞ GIÁO DỤC')]");

        if (provinceNode == null)
        {
            // Thử tìm trong các thẻ span, div khác
            var altNode = doc.DocumentNode
                .SelectSingleNode("//*[contains(text(),'TỈNH') or contains(text(),'TP.')]");
            provinceNode = altNode;
        }

        if (provinceNode == null)
            return new CrawlResult { NotFound = true };

        var provinceText = WebUtility.HtmlDecode(provinceNode.InnerText.Trim());

        // Parse subjects from score table
        var subjects = new List<SubjectScore>();
        var subjectNodes = doc.DocumentNode.SelectNodes(
            "//td[@class='subject' or contains(@class, 'subject')] | //th[@class='subject']");

        if (subjectNodes != null)
        {
            foreach (var node in subjectNodes)
            {
                var name = WebUtility.HtmlDecode(node.InnerText.Trim());
                var scoreNode = node.ParentNode
                    ?.SelectSingleNode(".//td[@class='score' or contains(@class, 'score')]");
                var scoreText = scoreNode?.InnerText.Trim() ?? "";

                double? score = null;
                if (double.TryParse(scoreText, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out var parsed))
                {
                    score = parsed;
                }

                subjects.Add(new SubjectScore { Name = name, Score = score });
            }
        }

        // Fallback: tìm bảng có điểm
        if (subjects.Count == 0)
        {
            var tables = doc.DocumentNode.SelectNodes("//table");
            if (tables != null)
            {
                foreach (var table in tables)
                {
                    var rows = table.SelectNodes(".//tr");
                    if (rows == null) continue;

                    foreach (var row in rows)
                    {
                        var cells = row.SelectNodes(".//td");
                        if (cells == null || cells.Count < 2) continue;

                        var name = WebUtility.HtmlDecode(cells[0].InnerText.Trim());
                        var scoreText = WebUtility.HtmlDecode(cells[1].InnerText.Trim());

                        double? score = null;
                        if (double.TryParse(scoreText, System.Globalization.NumberStyles.Any,
                                System.Globalization.CultureInfo.InvariantCulture, out var parsed))
                        {
                            score = parsed;
                        }

                        subjects.Add(new SubjectScore { Name = name, Score = score });
                    }

                    if (subjects.Count > 0) break;
                }
            }
        }

        // Extract province code from SBD (first 2 digits)
        var provinceCode = sbd.Length >= 2 ? sbd[..2] : "";

        return new CrawlResult
        {
            Success = true,
            Data = new ExamScore
            {
                Sbd = sbd,
                Year = year,
                ProvinceCode = provinceCode,
                ProvinceName = provinceText,
                Subjects = subjects,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };
    }
}
```

- [ ] **Step 8: Create ExamScoreRepository**

```csharp
using DiemThiThpt.Core.Entities;
using DiemThiThpt.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DiemThiThpt.Infrastructure.Repositories;

public class ExamScoreRepository
{
    private readonly AppDbContext _db;

    public ExamScoreRepository(AppDbContext db)
    {
        _db = db;
    }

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
```

- [ ] **Step 9: Create ProvinceRepository**

```csharp
using DiemThiThpt.Core.Entities;
using DiemThiThpt.Infrastructure.Data;
using DiemThiThpt.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace DiemThiThpt.Infrastructure.Repositories;

public class ProvinceRepository
{
    private readonly AppDbContext _db;

    public ProvinceRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Province>> GetAllAsync()
    {
        return await _db.Provinces.OrderBy(x => x.Code).ToListAsync();
    }

    public async Task SeedIfEmptyAsync()
    {
        if (!await _db.Provinces.AnyAsync())
        {
            _db.Provinces.AddRange(ProvinceSeedData.All);
            await _db.SaveChangesAsync();
        }
    }
}
```

### Task 3: Create Crawler project

**Files:**
- Create: `DiemThiThpt.Crawler/DiemThiThpt.Crawler.csproj`
- Create: `DiemThiThpt.Crawler/CrawlBackgroundService.cs`

Note: The Crawler project should be a Console app (not Web), since it's a background worker that can run standalone or alongside the API. For simplicity, we'll make it a hosted service that can run inside the API process (like a BackgroundService) OR as a standalone console app.

Actually, to keep it simple and avoid over-engineering: we'll put the crawl orchestration as a hosted service that runs inside the API process, controllable via API endpoints.

- [ ] **Step 1: Create Crawler csproj**

```xml
<Project Sdk="Microsoft.NET.Sdk.Worker">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.Hosting" Version="10.0.0-preview.*" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\DiemThiThpt.Infrastructure\DiemThiThpt.Infrastructure.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 2: Create CrawlBackgroundService**

```csharp
using DiemThiThpt.Core.Entities;
using DiemThiThpt.Infrastructure.Data;
using DiemThiThpt.Infrastructure.Repositories;
using DiemThiThpt.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DiemThiThpt.Crawler;

public class CrawlBackgroundService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<CrawlBackgroundService> _logger;
    private static readonly SemaphoreSlim _semaphore = new(10, 10); // max 10 parallel

    public CrawlBackgroundService(IServiceProvider services, ILogger<CrawlBackgroundService> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Không tự động chạy khi start — chỉ chạy khi được kích hoạt qua API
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

        // Fire and forget crawl
        _ = Task.Run(() => CrawlAllAsync(job, year, provinceCode), CancellationToken.None);

        return job;
    }

    private async Task CrawlAllAsync(CrawlJob job, int year, string? provinceCode)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var httpClient = scope.ServiceProvider.GetRequiredService<HttpClient>();
        var crawlService = new CrawlService(httpClient);
        var repo = new ExamScoreRepository(db);

        var sbdList = provinceCode != null
            ? SbdGenerator.Generate(provinceCode).ToList()
            : SbdGenerator.GenerateForAllProvinces().ToList();

        job.TotalSbd = sbdList.Count;
        await db.SaveChangesAsync();

        var tasks = sbdList.Select(async sbd =>
        {
            await _semaphore.WaitAsync();
            try
            {
                // Delay 200-500ms tránh rate limit
                await Task.Delay(Random.Shared.Next(200, 500));

                var result = await crawlService.CrawlAsync(sbd, year);

                if (result.Success && result.Data != null)
                {
                    await repo.UpsertAsync(result.Data);
                    Interlocked.Increment(ref job.CrawledCount);
                }
                else if (result.CaptchaDetected)
                {
                    _logger.LogWarning("Captcha detected at SBD {Sbd}", sbd);
                    Interlocked.Increment(ref job.FailedCount);
                }
                else if (!result.NotFound)
                {
                    Interlocked.Increment(ref job.FailedCount);
                }
                // 404 = SBD không tồn tại, không count
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error crawling SBD {Sbd}", sbd);
                Interlocked.Increment(ref job.FailedCount);
            }
            finally
            {
                _semaphore.Release();
            }
        });

        await Task.WhenAll(tasks);

        job.Status = "completed";
        job.CompletedAt = DateTime.UtcNow;

        using var updateScope = _services.CreateScope();
        var updateDb = updateScope.ServiceProvider.GetRequiredService<AppDbContext>();
        updateDb.CrawlJobs.Update(job);
        await updateDb.SaveChangesAsync();
    }
}
```

### Task 4: Update API project with FastEndpoints

**Files:**
- Modify: `DiemThiThpt.Api/DiemThiThpt.Api.csproj`
- Modify: `DiemThiThpt.Api/Program.cs`
- Modify: `DiemThiThpt.Api/appsettings.json`
- Create: `DiemThiThpt.Api/FastEndpoints/Scores/GetScoreBySbdEndpoint.cs`
- Create: `DiemThiThpt.Api/FastEndpoints/Scores/SearchScoresEndpoint.cs`
- Create: `DiemThiThpt.Api/FastEndpoints/Provinces/ListProvincesEndpoint.cs`
- Create: `DiemThiThpt.Api/FastEndpoints/Crawl/StartCrawlEndpoint.cs`
- Create: `DiemThiThpt.Api/FastEndpoints/Crawl/CrawlStatusEndpoint.cs`
- Create: `DiemThiThpt.Api/FastEndpoints/Crawl/CrawlStatsEndpoint.cs`

- [ ] **Step 1: Add FastEndpoints package to csproj**

Add to DiemThiThpt.Api.csproj:
```xml
<ItemGroup>
  <PackageReference Include="FastEndpoints" Version="6.*" />
</ItemGroup>

<ItemGroup>
  <ProjectReference Include="..\DiemThiThpt.Crawler\DiemThiThpt.Crawler.csproj" />
</ItemGroup>
```

- [ ] **Step 2: Update Program.cs**

```csharp
using DiemThiThpt.Infrastructure.Data;
using DiemThiThpt.Infrastructure.Repositories;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// FastEndpoints
builder.Services.AddFastEndpoints();

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

// Repositories
builder.Services.AddScoped<ExamScoreRepository>();
builder.Services.AddScoped<ProvinceRepository>();

// HttpClient cho crawl
builder.Services.AddHttpClient("crawl", client =>
{
    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Crawler
builder.Services.AddHostedService<DiemThiThpt.Crawler.CrawlBackgroundService>();

var app = builder.Build();

// Seed provinces
using (var scope = app.Services.CreateScope())
{
    var provinceRepo = scope.ServiceProvider.GetRequiredService<ProvinceRepository>();
    await provinceRepo.SeedIfEmptyAsync();
}

app.UseFastEndpoints();
app.Run();
```

- [ ] **Step 3: Update appsettings.json**

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=diemthithpt;Username=postgres;Password=postgres"
  }
}
```

- [ ] **Step 4: Create GetScoreBySbdEndpoint**

```csharp
using DiemThiThpt.Infrastructure.Repositories;
using FastEndpoints;

namespace DiemThiThpt.Api.FastEndpoints.Scores;

public class GetScoreBySbdRequest
{
    public string Sbd { get; set; } = string.Empty;
}

public class GetScoreBySbdEndpoint : Endpoint<GetScoreBySbdRequest>
{
    private readonly ExamScoreRepository _repo;

    public GetScoreBySbdEndpoint(ExamScoreRepository repo)
    {
        _repo = repo;
    }

    public override void Configure()
    {
        Get("/api/scores/{sbd}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(GetScoreBySbdRequest req, CancellationToken ct)
    {
        var result = await _repo.GetBySbdAsync(req.Sbd, 2021); // mặc định năm 2021
        if (result == null)
        {
            await SendNotFoundAsync(ct);
            return;
        }
        await SendOkAsync(result, ct);
    }
}
```

- [ ] **Step 5: Create SearchScoresEndpoint**

```csharp
using DiemThiThpt.Infrastructure.Repositories;
using FastEndpoints;

namespace DiemThiThpt.Api.FastEndpoints.Scores;

public class SearchScoresRequest
{
    public int? Year { get; set; }
    public string? ProvinceCode { get; set; }
    public string? Subject { get; set; }
    public double? MinScore { get; set; }
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
}

public class SearchScoresEndpoint : Endpoint<SearchScoresRequest>
{
    private readonly ExamScoreRepository _repo;

    public SearchScoresEndpoint(ExamScoreRepository repo) => _repo = repo;

    public override void Configure()
    {
        Get("/api/scores");
        AllowAnonymous();
    }

    public override async Task HandleAsync(SearchScoresRequest req, CancellationToken ct)
    {
        var results = await _repo.SearchAsync(
            req.Year, req.ProvinceCode, req.Subject,
            req.MinScore, req.Page, req.Size);
        await SendOkAsync(results, ct);
    }
}
```

- [ ] **Step 6: Create ListProvincesEndpoint**

```csharp
using DiemThiThpt.Infrastructure.Repositories;
using FastEndpoints;

namespace DiemThiThpt.Api.FastEndpoints.Provinces;

public class ListProvincesEndpoint : EndpointWithoutRequest
{
    private readonly ProvinceRepository _repo;

    public ListProvincesEndpoint(ProvinceRepository repo) => _repo = repo;

    public override void Configure()
    {
        Get("/api/provinces");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var provinces = await _repo.GetAllAsync();
        await SendOkAsync(provinces, ct);
    }
}
```

- [ ] **Step 7: Create StartCrawlEndpoint**

```csharp
using DiemThiThpt.Crawler;
using FastEndpoints;

namespace DiemThiThpt.Api.FastEndpoints.Crawl;

public class StartCrawlRequest
{
    public int Year { get; set; } = 2021;
    public string? ProvinceCode { get; set; }
}

public class StartCrawlEndpoint : Endpoint<StartCrawlRequest>
{
    private readonly CrawlBackgroundService _crawler;

    public StartCrawlEndpoint(CrawlBackgroundService crawler) => _crawler = crawler;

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
```

Note: CrawlBackgroundService needs to be accessible. Since it's a hosted service, we need to expose it properly. The current design has the crawl service directly registered. We should make `CrawlBackgroundService` implement an interface or just make `StartCrawlAsync` public (which it already is).

Actually, the issue is `CrawlBackgroundService` is a `BackgroundService` hosted by the DI container. We can't inject it directly into endpoints — we'd get the hosted service instance, not a controller-scoped one. 

Better approach: Create a `ICrawlOrchestrator` interface that both the background service and API use.

Let me adjust the plan:

```csharp
// DiemThiThpt.Core/Interfaces/ICrawlOrchestrator.cs
namespace DiemThiThpt.Core.Interfaces;

public interface ICrawlOrchestrator
{
    Task<Core.Entities.CrawlJob> StartCrawlAsync(int year, string? provinceCode = null);
}
```

Then implement in CrawlBackgroundService, register as singleton:
```csharp
builder.Services.AddSingleton<ICrawlOrchestrator, CrawlBackgroundService>();
builder.Services.AddHostedService(sp => (CrawlBackgroundService)sp.GetRequiredService<ICrawlOrchestrator>());
```

This is cleaner. Let me include this in the plan.

- [ ] **Step 8: Create CrawlStatusEndpoint**

```csharp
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
```

- [ ] **Step 9: Create CrawlStatsEndpoint**

```csharp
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
```

### Task 5: Docker & Solution config

**Files:**
- Create: `docker-compose.yml`
- Create: `DiemThiThpt.Api/Dockerfile`
- Modify: `DiemThiThpt.slnx`

- [ ] **Step 1: Create docker-compose.yml**

```yaml
services:
  postgres:
    image: postgres:16-alpine
    environment:
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
      POSTGRES_DB: diemthithpt
    ports:
      - "5432:5432"
    volumes:
      - pgdata:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres"]
      interval: 5s
      timeout: 5s
      retries: 5

  api:
    build:
      context: .
      dockerfile: DiemThiThpt.Api/Dockerfile
    ports:
      - "8080:8080"
    depends_on:
      postgres:
        condition: service_healthy
    environment:
      ConnectionStrings__Default: "Host=postgres;Port=5432;Database=diemthithpt;Username=postgres;Password=postgres"

volumes:
  pgdata:
```

- [ ] **Step 2: Create Dockerfile**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore
RUN dotnet publish DiemThiThpt.Api/DiemThiThpt.Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app .
ENTRYPOINT ["dotnet", "DiemThiThpt.Api.dll"]
```

- [ ] **Step 3: Update slnx**

```xml
<Solution>
  <Project Path="DiemThiThpt.Core/DiemThiThpt.Core.csproj" />
  <Project Path="DiemThiThpt.Infrastructure/DiemThiThpt.Infrastructure.csproj" />
  <Project Path="DiemThiThpt.Crawler/DiemThiThpt.Crawler.csproj" />
  <Project Path="DiemThiThpt.Api/DiemThiThpt.Api.csproj" />
</Solution>
```

### Task 6: Add ICrawlOrchestrator interface and fix DI

- Create: `DiemThiThpt.Core/Interfaces/ICrawlOrchestrator.cs`

- [ ] **Step 1: Create ICrawlOrchestrator interface**

```csharp
using DiemThiThpt.Core.Entities;

namespace DiemThiThpt.Core.Interfaces;

public interface ICrawlOrchestrator
{
    Task<CrawlJob> StartCrawlAsync(int year, string? provinceCode = null);
}
```

- [ ] **Step 2: Update CrawlBackgroundService to implement ICrawlOrchestrator**

Add `: ICrawlOrchestrator` to the class declaration in `CrawlBackgroundService.cs`.

- [ ] **Step 3: Update Program.cs to register correctly**

```csharp
using DiemThiThpt.Core.Interfaces;

// In the services section:
builder.Services.AddSingleton<ICrawlOrchestrator, DiemThiThpt.Crawler.CrawlBackgroundService>();
builder.Services.AddHostedService(sp => 
    (DiemThiThpt.Crawler.CrawlBackgroundService)sp.GetRequiredService<ICrawlOrchestrator>());
```

- [ ] **Step 4: Update StartCrawlEndpoint to use ICrawlOrchestrator**

Change constructor parameter from `CrawlBackgroundService` to `ICrawlOrchestrator`.

## Execution Order

1. Task 1: Core entities (no dependencies)
2. Task 2: Infrastructure (depends on Task 1)
3. Task 6: ICrawlOrchestrator (depends on Task 1)
4. Task 3: Crawler (depends on Task 2, Task 6)
5. Task 4: API endpoints (depends on Task 2, Task 3, Task 6)
6. Task 5: Docker & solution (depends on all)
