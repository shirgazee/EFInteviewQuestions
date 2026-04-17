using EfInterviewQuestions.Data;
using EfInterviewQuestions.Models;
using Microsoft.EntityFrameworkCore;

namespace EfInterviewQuestions.Endpoints;

public static class UnitOfWorkEndpoints
{
    public static void MapUnitOfWorkEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/unit-of-work");

        // DbContext = Unit of Work. SaveChanges коммитит всё атомарно в одной транзакции.
        group.MapPost("/demo", async (AppDbContext db) =>
        {
            var author = new Author { Name = "UoW Author", Email = "uow@test.com" };
            db.Authors.Add(author);

            var blog = new Blog { Title = "UoW Blog", Url = "https://uow.test", Author = author };
            db.Blogs.Add(blog);

            var post = new Post
            {
                Title = "UoW Post", Content = "Created via Unit of Work demo",
                PublishedAt = DateTime.UtcNow, Blog = blog, Author = author
            };
            db.Posts.Add(post);

            // Один SaveChanges = одна транзакция = Unit of Work
            await db.SaveChangesAsync();

            return new
            {
                explanation = "DbContext = Unit of Work. SaveChanges() оборачивает все изменения в одну транзакцию. " +
                              "Либо ВСЕ сохраняются, либо НИЧЕГО. Отдельный класс UoW не нужен.",
                created = new { authorId = author.Id, blogId = blog.Id, postId = post.Id }
            };
        });

        // Явная транзакция — когда нужно несколько SaveChanges в одной транзакции
        group.MapPost("/explicit-transaction", async (AppDbContext db) =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync();

            try
            {
                var author = new Author { Name = "TX Author", Email = "tx@test.com" };
                db.Authors.Add(author);
                await db.SaveChangesAsync(); // коммит внутри транзакции — можно использовать author.Id

                var blog = new Blog { Title = "TX Blog", Url = "https://tx.test", Author = author };
                db.Blogs.Add(blog);
                await db.SaveChangesAsync();

                await transaction.CommitAsync();

                return Results.Ok(new
                {
                    explanation = "Явная транзакция: несколько SaveChanges в одной транзакции. " +
                                  "Полезно когда нужен ID из первого SaveChanges для второго.",
                    authorId = author.Id, blogId = blog.Id
                });
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });
    }
}
