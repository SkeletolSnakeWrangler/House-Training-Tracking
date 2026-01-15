using Microsoft.AspNetCore.Mvc;
using System.Reflection;

namespace house_training_tracking.Controllers;

[ApiController]
[Route("api/[controller]")]
public class VersionController : ControllerBase
{
    /// <summary>
    /// Get the current application version from assembly
    /// Returns version, build date, and changelog
    /// </summary>
    [HttpGet]
    public IActionResult GetVersion()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var version = assembly.GetName().Version;

        // Format: Major.Minor.Patch
        var versionString = $"{version?.Major}.{version?.Minor}.{version?.Build}";

        // Get build date from assembly
        var buildDate = GetBuildDate(assembly);

        return Ok(new
        {
            version = versionString,
            buildDate = buildDate.ToString("yyyy-MM-dd HH:mm:ss UTC"),
            environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"
        });
    }

    /// <summary>
    /// Get changelog/what's new information
    /// This can be expanded to read from a file or database
    /// </summary>
    [HttpGet("changelog")]
    public IActionResult GetChangelog()
    {
        // For now, returning static changelog
        // In the future, this could read from a changelog.json file
        var changelog = new[]
        {
            new
            {
                version = "2.0.0",
                date = "2025-01-15",
                title = "Major Update: Unified Home Page",
                features = new[]
                {
                    "New unified home page with year selection",
                    "Role-based navigation that adapts to your permissions",
                    "Improved mobile experience",
                    "Enhanced audit logging throughout the application",
                    "Version tracking now appears in page headers"
                },
                bugFixes = new[]
                {
                    "Fixed badge reader timeout issues",
                    "Improved session management",
                    "Better error handling across all pages"
                }
            },
            new
            {
                version = "1.1.12",
                date = "2024-08-15",
                title = "Audit System Implementation",
                features = new[]
                {
                    "Added comprehensive audit logging",
                    "Admin actions audit page",
                    "Trainee actions tracking"
                },
                bugFixes = new string[] { }
            },
            new
            {
                version = "1.0.0",
                date = "2024-06-01",
                title = "Initial Production Release",
                features = new[]
                {
                    "Training enrollment system",
                    "Admin management interface",
                    "Kiosk mode for check-ins",
                    "Email notifications"
                },
                bugFixes = new string[] { }
            }
        };

        return Ok(changelog);
    }

    /// <summary>
    /// Check if user has seen the current version's changelog
    /// This uses session to track if the modal has been shown
    /// </summary>
    [HttpGet("has-seen-changelog")]
    public IActionResult HasSeenChangelog()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var version = assembly.GetName().Version;
        var versionString = $"{version?.Major}.{version?.Minor}.{version?.Build}";

        var seenVersion = HttpContext.Session.GetString("changelog_seen_version");
        var hasSeen = seenVersion == versionString;

        return Ok(new { hasSeen, currentVersion = versionString });
    }

    /// <summary>
    /// Mark that the user has seen the current version's changelog
    /// </summary>
    [HttpPost("mark-changelog-seen")]
    public IActionResult MarkChangelogSeen()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var version = assembly.GetName().Version;
        var versionString = $"{version?.Major}.{version?.Minor}.{version?.Build}";

        HttpContext.Session.SetString("changelog_seen_version", versionString);

        return Ok(new { success = true, version = versionString });
    }

    /// <summary>
    /// Get build date from assembly
    /// </summary>
    private DateTime GetBuildDate(Assembly assembly)
    {
        // Try to get build date from custom attribute (if you add one)
        var buildDateAttribute = assembly.GetCustomAttribute<BuildDateAttribute>();
        if (buildDateAttribute != null)
        {
            return buildDateAttribute.DateTime;
        }

        // Fallback: use last write time of the assembly file
        try
        {
            var location = assembly.Location;
            if (!string.IsNullOrEmpty(location) && File.Exists(location))
            {
                return File.GetLastWriteTimeUtc(location);
            }
        }
        catch
        {
            // Ignore errors
        }

        // Last resort: return current time
        return DateTime.UtcNow;
    }
}

/// <summary>
/// Custom attribute to store build date in assembly
/// Add this to AssemblyInfo.cs: [assembly: BuildDate("2025-01-15")]
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
public class BuildDateAttribute : Attribute
{
    public DateTime DateTime { get; }

    public BuildDateAttribute(string date)
    {
        DateTime = DateTime.Parse(date);
    }
}