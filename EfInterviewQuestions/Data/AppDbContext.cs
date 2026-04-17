using EfInterviewQuestions.Models;
using EfInterviewQuestions.Models.Inheritance;
using Microsoft.EntityFrameworkCore;

namespace EfInterviewQuestions.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<Blog> Blogs => Set<Blog>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<Content> Contents => Set<Content>();
    public DbSet<ArticleContent> ArticleContents => Set<ArticleContent>();
    public DbSet<VideoContent> VideoContents => Set<VideoContent>();

    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<EmailNotification> EmailNotifications => Set<EmailNotification>();
    public DbSet<PushNotification> PushNotifications => Set<PushNotification>();

    public DbSet<Reaction> Reactions => Set<Reaction>();
    public DbSet<Like> Likes => Set<Like>();
    public DbSet<Bookmark> Bookmarks => Set<Bookmark>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Concurrency — PostgreSQL xmin (аналог [Timestamp] byte[] RowVersion в SQL Server)
        modelBuilder.Entity<Blog>()
            .Property(b => b.Version)
            .IsRowVersion();

        modelBuilder.Entity<Post>()
            .HasMany(p => p.Tags)
            .WithMany(t => t.Posts);

        // TPH — одна таблица, колонка-дискриминатор
        modelBuilder.Entity<Content>()
            .HasDiscriminator<string>("ContentType")
            .HasValue<ArticleContent>("Article")
            .HasValue<VideoContent>("Video");

        // TPT — таблица на каждый тип (JOIN)
        modelBuilder.Entity<Notification>().UseTptMappingStrategy();

        // TPC — таблица на конкретный тип (UNION ALL)
        modelBuilder.Entity<Reaction>().UseTpcMappingStrategy();
    }
}
