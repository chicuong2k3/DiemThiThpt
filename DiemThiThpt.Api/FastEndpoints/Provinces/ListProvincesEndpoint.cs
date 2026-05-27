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
