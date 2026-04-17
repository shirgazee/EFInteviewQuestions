using EfInterviewQuestions.Models;
using EfInterviewQuestions.Models.Inheritance;

namespace EfInterviewQuestions.Data;

public static class SeedData
{
    public static void Initialize(AppDbContext db)
    {
        if (db.Authors.Any()) return;

        var alice = new Author { Name = "Alice", Email = "alice@example.com" };
        var bob = new Author { Name = "Bob", Email = "bob@example.com" };
        var charlie = new Author { Name = "Charlie", Email = "charlie@example.com" };
        db.Authors.AddRange(alice, bob, charlie);

        var tags = new[]
        {
            new Tag { Name = "C#" },
            new Tag { Name = "EF Core" },
            new Tag { Name = "PostgreSQL" },
            new Tag { Name = "Docker" },
            new Tag { Name = "ASP.NET" }
        };
        db.Tags.AddRange(tags);

        var blog1 = new Blog { Title = "Alice's Tech Blog", Url = "https://alice.tech", Author = alice };
        var blog2 = new Blog { Title = "Bob's Dev Notes", Url = "https://bob.dev", Author = bob };
        db.Blogs.AddRange(blog1, blog2);

        var posts = new[]
        {
            new Post
            {
                Title = "Getting Started with EF Core", Content = "EF Core is an ORM...",
                PublishedAt = DateTime.UtcNow.AddDays(-10), Blog = blog1, Author = alice,
                Tags = { tags[0], tags[1] }
            },
            new Post
            {
                Title = "Docker for .NET Developers", Content = "Docker simplifies deployment...",
                PublishedAt = DateTime.UtcNow.AddDays(-8), Blog = blog1, Author = alice,
                Tags = { tags[3], tags[4] }
            },
            new Post
            {
                Title = "Advanced LINQ Queries", Content = "LINQ provides powerful querying...",
                PublishedAt = DateTime.UtcNow.AddDays(-5), Blog = blog1, Author = bob,
                Tags = { tags[0], tags[1] }
            },
            new Post
            {
                Title = "PostgreSQL Tips", Content = "PostgreSQL is a powerful database...",
                PublishedAt = DateTime.UtcNow.AddDays(-3), Blog = blog2, Author = bob,
                Tags = { tags[2] }
            },
            new Post
            {
                Title = "ASP.NET Minimal APIs", Content = "Minimal APIs are great for...",
                PublishedAt = DateTime.UtcNow.AddDays(-1), Blog = blog2, Author = charlie,
                Tags = { tags[4] }
            },
            new Post
            {
                Title = "EF Core Migrations", Content = "Migrations help manage schema...",
                PublishedAt = DateTime.UtcNow, Blog = blog2, Author = alice,
                Tags = { tags[1], tags[2] }
            }
        };
        db.Posts.AddRange(posts);

        db.Comments.AddRange(
            new Comment { Text = "Great article!", CreatedAt = DateTime.UtcNow.AddDays(-9), Post = posts[0], Author = bob },
            new Comment { Text = "Very helpful, thanks!", CreatedAt = DateTime.UtcNow.AddDays(-9), Post = posts[0], Author = charlie },
            new Comment { Text = "Can you write more?", CreatedAt = DateTime.UtcNow.AddDays(-8), Post = posts[0], Author = charlie },
            new Comment { Text = "Nice overview", CreatedAt = DateTime.UtcNow.AddDays(-7), Post = posts[1], Author = bob },
            new Comment { Text = "I prefer Podman", CreatedAt = DateTime.UtcNow.AddDays(-7), Post = posts[1], Author = charlie },
            new Comment { Text = "Useful tips!", CreatedAt = DateTime.UtcNow.AddDays(-4), Post = posts[2], Author = alice },
            new Comment { Text = "LINQ is amazing", CreatedAt = DateTime.UtcNow.AddDays(-4), Post = posts[2], Author = charlie },
            new Comment { Text = "Good stuff", CreatedAt = DateTime.UtcNow.AddDays(-2), Post = posts[3], Author = alice },
            new Comment { Text = "Thanks for sharing", CreatedAt = DateTime.UtcNow.AddDays(-1), Post = posts[4], Author = bob }
        );

        db.Contents.AddRange(
            new ArticleContent { Title = "What is ORM?", CreatedAt = DateTime.UtcNow.AddDays(-5), WordCount = 1500 },
            new ArticleContent { Title = "SOLID Principles", CreatedAt = DateTime.UtcNow.AddDays(-3), WordCount = 2200 },
            new VideoContent { Title = "EF Core Tutorial", CreatedAt = DateTime.UtcNow.AddDays(-4), DurationSeconds = 600 },
            new VideoContent { Title = "Docker Deep Dive", CreatedAt = DateTime.UtcNow.AddDays(-2), DurationSeconds = 1200 }
        );

        db.Notifications.AddRange(
            new EmailNotification { Message = "Welcome!", SentAt = DateTime.UtcNow.AddDays(-5), EmailAddress = "alice@example.com", Subject = "Welcome to the platform" },
            new EmailNotification { Message = "New post published", SentAt = DateTime.UtcNow.AddDays(-1), EmailAddress = "bob@example.com", Subject = "Check it out" },
            new PushNotification { Message = "You have a new comment", SentAt = DateTime.UtcNow.AddDays(-2), DeviceToken = "device-token-abc" },
            new PushNotification { Message = "New follower", SentAt = DateTime.UtcNow, DeviceToken = "device-token-xyz" }
        );

        db.SaveChanges();

        // Reactions добавляем после SaveChanges — нужны реальные PostId
        db.Reactions.AddRange(
            new Like { PostId = posts[0].Id, CreatedAt = DateTime.UtcNow.AddDays(-5), IsPositive = true },
            new Like { PostId = posts[0].Id, CreatedAt = DateTime.UtcNow.AddDays(-4), IsPositive = true },
            new Like { PostId = posts[1].Id, CreatedAt = DateTime.UtcNow.AddDays(-3), IsPositive = false },
            new Bookmark { PostId = posts[0].Id, CreatedAt = DateTime.UtcNow.AddDays(-5), Note = "Read later" },
            new Bookmark { PostId = posts[2].Id, CreatedAt = DateTime.UtcNow.AddDays(-2) }
        );

        db.SaveChanges();
    }
}
