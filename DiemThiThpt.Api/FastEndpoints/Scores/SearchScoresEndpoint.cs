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
