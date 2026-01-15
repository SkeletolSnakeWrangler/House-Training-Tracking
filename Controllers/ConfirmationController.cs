using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using Microsoft.EntityFrameworkCore;
using house_training_tracking.Data;
using house_training_tracking.RequestObjects;
using house_training_tracking.Services;
using System.Text;
using house_training_tracking.Models;

namespace house_training_tracking.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ConfirmationController : ControllerBase
    {
        private readonly TrainingDbContext _context;
        private readonly EmailService _emailService;

        public ConfirmationController(TrainingDbContext context, EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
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

        [HttpGet("get-enrolled-trainings")]
        public IActionResult GetEnrolledTrainings([FromQuery] int? traineeId = null)
        {
            Trainee? trainee;

            if (traineeId.HasValue)
            {
                trainee = _context.Trainees.FirstOrDefault(t => t.Id == traineeId.Value);
            }
            else
            {
                var email = HttpContext.Session.GetString("user_email")?.ToLower().Trim();
                if (string.IsNullOrEmpty(email))
                    return Unauthorized("User not logged in");

                trainee = _context.Trainees.FirstOrDefault(t => t.Email.ToLower() == email);
            }

            if (trainee == null)
                return NotFound("Trainee not found");

            if (!trainee.IsEnrolled)
                return Ok(new List<object>());

            var trainings = _context.TraineeTraining
                .Where(tt => tt.TraineeId == trainee.Id)
                .Include(tt => tt.Training)
                .Select(tt => new
                {
                    trainingId = tt.TrainingId,
                    tt.Training.Name,
                    tt.Training.Description,
                    tt.Training.StartDateTime,
                    tt.Training.EndDateTime,
                    tt.IsCompleted,
                    tt.IsLate
                })
                .ToList();

            return Ok(trainings);
        }

        [HttpPost("remove-training")]
        public IActionResult RemoveTraining([FromBody] TrainingRemoveRequest request)
        {
            Console.WriteLine($"[DEBUG] Received POST to remove-training");

            var email = HttpContext.Session.GetString("user_email");
            if (string.IsNullOrEmpty(email))
                return Unauthorized("Not logged in");

            var trainee = _context.Trainees.FirstOrDefault(t => t.Email.ToLower() == email.ToLower());
            if (trainee == null)
                return NotFound("Trainee not found");

            var record = _context.TraineeTraining
                .Include(tt => tt.Training)
                .FirstOrDefault(tt => tt.TraineeId == trainee.Id && tt.TrainingId == request.TrainingId && trainee.IsEnrolled);

            if (record == null)
                return NotFound("Training enrollment not found");

            var trainingName = record.Training?.Name ?? $"TrainingId={request.TrainingId}";

            bool isOptional = !record.Training.Name.Contains("MANDATORY");
            if (isOptional)
            {
                var optionalCount = _context.TraineeTraining
                    .Include(tt => tt.Training)
                    .Count(tt => tt.TraineeId == trainee.Id && !tt.Training.Name.Contains("MANDATORY"));

                if (optionalCount <= 5)
                {
                    return BadRequest("You must remain enrolled in at least 3 additional trainings.");
                }
            }

            _context.TraineeTraining.Remove(record);
            _context.SaveChanges();

            LogAudit(
                trainee.UserName,
                "Trainee",
                "Self-removed from training",
                $"TraineeId={trainee.Id}, TrainingId={request.TrainingId}, Training=\"{trainingName}\""
            );

            return Ok("Training removed");
        }

        public class ConfirmationRequest
        {
            public string? Email { get; set; }
            public int? TraineeId { get; set; }
        }

        [HttpPost("send-confirmation")]
        public async Task<IActionResult> SendConfirmationEmail([FromBody] ConfirmationRequest request)
        {
            try
            {
                Trainee? trainee;

                if (request.TraineeId.HasValue)
                {
                    trainee = _context.Trainees.FirstOrDefault(t => t.Id == request.TraineeId.Value);
                }
                else
                {
                    string? email = request?.Email?.ToLower().Trim();
                    if (string.IsNullOrEmpty(email)) return Unauthorized("Email is required");

                    trainee = _context.Trainees.FirstOrDefault(t => t.Email.ToLower() == email);
                }

                if (trainee == null) return NotFound("Trainee not found");

                var trainings = _context.TraineeTraining
                    .Where(tt => tt.TraineeId == trainee.Id)
                    .Include(tt => tt.Training)
                    .ToList();

                var bodyBuilder = new StringBuilder();

                bodyBuilder.AppendLine("<h2 style='color:#2c3e50;'>Training Registration Confirmation</h2>");
                bodyBuilder.AppendLine("<p>Below is the list of trainings you are registered for:</p>");
                bodyBuilder.AppendLine("<ul style='padding-left: 20px; font-family: Arial, sans-serif;'>");

                foreach (var tt in trainings)
                {
                    bodyBuilder.AppendLine($@"
                <li style='margin-bottom: 1em;'>
                    <strong style='font-size: 1.1em;'>{tt.Training.Name}</strong><br/>
                    <span>{tt.Training.Description}</span><br/>
                    <span><em>{tt.Training.StartDateTime:dddd, MMMM d, yyyy h:mm tt} - {tt.Training.EndDateTime:dddd, MMMM d, yyyy h:mm tt}</em></span>
                </li>");
                }

                bodyBuilder.AppendLine("</ul>");
                bodyBuilder.AppendLine("<p>If any of this looks incorrect, please reply to this email or contact <a href='mailto:Trainings@OhioHouse.gov'>Trainings@OhioHouse.gov</a>.</p>");

                bodyBuilder.AppendLine(@"
            <br/>
            <table style='width: 100%; max-width: 600px; background-color: #1f2c39; color: white; font-family: Arial, sans-serif; padding: 1em; border-radius: 6px;'>
                <tr>
                    <td style='width: 80px;'>
                        <img src=""cid:ClassicSeal.png"" alt=""Ohio House Seal"" height=""75"" align=""center"" />
                    </td>
                    <td style='padding-left: 1em;'>
                        <div style='font-size: 1.2em; font-weight: bold;'>House Trainings</div>
                        <div>Ohio House of Representatives</div>
                        <div>77 S. High Street | 12th Floor | Columbus, OH 43215</div>
                        <div>O: 614.466.4308 | E: 
                            <a href='mailto:Trainings@ohiohouse.gov' style='color: #73b1ff;'>Trainings@ohiohouse.gov</a>
                        </div>
                    </td>
                </tr>
            </table>
        ");

                var emailRequest = new EmailRequest
                {
                    Recipients = new List<string> { trainee.Email },
                    Subject = "2025 Summer Training Series Registration Confirmation",
                    Body = bodyBuilder.ToString(),
                    IsAdmin = false
                };

                await _emailService.SendEmail(emailRequest);

                LogAudit(
                    trainee.UserName,
                    "Trainee",
                    "Confirmation email sent",
                    $"TraineeId={trainee.Id}, Email=\"{trainee.Email}\", TrainingCount={trainings.Count}"
                );

                return Ok("Confirmation email sent");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] Confirmation email failed: {ex.Message}");
                return StatusCode(500, $"Failed to send confirmation: {ex.Message}");
            }
        }
    }
}