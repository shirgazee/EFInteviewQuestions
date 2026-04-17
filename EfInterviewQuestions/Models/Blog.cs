namespace EfInterviewQuestions.Models;

public class Blog
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Url { get; set; } = null!;
    public int AuthorId { get; set; }
    public virtual Author Author { get; set; } = null!;
    public virtual ICollection<Post> Posts { get; set; } = [];

    public uint Version { get; set; }
}
