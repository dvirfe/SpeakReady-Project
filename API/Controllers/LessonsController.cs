using DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using Model;

namespace API.Controllers;

// נכתב בסיוע AI. מסלול התלמיד מסנן טיוטות גם בפנייה ישירה לפי מזהה.
[ApiController, Route("api/lessons")]
public class LessonsController(LessonDB lessons) : ControllerBase
{
    [HttpGet]
    public Task<List<LessonSummary>> List() => lessons.ListAsync(true);

    [HttpGet("{id:int:min(1)}")]
    public async Task<IActionResult> Get(int id) =>
        await lessons.ReadAsync(id,true) is { } item ? Ok(item) : NotFound();
}

[Authorize, ApiController, Route("api/admin/lessons")]
public class LessonAdminController(LessonDB lessons, UserDB users) : Controller
{
    private int AdminId => int.Parse(User.Identity!.Name!);

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (await users.GetUserByIdAsync(AdminId) is not { IsActive:true, Role:UserRole.Admin })
        {
            context.Result = Forbid();
            return;
        }
        await next();
    }

    [HttpGet]
    public Task<List<LessonSummary>> List() => lessons.ListAsync(false);

    [HttpGet("{id:int:min(1)}")]
    public async Task<IActionResult> Get(int id) =>
        await lessons.ReadAsync(id,false) is { } item ? Ok(item) : NotFound();

    [HttpPost]
    [HttpPut("{id:int:min(1)}")]
    public async Task<IActionResult> Save([FromBody] Lesson lesson, [FromRoute] int id = 0)
    {
        string error = LessonValidator.Validate(lesson);
        if (error.Length > 0) return BadRequest(error);
        int saved = await lessons.SaveLessonAsync(id,lesson,AdminId);
        return saved == 0 ? NotFound() : Ok(saved);
    }

    [HttpPost("{lessonId:int:min(1)}/exercises")]
    [HttpPut("{lessonId:int:min(1)}/exercises/{id:int:min(1)}")]
    public async Task<IActionResult> Exercise(int lessonId, [FromBody] Exercise exercise, [FromRoute] int id = 0)
    {
        string error = LessonValidator.Validate(exercise);
        if (error.Length > 0) return BadRequest(error);
        int saved = await lessons.SaveExerciseAsync(lessonId,id,exercise);
        return saved == 0 ? Conflict() : Ok(saved);
    }

    [HttpDelete("{lessonId:int:min(1)}")]
    [HttpDelete("{lessonId:int:min(1)}/exercises/{exerciseId:int:min(1)}")]
    public async Task<IActionResult> Delete(int lessonId, [FromRoute] int? exerciseId = null) =>
        await lessons.DeleteAsync(lessonId,exerciseId) ? NoContent() : Conflict();
}
