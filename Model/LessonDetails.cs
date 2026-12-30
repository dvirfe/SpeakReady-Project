namespace Model;

// תוכן השיעור נטען רק כשפותחים אותו. נכתב בסיוע AI.
public record LessonSummary(int Id, string Title, int SortOrder, bool IsPublished, long ActiveCount);
public record LessonDetails(Lesson Lesson, List<Exercise> Exercises);

public static class LessonValidator
{
    public static string Validate(Lesson item)
    {
        if (string.IsNullOrWhiteSpace(item.Title) || item.Title.Length > 150) return "יש להזין כותרת עד 150 תווים.";
        if (string.IsNullOrWhiteSpace(item.Content) || item.Content.Length > 15000) return "יש להזין תוכן עד 15,000 תווים.";
        return item.SortOrder < 0 ? "המיקום חייב להיות מספר לא שלילי." : "";
    }

    public static string Validate(Exercise item)
    {
        if (string.IsNullOrWhiteSpace(item.PromptText) || item.PromptText.Length > 1000) return "יש להזין שאלה עד 1,000 תווים.";
        if (string.IsNullOrWhiteSpace(item.Instructions) || item.Instructions.Length > 15000) return "יש להזין הנחיות עד 15,000 תווים.";
        if (item.MaxSeconds is < 1 or > 120) return "משך ההקלטה חייב להיות בין שנייה אחת ל־120 שניות.";
        return item.SortOrder < 0 ? "המיקום חייב להיות מספר לא שלילי." : "";
    }
}
