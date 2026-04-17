using EfInterviewQuestions.Data;
using EfInterviewQuestions.Models;
using Microsoft.EntityFrameworkCore;

namespace EfInterviewQuestions.Endpoints;

public static class ConcurrencyEndpoints
{
    public static void MapConcurrencyEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/concurrency");

        // Оптимистичная конкурентность через xmin (PostgreSQL-аналог RowVersion/Timestamp в SQL Server)
        group.MapPost("/simulate-conflict", async (AppDbContext db) =>
        {
            // 1. Читаем блог — EF запоминает текущий xmin
            var blog = await db.Blogs.FirstAsync();

            // 2. Имитируем другого пользователя, который обновил ту же строку
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE \"Blogs\" SET \"Title\" = 'Changed by another user' WHERE \"Id\" = {blog.Id}");

            // 3. Пытаемся сохранить — xmin изменился, EF детектит конфликт
            blog.Title = "Our attempted change";

            try
            {
                await db.SaveChangesAsync();
                return Results.Ok("Конфликт не произошёл (неожиданно)");
            }
            catch (DbUpdateConcurrencyException)
            {
                var entry = db.Entry(blog);
                var dbValues = await entry.GetDatabaseValuesAsync();

                return Results.Conflict(new
                {
                    explanation = "DbUpdateConcurrencyException! Другой пользователь изменил строку. " +
                                  "PostgreSQL использует xmin. SQL Server — [Timestamp] byte[] RowVersion.",
                    ourChange = blog.Title,
                    currentDbValue = dbValues?[nameof(Blog.Title)],
                    resolution = "Варианты: 1) Client wins — перезаписать, 2) DB wins — перечитать, 3) Merge"
                });
            }
        });
    }
}
