using DiemThiThpt.Core.Interfaces;
using DiemThiThpt.Infrastructure.Data;
using DiemThiThpt.Infrastructure.Repositories;
using FastEndpoints;
using FastEndpoints.Swagger;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddFastEndpoints()
    .SwaggerDocument();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<ExamScoreRepository>();
builder.Services.AddScoped<ProvinceRepository>();

builder.Services.AddHttpClient("crawl", client =>
{
    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddSingleton<ICrawlOrchestrator, DiemThiThpt.Crawler.CrawlBackgroundService>();
builder.Services.AddHostedService(sp =>
    (DiemThiThpt.Crawler.CrawlBackgroundService)sp.GetRequiredService<ICrawlOrchestrator>());

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    var provinceRepo = scope.ServiceProvider.GetRequiredService<ProvinceRepository>();
    await provinceRepo.SeedIfEmptyAsync();
}

app.UseFastEndpoints()
   .UseSwaggerGen();
app.Run();
