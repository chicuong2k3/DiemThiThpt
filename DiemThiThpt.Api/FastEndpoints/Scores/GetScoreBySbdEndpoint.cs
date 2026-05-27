using DiemThiThpt.Infrastructure.Repositories;
using FastEndpoints;

namespace DiemThiThpt.Api.FastEndpoints.Scores;

public class GetScoreBySbdRequest
{
    public string Sbd { get; set; } = string.Empty;
    public int? Year { get; set; }
}

public class GetScoreBySbdEndpoint : Endpoint<GetScoreBySbdRequest>
{
    private readonly ExamScoreRepository _repo;

    public GetScoreBySbdEndpoint(ExamScoreRepository repo) => _repo = repo;

    public override void Configure()
    {
        Get("/api/scores/{sbd}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(GetScoreBySbdRequest req, CancellationToken ct)
    {
        var year = req.Year ?? 2021;
        var result = await _repo.GetBySbdAsync(req.Sbd, year);
        if (result == null)
        {
            await SendNotFoundAsync(ct);
            return;
        }
        await SendOkAsync(result, ct);
    }
}
