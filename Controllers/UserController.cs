using Microsoft.AspNetCore.Mvc;
using house_training_tracking.Data;
using Microsoft.EntityFrameworkCore;

namespace house_training_tracking.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    private readonly TrainingDbContext _context;

    public UserController(TrainingDbContext context)
    {
        _context = context;
    }

    /// Get the current user's role from session
    [HttpGet("role")]
    public IActionResult GetUserRole()
    {
        var userRole = HttpContext.Session.GetString("user_role");
        var userEmail = HttpContext.Session.GetString("user_email");

        if (string.IsNullOrEmpty(userEmail))
        {
            return Unauthorized(new { role = "none", message = "Not logged in" });
        }

        // Default to trainee if no role is set
        if (string.IsNullOrEmpty(userRole))
        {
            userRole = "trainee";
        }

        return Ok(new { role = userRole, email = userEmail });
    }
}