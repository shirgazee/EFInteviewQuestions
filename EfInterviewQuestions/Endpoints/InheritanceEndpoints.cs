using EfInterviewQuestions.Data;
using EfInterviewQuestions.Models.Inheritance;
using Microsoft.EntityFrameworkCore;

namespace EfInterviewQuestions.Endpoints;

public static class InheritanceEndpoints
{
    public static void MapInheritanceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/inheritance");

        // TPH — одна таблица с дискриминатором. Лучшая производительность, но nullable-колонки.
        group.MapGet("/tph", async (AppDbContext db) =>
        {
            // SQL: SELECT ... FROM "Contents" — одна таблица, колонка "ContentType"
            var all = await db.Contents.ToListAsync();
            var articles = await db.Set<ArticleContent>().ToListAsync();

            return new
            {
                explanation = "TPH: одна таблица 'Contents' с дискриминатором 'ContentType'. " +
                              "Плюсы: лучшая производительность, нет JOIN. " +
                              "Минусы: nullable-колонки для свойств подтипов.",
                all = all.Select(c => new { c.Id, c.Title, Type = c.GetType().Name }),
                articles = articles.Select(a => new { a.Id, a.Title, a.WordCount })
            };
        });

        // TPT — базовая таблица + таблицы наследников, JOIN при запросе
        group.MapGet("/tpt", async (AppDbContext db) =>
        {
            // SQL: SELECT ... FROM "Notifications"
            //      LEFT JOIN "EmailNotifications" ON ...
            //      LEFT JOIN "PushNotifications" ON ...
            var all = await db.Notifications.ToListAsync();

            return new
            {
                explanation = "TPT: 'Notifications' + 'EmailNotifications' + 'PushNotifications'. " +
                              "Плюсы: нормализованная схема, нет null. " +
                              "Минусы: JOIN для каждого запроса.",
                all = all.Select(n => new { n.Id, n.Message, Type = n.GetType().Name })
            };
        });

        // TPC — таблица на конкретный тип, базовой таблицы нет
        group.MapGet("/tpc", async (AppDbContext db) =>
        {
            // SQL: SELECT ... FROM "Likes" UNION ALL SELECT ... FROM "Bookmarks"
            var all = await db.Reactions.ToListAsync();
            var likes = await db.Likes.ToListAsync();

            return new
            {
                explanation = "TPC: таблицы 'Likes' и 'Bookmarks', базовой 'Reactions' нет. " +
                              "Плюсы: нет JOIN для конкретного типа. " +
                              "Минусы: UNION ALL для полиморфных запросов, дублирование колонок.",
                all = all.Select(r => new { r.Id, r.PostId, Type = r.GetType().Name }),
                likes = likes.Select(l => new { l.Id, l.PostId, l.IsPositive })
            };
        });
    }
}
