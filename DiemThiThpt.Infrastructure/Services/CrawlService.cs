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
                return new CrawlResult { NotFound = true };

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return new CrawlResult { Success = false, Error = "Rate limited" };

            response.EnsureSuccessStatusCode();
            var html = await response.Content.ReadAsStringAsync(ct);

            if (html.Contains("captcha", StringComparison.OrdinalIgnoreCase))
                return new CrawlResult { CaptchaDetected = true };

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

        var provinceNode = doc.DocumentNode
            .SelectSingleNode("//div[@class='resultSearch__left-info']//p[@class='edu-institution']");

        if (provinceNode == null)
        {
            var altNode = doc.DocumentNode
                .SelectSingleNode("//*[contains(text(),'TỈNH') or contains(text(),'TP.')]");
            provinceNode = altNode;
        }

        if (provinceNode == null)
            return new CrawlResult { NotFound = true };

        var provinceText = WebUtility.HtmlDecode(provinceNode.InnerText.Trim());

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
                    score = parsed;

                subjects.Add(new SubjectScore { Name = name, Score = score });
            }
        }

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
                            score = parsed;

                        subjects.Add(new SubjectScore { Name = name, Score = score });
                    }

                    if (subjects.Count > 0) break;
                }
            }
        }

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
