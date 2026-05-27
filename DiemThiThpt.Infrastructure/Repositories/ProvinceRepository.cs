using DiemThiThpt.Core.Entities;
using DiemThiThpt.Infrastructure.Data;
using DiemThiThpt.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace DiemThiThpt.Infrastructure.Repositories;

public class ProvinceRepository
{
    private readonly AppDbContext _db;

    public ProvinceRepository(AppDbContext db) => _db = db;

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
