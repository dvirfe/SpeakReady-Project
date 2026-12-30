using Model;
using MySql.Data.MySqlClient;

namespace DAL;

// השיוך הוא לתרגיל יחיד. התלמיד אינו מקבל תרגילים אחרים מאותו שיעור.
public partial class LessonDB
{
    public async Task<List<GroupInfo>> GroupsAsync(int userId, bool teacher)
    {
        using var db = await OpenAsync();
        string sql = teacher ? """
            SELECT g.GroupId,g.GroupName,g.JoinCode,COUNT(m.StudentId)
            FROM StudyGroups g LEFT JOIN GroupMembers m ON m.GroupId=g.GroupId AND m.IsActive
            WHERE g.TeacherId=@user AND g.IsActive
            GROUP BY g.GroupId,g.GroupName,g.JoinCode ORDER BY g.GroupId
            """ : """
            SELECT g.GroupId,g.GroupName,'',0 FROM StudyGroups g
            JOIN GroupMembers m ON m.GroupId=g.GroupId AND m.IsActive
            WHERE m.StudentId=@user AND g.IsActive ORDER BY g.GroupId
            """;
        using var cmd = new MySqlCommand(sql,db);
        cmd.Parameters.AddWithValue("@user",userId);
        using var rows = await cmd.ExecuteReaderAsync();
        List<GroupInfo> result = [];
        while (await rows.ReadAsync())
            result.Add(new(rows.GetInt32(0),rows.GetString(1),rows.GetString(2),rows.GetInt32(3)));
        return result;
    }

    public async Task CreateGroupAsync(int teacher, string name)
    {
        using var db = await OpenAsync();
        using var cmd = new MySqlCommand("INSERT INTO StudyGroups (TeacherId,GroupName,JoinCode) VALUES (@teacher,@name,@code)",db);
        cmd.Parameters.AddWithValue("@teacher",teacher);
        cmd.Parameters.AddWithValue("@name",name);
        cmd.Parameters.AddWithValue("@code",Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(6)));
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<bool> JoinAsync(int student, string code)
    {
        using var db = await OpenAsync();
        using var cmd = new MySqlCommand("""
            INSERT INTO GroupMembers (GroupId,StudentId)
            SELECT GroupId,@student FROM StudyGroups WHERE JoinCode=@code AND IsActive
            ON DUPLICATE KEY UPDATE IsActive=TRUE
            """,db);
        cmd.Parameters.AddWithValue("@student",student);
        cmd.Parameters.AddWithValue("@code",code);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<List<TaskChoice>> ChoicesAsync(int teacher)
    {
        using var db = await OpenAsync();
        using var cmd = new MySqlCommand("""
            SELECT e.ExerciseId,l.Title,e.PromptText FROM Lessons l JOIN Exercises e ON e.LessonId=l.LessonId
            WHERE l.CreatedByUserId=@teacher AND l.IsPublished AND e.IsActive
            ORDER BY l.SortOrder,l.LessonId,e.SortOrder,e.ExerciseId
            """,db);
        cmd.Parameters.AddWithValue("@teacher",teacher);
        using var rows = await cmd.ExecuteReaderAsync();
        List<TaskChoice> choices = [];
        while (await rows.ReadAsync()) choices.Add(new(rows.GetInt32(0),rows.GetString(1),rows.GetString(2)));
        return choices;
    }

    public async Task<bool> AssignAsync(int teacher, AssignRequest task)
    {
        using var db = await OpenAsync();
        using var cmd = new MySqlCommand("""
            INSERT INTO Assignments (GroupId,ExerciseId,DueAt)
            SELECT g.GroupId,e.ExerciseId,@due FROM StudyGroups g
            JOIN Lessons l ON l.CreatedByUserId=g.TeacherId AND l.IsPublished
            JOIN Exercises e ON e.LessonId=l.LessonId AND e.IsActive
            WHERE g.TeacherId=@teacher AND g.GroupId=@group AND g.IsActive AND e.ExerciseId=@exercise
              AND NOT EXISTS (SELECT 1 FROM Assignments WHERE GroupId=@group AND ExerciseId=@exercise AND IsActive)
            """,db);
        cmd.Parameters.AddWithValue("@teacher",teacher);
        cmd.Parameters.AddWithValue("@group",task.GroupId);
        cmd.Parameters.AddWithValue("@exercise",task.ExerciseId);
        cmd.Parameters.AddWithValue("@due",task.DueDate.Date.AddHours(23).AddMinutes(59));
        return await cmd.ExecuteNonQueryAsync() == 1;
    }

    public async Task<bool> WithdrawAsync(int teacher, int id)
    {
        using var db = await OpenAsync();
        using var cmd = new MySqlCommand("""
            UPDATE Assignments a JOIN StudyGroups g ON g.GroupId=a.GroupId
            SET a.IsActive=0 WHERE a.AssignmentId=@id AND g.TeacherId=@teacher AND a.IsActive
            """,db);
        cmd.Parameters.AddWithValue("@teacher",teacher);
        cmd.Parameters.AddWithValue("@id",id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    private const string TaskTables = """
        FROM Assignments a JOIN StudyGroups g ON g.GroupId=a.GroupId AND g.IsActive
        JOIN Exercises e ON e.ExerciseId=a.ExerciseId
        JOIN Lessons l ON l.LessonId=e.LessonId AND l.CreatedByUserId=g.TeacherId
        JOIN Users u ON u.UserId=g.TeacherId AND u.IsActive AND u.Role='Teacher'

        """;
    private const string ForMember = """
        JOIN GroupMembers m ON m.GroupId=g.GroupId AND m.IsActive
        WHERE m.StudentId=@user AND a.IsActive AND e.IsActive AND l.IsPublished
        """;

    public async Task<List<ClassTask>> TasksAsync(int userId, bool teacher)
    {
        using var db = await OpenAsync();
        using var cmd = new MySqlCommand("""
            SELECT a.AssignmentId,g.GroupId,g.GroupName,l.Title,e.PromptText,a.DueAt,(l.IsPublished AND e.IsActive)

            """ + TaskTables + (teacher ? "WHERE g.TeacherId=@user AND a.IsActive" : ForMember)
            + " ORDER BY g.GroupId,l.SortOrder,l.LessonId,e.SortOrder,e.ExerciseId",db);
        cmd.Parameters.AddWithValue("@user",userId);
        using var rows = await cmd.ExecuteReaderAsync();
        List<ClassTask> tasks = [];
        while (await rows.ReadAsync())
            tasks.Add(new(rows.GetInt32(0),rows.GetInt32(1),rows.GetString(2),rows.GetString(3),rows.GetString(4),rows.GetDateTime(5),rows.GetBoolean(6)));
        return tasks;
    }

    public async Task<LessonDetails?> OpenTaskAsync(int student, int id)
    {
        using var db = await OpenAsync();
        using var cmd = new MySqlCommand(
            "SELECT l.Title,l.Content,e.ExerciseId,e.PromptText,e.Instructions,e.MaxSeconds "
            + TaskTables + ForMember + " AND a.AssignmentId=@id",db);
        cmd.Parameters.AddWithValue("@user",student);
        cmd.Parameters.AddWithValue("@id",id);
        using var row = await cmd.ExecuteReaderAsync();
        if (!await row.ReadAsync()) return null;
        return new(new Lesson { Title=row.GetString(0), Content=row.GetString(1) },
            [new Exercise { Id=row.GetInt32(2), PromptText=row.GetString(3), Instructions=row.GetString(4), MaxSeconds=row.GetInt32(5) }]);
    }
}
