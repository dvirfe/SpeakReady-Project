using DAL;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Model;
using System.ComponentModel.DataAnnotations;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController(UserDB users) : ControllerBase
{
    private async Task<bool> CanManageAsync(int? owner = null)
    {
        if (!int.TryParse(User.Identity?.Name, out int id)) return false;
        var caller = await users.GetUserByIdAsync(id);
        return caller is { IsActive: true } && User.IsInRole(caller.Role.ToString())
            && (owner.HasValue ? id == owner : caller.Role == UserRole.Admin);
    }

    [HttpGet]
    public async Task<ActionResult<List<User>>> GetAll() => Ok(await users.GetAllUsersAsync());

    [HttpGet("{id:int:min(1)}")]
    public async Task<ActionResult<User>> GetById(int id)
    {
        var user = await users.GetUserByIdAsync(id);
        return user is null ? NotFound(new { message = "המשתמש לא נמצא." }) : Ok(user);
    }

    [HttpGet("username-exists")]
    public async Task<ActionResult<bool>> UsernameExists([FromQuery, Required, StringLength(50)] string username)
        => Ok(await users.UsernameExistsAsync(username.Trim()));

    [HttpGet("email-exists")]
    public async Task<ActionResult<bool>> EmailExists([FromQuery, Required, EmailAddress, StringLength(254)] string email)
        => Ok(await users.EmailExistsAsync(email.Trim()));

    [HttpGet("count-by-role")]
    public async Task<ActionResult<List<RoleCount>>> CountByRole() => Ok(await users.CountUsersByRoleAsync());

    [HttpPost]
    public async Task<ActionResult<User>> Add(CreateUserRequest request)
    {
        List<string> errors = UserValidator.Validate(request);
        if (errors.Count > 0)
        {
            Console.WriteLine("[Register] Failed, invalid data");
            return BadRequest(errors);
        }
        string username = request.Username!.Trim();
        string email = request.Email!.Trim();
        if (await users.UsernameExistsAsync(username))
        {
            Console.WriteLine("[Register] Failed, username taken");
            return Conflict(new { message = "שם המשתמש כבר תפוס." });
        }
        if (await users.EmailExistsAsync(email))
        {
            Console.WriteLine("[Register] Failed, email taken");
            return Conflict(new { message = "כתובת הדואר כבר רשומה." });
        }
        var user = new User(username, request.FullName!.Trim(), email, request.Password!);
        try { user.Id = await users.AddUserAsync(user); }
        catch (DuplicateUserException)
        {
            Console.WriteLine("[Register] Failed, duplicate username or email during save");
            return Conflict(new { message = "שם המשתמש או כתובת הדואר כבר רשומים." });
        }
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, await users.GetUserByIdAsync(user.Id));
    }

    [HttpPost("login")]
    public async Task<ActionResult<User>> Login(LoginRequest request)
    {
        var user = await users.CheckLoginAsync(request.Username.Trim(), request.Password);
        if (user is not null)
        {
            var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, user.Id.ToString()), new Claim(ClaimTypes.Role, user.Role.ToString()) }, "LessonCookie");
            await HttpContext.SignInAsync("LessonCookie", new ClaimsPrincipal(identity));
        }
        else await HttpContext.SignOutAsync("LessonCookie");
        return user is null ? Unauthorized(new { message = "פרטי כניסה שגויים או חשבון לא פעיל." }) : Ok(user);
    }

    [HttpPut("{id:int:min(1)}/role")]
    public async Task<IActionResult> UpdateRole(int id, UpdateRoleRequest request)
    {
        if (!await CanManageAsync()) return Forbid();
        if (!Enum.IsDefined(request.Role)) return BadRequest(new { message = "התפקיד אינו תקין." });
        if (await users.GetUserByIdAsync(id) is null) return NotFound();
        await users.UpdateUserRoleAsync(id, request.Role);
        return NoContent();
    }

    [HttpGet("{id:int:min(1)}/image")]
    public async Task<ActionResult<byte[]>> GetImage(int id)
    {
        byte[]? image = await users.GetProfileImageAsync(id);
        if (image is null) return NotFound();
        return Ok(image);
    }

    [HttpPut("{id:int:min(1)}/image")]
    public async Task<IActionResult> UpdateImage(int id, [FromBody] byte[] image)
    {
        if (!await CanManageAsync(id)) return Forbid();
        if (image.Length > ProfileImage.MaxBytes || !ProfileImage.HasJpegMarkers(image))
            return BadRequest("Expected a JPEG image up to 1 MB.");
        if (!await users.UpdateProfileImageAsync(id, image)) return NotFound();
        return NoContent();
    }

    [HttpPut("{id:int:min(1)}/password")]
    public async Task<IActionResult> UpdatePassword(int id, UpdatePasswordRequest request)
    {
        if (!await CanManageAsync(id)) return Forbid();
        string error = UserValidator.ValidatePassword(request.Password);
        if (error != "") return BadRequest(new[] { error });
        if (await users.GetUserByIdAsync(id) is null) return NotFound();
        await users.UpdatePasswordAsync(id, request.Password!);
        return NoContent();
    }

    [HttpPut("{id:int:min(1)}/email")]
    public async Task<IActionResult> UpdateEmail(int id, UpdateEmailRequest request)
    {
        if (!await CanManageAsync(id)) return Forbid();
        string error = UserValidator.ValidateEmail(request.Email);
        if (error != "") return BadRequest(new[] { error });
        var user = await users.GetUserByIdAsync(id);
        if (user is null) return NotFound();
        var email = request.Email!.Trim();
        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase) && await users.EmailExistsAsync(email))
            return Conflict(new { message = "כתובת הדואר כבר רשומה." });
        try { await users.UpdateEmailAsync(id, email); }
        catch (DuplicateUserException) { return Conflict(new { message = "כתובת הדואר כבר רשומה." }); }
        return NoContent();
    }

    [HttpPut("{id:int:min(1)}/active")]
    public async Task<IActionResult> UpdateActive(int id, UpdateActiveRequest request)
    {
        if (!await CanManageAsync()) return Forbid();
        if (await users.GetUserByIdAsync(id) is null) return NotFound();
        await users.UpdateActiveAsync(id, request.IsActive);
        return NoContent();
    }
}

