using DAL;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

[Route("api/teacher")]
public class ClassroomController(LessonDB db, UserDB users) : LearningController(users, UserRole.Teacher)
{
    [HttpGet("groups")]
    public Task<List<GroupInfo>> Groups() => db.GroupsAsync(AccountId,true);

    [HttpPost("groups")]
    public async Task<IActionResult> Create([FromBody] string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100) return BadRequest();
        await db.CreateGroupAsync(AccountId,name.Trim());
        return NoContent();
    }

    [HttpGet("choices")]
    public Task<List<TaskChoice>> Choices() => db.ChoicesAsync(AccountId);

    [HttpGet("tasks")]
    public Task<List<ClassTask>> Tasks() => db.TasksAsync(AccountId,true);

    [HttpPost("tasks")]
    public async Task<IActionResult> Assign(AssignRequest task)
    {
        if (task.DueDate.Date < DateTime.Today) return BadRequest();
        return await db.AssignAsync(AccountId,task) ? NoContent() : Conflict();
    }

    [HttpDelete("tasks/{id:int:min(1)}")]
    public async Task<IActionResult> Withdraw(int id) =>
        await db.WithdrawAsync(AccountId,id) ? NoContent() : NotFound();
}

[Route("api/student")]
public class StudentTasksController(LessonDB db, UserDB users) : LearningController(users, UserRole.Student)
{
    [HttpGet("groups")]
    public Task<List<GroupInfo>> Groups() => db.GroupsAsync(AccountId,false);

    [HttpPost("groups")]
    public async Task<IActionResult> Join([FromBody] string code) =>
        !string.IsNullOrWhiteSpace(code) && code.Trim().Length == 12 && await db.JoinAsync(AccountId,code.Trim().ToUpperInvariant())
            ? NoContent() : BadRequest();

    [HttpGet("tasks")]
    public Task<List<ClassTask>> Tasks() => db.TasksAsync(AccountId,false);

    [HttpGet("tasks/{id:int:min(1)}")]
    public async Task<IActionResult> Open(int id) =>
        await db.OpenTaskAsync(AccountId,id) is { } item ? Ok(item) : NotFound();
}
