using System.Text;
using System.Text.Json.Serialization;
using house_training_tracking.Data;
using house_training_tracking.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace house_training_tracking.Controllers
{
    [ApiController]
    [Route("api/audit")]
    public class AuditController : ControllerBase
    {
        private readonly TrainingDbContext _context;

        public AuditController(TrainingDbContext context)
        {
            _context = context;
        }

        // POST /api/audit/log
        [HttpPost("log")]
        public IActionResult LogAuditAction([FromBody] AuditLog log)
        {
            if (log == null || string.IsNullOrWhiteSpace(log.User) || string.IsNullOrWhiteSpace(log.Action))
                return BadRequest("Missing required fields.");

            log.TimeStamp = DateTime.UtcNow; // use UTC
            _context.AuditLogs.Add(log);
            _context.SaveChanges();
            return Ok();
        }

        // GET /api/audit/recent?type=Trainee|Admin&take=50
        [HttpGet("recent")]
        public IActionResult GetRecentAuditLogs([FromQuery] string? type, [FromQuery] int take = 50)
        {
            take = Math.Clamp(take, 1, 500);

            var query = _context.AuditLogs.AsQueryable();

            if (!string.IsNullOrWhiteSpace(type))
            {
                // normalize expected values to match your data
                if (type.Equals("Trainee", StringComparison.OrdinalIgnoreCase) ||
                    type.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                {
                    query = query.Where(a => a.UserType == type);
                }
            }

            var logs = query
                .OrderByDescending(a => a.TimeStamp)
                .Take(take)
                .Select(a => new RecentAuditLogDto
                {
                    user = a.User,
                    action = a.Action,
                    details = a.Details,
                    userType = a.UserType,
                    // emit EXACTLY "timestamp" for the front end
                    timestamp = a.TimeStamp
                })
                .ToList();

            return Ok(logs);
        }

        // GET /api/audit/trainee  -> CSV
        [HttpGet("trainee")]
        public IActionResult ExportTraineeAudit()
        {
            var auditData = _context.AuditLogs
                .Where(a => a.UserType == "Trainee")
                .OrderByDescending(a => a.TimeStamp)
                .ToList();

            var csv = GenerateAuditCsv(auditData);
            var bytes = Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", $"TraineeAudit_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv");
        }

        // GET /api/audit/admin  -> CSV
        [HttpGet("admin")]
        public IActionResult ExportAdminAudit()
        {
            var auditData = _context.AuditLogs
                .Where(a => a.UserType == "Admin")
                .OrderByDescending(a => a.TimeStamp)
                .ToList();

            var csv = GenerateAuditCsv(auditData);
            var bytes = Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", $"AdminAudit_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv");
        }

        private static string GenerateAuditCsv(List<AuditLog> logs)
        {
            var sb = new StringBuilder();
            sb.AppendLine("User,Action,Details,Timestamp");

            foreach (var log in logs)
            {
                var user = EscapeCsv(log.User);
                var action = EscapeCsv(log.Action);
                var details = EscapeCsv(log.Details ?? string.Empty);
                var ts = log.TimeStamp.ToString("yyyy-MM-dd HH:mm:ss");
                sb.AppendLine($"{user},{action},{details},{ts}");
            }

            return sb.ToString();

            static string EscapeCsv(string s)
            {
                if (s == null) return "";
                // Quote if contains comma, quote, or newline
                if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0)
                    return "\"" + s.Replace("\"", "\"\"") + "\"";
                return s;
            }
        }

        // DTO used to force exact json keys
        public class RecentAuditLogDto
        {
            public string? user { get; set; }
            public string? action { get; set; }
            public string? details { get; set; }
            public string? userType { get; set; }

            [JsonPropertyName("timestamp")]
            public DateTime timestamp { get; set; }
        }
    }
}
