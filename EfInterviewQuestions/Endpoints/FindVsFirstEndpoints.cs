using EfInterviewQuestions.Data;
using Microsoft.EntityFrameworkCore;

namespace EfInterviewQuestions.Endpoints;

public static class FindVsFirstEndpoints
{
    public static void MapFindVsFirstEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/find-vs-first");

        group.MapGet("/demo", async (AppDbContext db) =>
        {
            // Find: сначала ищет в кэше ChangeTracker, потом в БД
            var find1 = await db.Authors.FindAsync(1);  // -> SQL запрос (ещё нет в кэше)
            var find2 = await db.Authors.FindAsync(1);  // -> БЕЗ запроса (нашёл в кэше!)

            // FirstOrDefault: ВСЕГДА идёт в БД
            var first1 = await db.Authors.FirstOrDefaultAsync(a => a.Id == 1); // -> SQL запрос
            var first2 = await db.Authors.FirstOrDefaultAsync(a => a.Id == 1); // -> SQL запрос ОПЯТЬ

            return new
            {
                explanation = "Find() проверяет кэш ChangeTracker. FirstOrDefault() всегда делает запрос к БД. " +
                              "В логах: Find = 1 SQL запрос, FirstOrDefault = 2 SQL запроса. " +
                              "Все 4 переменные ссылаются на один и тот же объект (identity map).",
                find1Name = find1?.Name,
                find2Name = find2?.Name,
                findSameRef = ReferenceEquals(find1, find2),
                first1Name = first1?.Name,
                allSameRef = ReferenceEquals(find1, first1)
            };
        });
    }
}
