namespace EfInterviewQuestions.Models;

public class Post
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Content { get; set; } = null!;
    public DateTime PublishedAt { get; set; }
    public int BlogId { get; set; }
    public virtual Blog Blog { get; set; } = null!;
    public int AuthorId { get; set; }
    public virtual Author Author { get; set; } = null!;
    public virtual ICollection<Comment> Comments { get; set; } = [];
    public virtual ICollection<Tag> Tags { get; set; } = [];
}
