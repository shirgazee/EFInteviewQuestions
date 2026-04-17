using EfInterviewQuestions.Data;
using Microsoft.EntityFrameworkCore;

namespace EfInterviewQuestions.Endpoints;

public static class QueryableEndpoints
{
    public static void MapQueryableEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/queryable");

        // IQueryable: Where транслируется в SQL WHERE — фильтрация на сервере БД
        group.MapGet("/server-side", async (AppDbContext db, string? search) =>
        {
            search ??= "EF";

            // SQL: SELECT ... FROM "Posts" WHERE "Title" LIKE '%EF%'
            var posts = await db.Posts
                .Where(p => p.Title.Contains(search))
                .Select(p => new { p.Id, p.Title })
                .ToListAsync();

            return new
            {
                explanation = "IQueryable: WHERE транслирован в SQL. С сервера пришли только подходящие строки.",
                posts
            };
        });

        // IEnumerable: ВСЕ строки загружаются в память, фильтрация в C#
        group.MapGet("/client-side", (AppDbContext db, string? search) =>
        {
            search ??= "EF";

            // SQL: SELECT ... FROM "Posts" (без WHERE — все строки!)
            var posts = db.Posts
                .Select(p => new { p.Id, p.Title })
                .AsEnumerable()                            // <-- IQueryable -> IEnumerable
                .Where(p => p.Title.Contains(search))      // LINQ-to-Objects, фильтрация в памяти
                .ToList();

            return new
            {
                explanation = "IEnumerable/AsEnumerable(): ВСЕ строки загружены из БД, фильтрация в памяти. Расточительно!",
                posts
            };
        });
    }
}
