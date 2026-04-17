using EfInterviewQuestions.Data;
using EfInterviewQuestions.Models;
using Microsoft.EntityFrameworkCore;

namespace EfInterviewQuestions.Endpoints;

public static class TrackingEndpoints
{
    public static void MapTrackingEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/tracking");

        // По умолчанию: сущности отслеживаются ChangeTracker'ом
        group.MapGet("/tracked", async (AppDbContext db) =>
        {
            var authors = await db.Authors.ToListAsync();

            var tracked = db.ChangeTracker.Entries()
                .Select(e => new { Type = e.Metadata.ClrType.Name, State = e.State.ToString() })
                .ToList();

            return new
            {
                explanation = "Обычный запрос: сущности отслеживаются. ChangeTracker видит их как Unchanged.",
                trackedEntities = tracked,
                authorCount = authors.Count
            };
        });

        // AsNoTracking: сущности НЕ отслеживаются — быстрее для read-only
        group.MapGet("/no-tracking", async (AppDbContext db) =>
        {
            var authors = await db.Authors.AsNoTracking().ToListAsync();

            var tracked = db.ChangeTracker.Entries()
                .Select(e => new { Type = e.Metadata.ClrType.Name, State = e.State.ToString() })
                .ToList();

            return new
            {
                explanation = "AsNoTracking: сущности НЕ отслеживаются. Быстрее для read-only сценариев. " +
                              "ChangeTracker пуст.",
                trackedEntities = tracked,
                authorCount = authors.Count
            };
        });

        // Демо переходов между состояниями ChangeTracker
        group.MapGet("/change-tracker-demo", async (AppDbContext db) =>
        {
            var author = await db.Authors.FirstAsync();
            var stateAfterLoad = db.Entry(author).State.ToString(); // Unchanged

            author.Name += " (modified)";
            var stateAfterModify = db.Entry(author).State.ToString(); // Modified

            var newAuthor = new Author { Name = "New Author", Email = "new@test.com" };
            db.Authors.Add(newAuthor);
            // Added

            var toDelete = await db.Authors.OrderBy(a => a.Id).LastAsync();
            db.Authors.Remove(toDelete);
            // Deleted

            var allStates = db.ChangeTracker.Entries()
                .Where(e => e.Metadata.ClrType == typeof(Author))
                .Select(e => new
                {
                    Type = e.Metadata.ClrType.Name,
                    State = e.State.ToString(),
                    Name = ((Author)e.Entity).Name
                })
                .ToList();

            db.ChangeTracker.Clear(); // не сохраняем — это демо

            return new
            {
                explanation = "ChangeTracker отслеживает состояния: Unchanged, Modified, Added, Deleted. " +
                              "SaveChanges генерирует INSERT/UPDATE/DELETE на основе этих состояний.",
                stateAfterLoad,
                stateAfterModify,
                allTrackedEntities = allStates
            };
        });
    }
}
