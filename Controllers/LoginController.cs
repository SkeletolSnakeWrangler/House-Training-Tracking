using System.DirectoryServices.Protocols;
using System.Net;
using house_training_tracking.Models;
using house_training_tracking.Data;
using Microsoft.AspNetCore.Mvc;
using SQLitePCL;

namespace house_training_tracking.Controllers;

[ApiController]
public class LoginController : ControllerBase
{
    private readonly IConfiguration _configuration;
    private readonly TrainingDbContext _context;

    public LoginController(IConfiguration configuration, TrainingDbContext context)
    {
        _configuration = configuration;
        _context = context;
    }

    private void LogAudit(string user, string userType, string action, string? details = null)
    {
        _context.AuditLogs.Add(new AuditLog
        {
            User = user,
            UserType = userType,
            Action = action,
            Details = details,
            TimeStamp = DateTime.UtcNow
        });
        _context.SaveChanges();
    }

    // Returns the appropriate home URL based on user role/enrollment status
    [HttpGet("api/home")]
    public IActionResult GetHomeUrl()
    {
        var userEmail = HttpContext.Session.GetString("user_email");
        var userRole = HttpContext.Session.GetString("user_role");

        // Not logged in
        if (string.IsNullOrEmpty(userEmail))
        {
            return Ok(new { url = "/login" });
        }

        // Admin users
        if (userRole == "admin")
        {
            return Ok(new { url = "/admin/index.html" });
        }

        // Kiosk users
        if (userRole == "kiosk")
        {
            return Ok(new { url = "/admin/kiosk/index.html" });
        }

        // Trainee - check enrollment status
        var trainee = _context.Trainees
            .FirstOrDefault(t => t.Email.ToLower() == userEmail.ToLower());

        if (trainee != null && trainee.IsEnrolled)
        {
            return Ok(new { url = "/checkEnrollment" });
        }

        // Default: unenrolled trainee or not in system
        return Ok(new { url = "/register/index.html" });
    }

    [HttpPost("api/login")]
    public IActionResult Login([FromForm] string username, [FromForm] string password)
    {
        string fullEmail = username;
        if (!username.Contains("@"))
        {
            fullEmail = $"{username}@ohiohouse.gov";
        }

        if (AuthenticateWithLdap(username, password))
        {
            HttpContext.Session.Clear();

            HttpContext.Session.SetString("user_email", fullEmail);
            Console.WriteLine($"[LoginController] Set session: user_email = {fullEmail}");

            foreach (var cookie in HttpContext.Request.Cookies)
            {
                Console.WriteLine($"[LoginController] Incoming Cookie: {cookie.Key} = {cookie.Value}");
            }

            var kioskAdmins = new List<string>
            {
                "Brea.Frey@ohiohouse.gov",
                "Chynna.Brady@ohiohouse.gov",
                "Steve.Alcorn@ohiohouse.gov",
                "Jennifer.Tock@ohiohouse.gov",
                "Jill.Wilson@ohiohouse.gov",
                "Craig.Fleck@ohiohouse.gov"
            };

            var adminUsers = new List<string>
            {
                "Jacob.Landerman@ohiohouse.gov",
                "Ben.Coyle@ohiohouse.gov",
                "Dustin.Rosselit@ohiohouse.gov",
                "John.Sayers@ohiohouse.gov",
                "Angie.Garcia@ohiohouse.gov",
                "Kim.Zianno@ohiohouse.gov"
            };

            if (kioskAdmins.Any(k => k.Equals(fullEmail, StringComparison.OrdinalIgnoreCase)))
            {
                HttpContext.Session.SetString("user_role", "kiosk");
                LogAudit(fullEmail, "Admin", "Login", "Role=Kiosk");
                return Redirect("/admin/kiosk/index.html");
            }

            if (adminUsers.Any(a => a.Equals(username, StringComparison.OrdinalIgnoreCase) || a.Equals(fullEmail, StringComparison.OrdinalIgnoreCase)))
            {
                HttpContext.Session.SetString("user_role", "admin");
                LogAudit(fullEmail, "Admin", "Login", "Role=Admin");
                return Redirect("/admin/index.html");
            }

            var trainee = _context.Trainees
                .FirstOrDefault(t => t.Email.ToLower() == fullEmail.ToLower());

            LogAudit(
                fullEmail,
                "Trainee",
                "Login",
                trainee != null
                    ? $"TraineeId={trainee.Id}, IsEnrolled={trainee.IsEnrolled}"
                    : "TraineeNotInSystem"
            );

            if (trainee != null && trainee.IsEnrolled)
            {
                return Redirect("/checkEnrollment");
            }

            return Redirect("/register/index.html");
        }

        LogAudit(fullEmail, "Unknown", "Login failed", "Reason=InvalidCredentials");

        return Redirect("/login?error=invalid");
    }

    private bool AuthenticateWithLdap(string username, string password)
    {
        string lowerCaseUsername = username.ToLower();

        string? ldapServer = _configuration["Ldap:Server"];
        string? ldapDomain = _configuration["Ldap:Domain"];

        try
        {
            var ldapConnection = new LdapConnection(new LdapDirectoryIdentifier(ldapServer));

            ldapConnection.AuthType = AuthType.Basic;
            ldapConnection.Credential = new NetworkCredential(lowerCaseUsername, password, ldapDomain);
            ldapConnection.Bind();

            return true;
        }
        catch (LdapException)
        {
            return false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"LDAP Error: {ex.Message}");
            return false;
        }
    }
}