namespace Model;

public record GroupInfo(int Id, string Name, string Code, int Members);
public record TaskChoice(int Id, string Title, string Prompt);
public record AssignRequest(int GroupId, int ExerciseId, DateTime DueDate);
public record ClassTask(int Id, int GroupId, string GroupName, string Title, string Prompt, DateTime DueDate, bool Visible);
