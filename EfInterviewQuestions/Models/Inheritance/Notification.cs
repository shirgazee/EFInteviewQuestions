namespace EfInterviewQuestions.Models.Inheritance;

// TPT — базовая таблица "Notifications" + "EmailNotifications" + "PushNotifications" (JOIN)
public abstract class Notification
{
    public int Id { get; set; }
    public string Message { get; set; } = null!;
    public DateTime SentAt { get; set; }
}

public class EmailNotification : Notification
{
    public string EmailAddress { get; set; } = null!;
    public string Subject { get; set; } = null!;
}

public class PushNotification : Notification
{
    public string DeviceToken { get; set; } = null!;
}
