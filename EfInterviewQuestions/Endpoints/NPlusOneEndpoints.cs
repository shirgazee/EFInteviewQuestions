using EfInterviewQuestions.Data;
using Microsoft.EntityFrameworkCore;

namespace EfInterviewQuestions.Endpoints;

public static class NPlusOneEndpoints
{
    public static void MapNPlusOneEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/n-plus-one");

        // ПРОБЛЕМА: 1 запрос на блоги + N запросов на посты каждого блога (lazy loading)
        group.MapGet("/problem", async (AppDbContext db) =>
        {
            var blogs = await db.Blogs.ToListAsync();

            var result = blogs.Select(b => new
            {
                b.Id,
                b.Title,
                PostCount = b.Posts.Count, // <- lazy load: отдельный SELECT для КАЖДОГО блога
                Posts = b.Posts.Select(p => new { p.Id, p.Title }).ToList()
            }).ToList();

            return new
            {
                explanation = "N+1: 1 запрос на блоги + N запросов на посты каждого блога. Смотри SQL в логах.",
                data = result
            };
        });

        // РЕШЕНИЕ: один запрос с Include (eager loading)
        group.MapGet("/solution", async (AppDbContext db) =>
        {
            var blogs = await db.Blogs
                .Include(b => b.Posts)
                .ToListAsync();

            var result = blogs.Select(b => new
            {
                b.Id,
                b.Title,
                PostCount = b.Posts.Count,
                Posts = b.Posts.Select(p => new { p.Id, p.Title }).ToList()
            }).ToList();

            return new
            {
                explanation = "Один запрос с JOIN через Include(). В логах — всего 1 SQL запрос.",
                data = result
            };
        });
    }
}
