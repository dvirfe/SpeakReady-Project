using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using Model;

namespace API.Controllers;

// בקר משותף למסלולי הלמידה. בודקים תפקיד עדכני בכל בקשה.
[Authorize, ApiController]
public abstract class LearningController(UserDB users, UserRole role) : Controller
{
    protected int AccountId => int.Parse(User.Identity!.Name!);

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!User.IsInRole(role.ToString()) ||
            await users.GetUserByIdAsync(AccountId) is not { IsActive: true } account || account.Role != role)
        {
            context.Result = Forbid();
            return;
        }
        await next();
    }
}

[Route("api/teacher/lessons")]
public class LessonsController(LessonDB lessons, UserDB users) : LearningController(users, UserRole.Teacher)
{
    [HttpGet]
    public Task<List<LessonSummary>> List() => lessons.ListAsync(AccountId);

    [HttpGet("{id:int:min(1)}")]
    public async Task<IActionResult> Get(int id) =>
        await lessons.ReadAsync(id,AccountId) is { } item ? Ok(item) : NotFound();

    [HttpPost]
    [HttpPut("{id:int:min(1)}")]
    public async Task<IActionResult> Save([FromBody] Lesson lesson, [FromRoute] int id = 0)
    {
        string error = LessonValidator.Validate(lesson);
        if (error.Length > 0) return BadRequest(error);
        int saved = await lessons.SaveLessonAsync(id,lesson,AccountId);
        return saved == 0 ? NotFound() : Ok(saved);
    }

    [HttpPost("{lessonId:int:min(1)}/exercises")]
    [HttpPut("{lessonId:int:min(1)}/exercises/{id:int:min(1)}")]
    public async Task<IActionResult> Exercise(int lessonId, [FromBody] Exercise exercise, [FromRoute] int id = 0)
    {
        string error = LessonValidator.Validate(exercise);
        if (error.Length > 0) return BadRequest(error);
        int saved = await lessons.SaveExerciseAsync(lessonId,id,exercise,AccountId);
        return saved == 0 ? Conflict() : Ok(saved);
    }

    [HttpDelete("{lessonId:int:min(1)}")]
    [HttpDelete("{lessonId:int:min(1)}/exercises/{exerciseId:int:min(1)}")]
    public async Task<IActionResult> Delete(int lessonId, [FromRoute] int? exerciseId = null) =>
        await lessons.DeleteAsync(lessonId,exerciseId,AccountId) ? NoContent() : Conflict();
}
