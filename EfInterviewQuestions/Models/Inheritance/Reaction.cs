namespace EfInterviewQuestions.Models.Inheritance;

// TPC — таблицы "Likes" и "Bookmarks", базовой таблицы нет (UNION ALL для полиморфных запросов)
public abstract class Reaction
{
    public int Id { get; set; }
    public int PostId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class Like : Reaction
{
    public bool IsPositive { get; set; }
}

public class Bookmark : Reaction
{
    public string? Note { get; set; }
}
