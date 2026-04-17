using System.Diagnostics;
using Dapper;
using EfInterviewQuestions.Data;
using Microsoft.EntityFrameworkCore;

namespace EfInterviewQuestions.Endpoints;

public static class DapperVsEfEndpoints
{
    public static void MapDapperVsEfEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/dapper-vs-ef");

        // EF Core: ChangeTracker, LINQ, маппинг навигаций — удобно, но overhead
        group.MapGet("/ef", async (AppDbContext db) =>
        {
            var sw = Stopwatch.StartNew();

            var posts = await db.Posts
                .Include(p => p.Author)
                .Include(p => p.Comments)
                .Select(p => new
                {
                    p.Id, p.Title, p.PublishedAt,
                    Author = p.Author.Name,
                    CommentCount = p.Comments.Count
                })
                .ToListAsync();

            sw.Stop();

            return new
            {
                explanation = "EF Core: LINQ → SQL, автоматический маппинг, ChangeTracker, миграции, lazy loading. " +
                              "Удобно для CRUD и сложных графов объектов. Но есть overhead на трекинг и генерацию SQL.",
                elapsedMs = sw.ElapsedMilliseconds,
                posts
            };
        });

        // Dapper: чистый SQL, минимальный маппинг — быстрее, но ручная работа
        group.MapGet("/dapper", async (AppDbContext db) =>
        {
            var sw = Stopwatch.StartNew();

            var connection = db.Database.GetDbConnection();

            const string sql = """
                SELECT p."Id", p."Title", p."PublishedAt",
                       a."Name" AS "Author",
                       (SELECT COUNT(*) FROM "Comments" c WHERE c."PostId" = p."Id") AS "CommentCount"
                FROM "Posts" p
                JOIN "Authors" a ON a."Id" = p."AuthorId"
                """;

            var posts = (await connection.QueryAsync(sql)).ToList();

            sw.Stop();

            return new
            {
                explanation = "Dapper: пишешь SQL руками, маппинг в объекты через рефлексию. " +
                              "Нет ChangeTracker, нет миграций, нет ленивой загрузки. " +
                              "Быстрее для read-heavy сценариев и сложных отчётов.",
                elapsedMs = sw.ElapsedMilliseconds,
                posts
            };
        });

        // Dapper: параметризованный запрос (защита от SQL injection)
        group.MapGet("/dapper-parameterized", async (AppDbContext db, string? search) =>
        {
            search ??= "EF";
            var connection = db.Database.GetDbConnection();

            const string sql = """
                SELECT p."Id", p."Title", a."Name" AS "Author"
                FROM "Posts" p
                JOIN "Authors" a ON a."Id" = p."AuthorId"
                WHERE p."Title" ILIKE @Search
                """;

            var posts = (await connection.QueryAsync(sql, new { Search = $"%{search}%" })).ToList();

            return new
            {
                explanation = "Dapper с параметрами — защита от SQL injection. " +
                              "EF делает это автоматически через LINQ, в Dapper — ответственность разработчика.",
                posts
            };
        });

        // Сравнительная таблица
        group.MapGet("/comparison", () => new
        {
            efCore = new
            {
                type = "Full ORM",
                sql = "Генерируется из LINQ",
                changeTracking = true,
                migrations = true,
                lazyLoading = true,
                performance = "Хорошая, но есть overhead",
                learningCurve = "Высокая",
                bestFor = "CRUD, бизнес-логика, сложные графы объектов"
            },
            dapper = new
            {
                type = "Micro ORM",
                sql = "Пишется вручную",
                changeTracking = false,
                migrations = false,
                lazyLoading = false,
                performance = "Максимальная, близко к ADO.NET",
                learningCurve = "Низкая (нужно знать SQL)",
                bestFor = "Отчёты, read-heavy, критичная производительность"
            },
            tip = "В реальных проектах часто используют оба: EF для CRUD, Dapper для сложных отчётов."
        });
    }
}
