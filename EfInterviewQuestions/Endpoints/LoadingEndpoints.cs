using EfInterviewQuestions.Data;
using Microsoft.EntityFrameworkCore;

namespace EfInterviewQuestions.Endpoints;

public static class LoadingEndpoints
{
    public static void MapLoadingEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/loading");

        // EAGER: Include + ThenInclude — всё загружается одним запросом
        group.MapGet("/eager", async (AppDbContext db) =>
        {
            var blogs = await db.Blogs
                .Include(b => b.Author)
                .Include(b => b.Posts)
                    .ThenInclude(p => p.Comments)
                .ToListAsync();

            return blogs.Select(b => new
            {
                b.Id, b.Title, Author = b.Author.Name,
                Posts = b.Posts.Select(p => new
                {
                    p.Id, p.Title,
                    Comments = p.Comments.Select(c => new { c.Id, c.Text }).ToList()
                }).ToList()
            });
        });

        // EXPLICIT: загрузка по требованию через Entry().Load()
        group.MapGet("/explicit", async (AppDbContext db) =>
        {
            var blog = await db.Blogs.FirstAsync();

            await db.Entry(blog).Reference(b => b.Author).LoadAsync();
            await db.Entry(blog).Collection(b => b.Posts).LoadAsync();

            return new
            {
                blog.Id, blog.Title, Author = blog.Author.Name,
                Posts = blog.Posts.Select(p => new { p.Id, p.Title }).ToList()
            };
        });

        // LAZY: данные подгружаются автоматически при обращении к navigation property
        // Требует virtual + UseLazyLoadingProxies()
        group.MapGet("/lazy", async (AppDbContext db) =>
        {
            var blog = await db.Blogs.FirstAsync();

            // Нет Include, нет Load — прокси перехватывает обращение и делает SELECT
            return new
            {
                blog.Id, blog.Title,
                Author = blog.Author.Name,     // <- SELECT к Authors
                PostCount = blog.Posts.Count    // <- SELECT к Posts
            };
        });
    }
}
