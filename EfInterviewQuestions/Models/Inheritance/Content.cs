namespace EfInterviewQuestions.Models.Inheritance;

// TPH — одна таблица "Contents" с колонкой-дискриминатором "ContentType"
public abstract class Content
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}

public class ArticleContent : Content
{
    public int WordCount { get; set; }
}

public class VideoContent : Content
{
    public int DurationSeconds { get; set; }
}
