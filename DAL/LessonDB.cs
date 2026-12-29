using Model;
using MySql.Data.MySqlClient;

namespace DAL;

// נכתב בסיוע AI. כל ערכי הקלט מועברים כפרמטרים.
public partial class LessonDB(string connectionString)
{
    private async Task<MySqlConnection> OpenAsync()
    {
        var db = new MySqlConnection(connectionString);
        try { await db.OpenAsync(); return db; }
        catch { db.Dispose(); throw; }
    }

    public async Task<List<LessonSummary>> ListAsync(int teacherId)
    {
        using var db = await OpenAsync();
        // LEFT JOIN משאיר ברשימה גם שיעורים שעדיין אין בהם תרגילים.
        using var cmd = new MySqlCommand("""
            SELECT l.LessonId, l.Title, l.SortOrder, l.IsPublished, COUNT(e.ExerciseId)
            FROM Lessons l LEFT JOIN Exercises e ON e.LessonId=l.LessonId AND e.IsActive=1
            WHERE l.CreatedByUserId=@teacher
            GROUP BY l.LessonId, l.Title, l.SortOrder, l.IsPublished
            ORDER BY l.SortOrder, l.LessonId
            """, db);
        cmd.Parameters.AddWithValue("@teacher", teacherId);
        using var rows = await cmd.ExecuteReaderAsync();
        var list = new List<LessonSummary>();
        while (await rows.ReadAsync())
            list.Add(new(rows.GetInt32(0), rows.GetString(1), rows.GetInt32(2), rows.GetBoolean(3), rows.GetInt64(4)));
        return list;
    }

    public async Task<LessonDetails?> ReadAsync(int id, int teacherId)
    {
        using var db = await OpenAsync();
        using var cmd = new MySqlCommand("""
            SELECT l.Title,l.Content,l.SortOrder,l.IsPublished,
                   e.ExerciseId,e.PromptText,e.Instructions,e.SortOrder,e.MaxSeconds,e.IsActive
            FROM Lessons l LEFT JOIN Exercises e ON e.LessonId=l.LessonId
            WHERE l.LessonId=@id AND (l.CreatedByUserId=@teacher)
            ORDER BY e.SortOrder,e.ExerciseId
            """, db);
        cmd.Parameters.AddWithValue("@id",id);
        cmd.Parameters.AddWithValue("@teacher",teacherId);
        using var rows = await cmd.ExecuteReaderAsync();
        LessonDetails? result = null;
        while (await rows.ReadAsync())
        {
            result ??= new(new Lesson { Id=id, Title=rows.GetString(0), Content=rows.GetString(1),
                SortOrder=rows.GetInt32(2), IsPublished=rows.GetBoolean(3) }, []);
            if (!rows.IsDBNull(4))
                result.Exercises.Add(new Exercise { Id=rows.GetInt32(4), LessonId=id, PromptText=rows.GetString(5),
                    Instructions=rows.GetString(6), SortOrder=rows.GetInt32(7), MaxSeconds=rows.GetInt32(8), IsActive=rows.GetBoolean(9) });
        }
        return result;
    }

    public async Task<int> SaveLessonAsync(int id, Lesson lesson, int teacherId)
    {
        using var db = await OpenAsync();
        string sql = id == 0
            ? "INSERT INTO Lessons (Title,Content,SortOrder,IsPublished,CreatedByUserId) VALUES (@title,@content,@sort,@published,@teacher)"
            : "UPDATE Lessons SET Title=@title,Content=@content,SortOrder=@sort,IsPublished=@published WHERE LessonId=@id AND CreatedByUserId=@teacher";
        using var cmd = new MySqlCommand(sql,db);
        cmd.Parameters.AddWithValue("@id",id);
        cmd.Parameters.AddWithValue("@teacher",teacherId);
        cmd.Parameters.AddWithValue("@title",lesson.Title.Trim());
        cmd.Parameters.AddWithValue("@content",lesson.Content.Trim());
        cmd.Parameters.AddWithValue("@sort",lesson.SortOrder);
        cmd.Parameters.AddWithValue("@published",lesson.IsPublished);
        return await SaveAsync(cmd,id);
    }

    public async Task<int> SaveExerciseAsync(int lessonId, int id, Exercise exercise, int teacherId)
    {
        using var db = await OpenAsync();
        string sql = id == 0
            ? """
              INSERT INTO Exercises (LessonId,PromptText,Instructions,SortOrder,MaxSeconds,IsActive)
              SELECT LessonId,@prompt,@instructions,@sort,@seconds,@active FROM Lessons
              WHERE LessonId=@lesson AND CreatedByUserId=@teacher
              """
            : """
              UPDATE Exercises SET PromptText=@prompt,Instructions=@instructions,SortOrder=@sort,
                  MaxSeconds=@seconds,IsActive=@active
              WHERE LessonId=@lesson AND ExerciseId=@id
                AND EXISTS (SELECT 1 FROM Lessons WHERE LessonId=@lesson AND CreatedByUserId=@teacher)
                AND (NOT EXISTS (SELECT 1 FROM PracticeAttempts WHERE ExerciseId=@id)
                     OR (BINARY PromptText=BINARY @prompt AND BINARY Instructions=BINARY @instructions AND MaxSeconds=@seconds))
              """;
        using var cmd = new MySqlCommand(sql,db);
        cmd.Parameters.AddWithValue("@teacher",teacherId);
        cmd.Parameters.AddWithValue("@lesson",lessonId);
        cmd.Parameters.AddWithValue("@id",id);
        cmd.Parameters.AddWithValue("@prompt",exercise.PromptText.Trim());
        cmd.Parameters.AddWithValue("@instructions",exercise.Instructions.Trim());
        cmd.Parameters.AddWithValue("@sort",exercise.SortOrder);
        cmd.Parameters.AddWithValue("@seconds",exercise.MaxSeconds);
        cmd.Parameters.AddWithValue("@active",exercise.IsActive);
        return await SaveAsync(cmd,id);
    }

    private static async Task<int> SaveAsync(MySqlCommand cmd, int id)
    {
        try
        {
            if (await cmd.ExecuteNonQueryAsync() == 0) return 0;
            return id == 0 ? checked((int)cmd.LastInsertedId) : id;
        }
        catch (MySqlException ex) when (ex.Number == 1452) { return 0; }
    }

    public async Task<bool> DeleteAsync(int lessonId, int? exerciseId, int teacherId)
    {
        using var db = await OpenAsync();
        string sql = exerciseId == null
            ? "DELETE FROM Lessons WHERE LessonId=@lesson AND IsPublished=0 AND CreatedByUserId=@teacher"
            : "DELETE FROM Exercises WHERE LessonId=@lesson AND ExerciseId=@exercise AND EXISTS (SELECT 1 FROM Lessons WHERE LessonId=@lesson AND CreatedByUserId=@teacher)";
        using var cmd = new MySqlCommand(sql,db);
        cmd.Parameters.AddWithValue("@teacher",teacherId);
        cmd.Parameters.AddWithValue("@lesson",lessonId);
        cmd.Parameters.AddWithValue("@exercise",exerciseId);
        // מפתחות זרים מונעים מחיקה כשיש תרגילים, הקצאות או ניסיונות תלויים.
        try { return await cmd.ExecuteNonQueryAsync() == 1; }
        catch (MySqlException ex) when (ex.Number == 1451) { return false; }
    }
}
