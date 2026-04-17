namespace EfInterviewQuestions.Models;

public class Comment
{
    public int Id { get; set; }
    public string Text { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public int PostId { get; set; }
    public virtual Post Post { get; set; } = null!;
    public int AuthorId { get; set; }
    public virtual Author Author { get; set; } = null!;
}
