using Microsoft.AspNetCore.Mvc;
using house_training_tracking.Data;
using house_training_tracking.Models;

namespace house_training_tracking.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BadgeReaderController : ControllerBase
    {
        private readonly TrainingDbContext _context;
        private readonly IConfiguration _configuration;

        public BadgeReaderController(TrainingDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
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

        [HttpGet("{badgeId}")]
        public IActionResult GetTraineeByBadge(int badgeId, [FromQuery] int trainingId)
        {
            var trainee = _context.Trainees.FirstOrDefault(t => t.Id == badgeId);
            if (trainee == null)
            {
                return NotFound();
            }

            var training = _context.Trainings.FirstOrDefault(t => t.Id == trainingId);
            var trainingName = training?.Name ?? $"TrainingId={trainingId}";

            var trainingRecord = _context.TraineeTraining
                .FirstOrDefault(tt => tt.TraineeId == trainee.Id && tt.TrainingId == trainingId);

            if (trainingRecord == null)
            {
                var lateRecord = new TraineeTraining
                {
                    TraineeId = trainee.Id,
                    TrainingId = trainingId,
                    IsCompleted = true,
                    CompletionDate = DateTime.UtcNow,
                    IsLate = true
                };
                _context.TraineeTraining.Add(lateRecord);
                _context.SaveChanges();

                LogAudit(
                    trainee.UserName,
                    "Trainee",
                    "Late check-in (badge)",
                    $"TrainingId={trainingId}, Training=\"{trainingName}\""
                );

                return Ok(new
                {
                    firstName = trainee.FirstName,
                    lastName = trainee.LastName,
                    isLate = true,
                    removed = false
                });
            }

            if (trainingRecord.IsCompleted)
            {
                var setting = _context.AdminSettings.FirstOrDefault(s => s.Key == "EnableCheckout");
                bool checkoutEnabled = bool.TryParse(setting?.Value, out var result) && result;

                if (!checkoutEnabled)
                {
                    return BadRequest("Check-out is disabled.");
                }

                trainingRecord.IsCompleted = false;
                trainingRecord.CompletionDate = null;
                _context.SaveChanges();

                LogAudit(
                    trainee.UserName,
                    "Trainee",
                    "Checked out (badge)",
                    $"TrainingId={trainingId}, Training=\"{trainingName}\""
                );

                return Ok(new
                {
                    firstName = trainee.FirstName,
                    lastName = trainee.LastName,
                    isLate = trainingRecord.IsLate,
                    removed = true
                });
            }
            else
            {
                trainingRecord.IsCompleted = true;
                trainingRecord.CompletionDate = DateTime.UtcNow;
                _context.SaveChanges();

                LogAudit(
                    trainee.UserName,
                    "Trainee",
                    "Checked in (badge)",
                    $"TrainingId={trainingId}, Training=\"{trainingName}\""
                );

                return Ok(new
                {
                    firstName = trainee.FirstName,
                    lastName = trainee.LastName,
                    isLate = trainingRecord.IsLate,
                    removed = false
                });
            }
        }

        [HttpGet("byUsername/{username}")]
        public IActionResult GetTraineeByUsername(string username, [FromQuery] int trainingId)
        {
            var trainee = _context.Trainees
                .FirstOrDefault(t => t.UserName.ToLower().Trim() == username.ToLower().Trim());

            if (trainee == null)
            {
                return NotFound();
            }

            var training = _context.Trainings.FirstOrDefault(t => t.Id == trainingId);
            var trainingName = training?.Name ?? $"TrainingId={trainingId}";

            var trainingRecord = _context.TraineeTraining
                .FirstOrDefault(tt => tt.TraineeId == trainee.Id && tt.TrainingId == trainingId);

            if (trainingRecord == null)
            {
                _context.TraineeTraining.Add(new TraineeTraining
                {
                    TraineeId = trainee.Id,
                    TrainingId = trainingId,
                    IsCompleted = true,
                    CompletionDate = DateTime.UtcNow,
                    IsLate = true
                });

                _context.SaveChanges();

                LogAudit(
                    trainee.UserName,
                    "Trainee",
                    "Late check-in (username)",
                    $"TrainingId={trainingId}, Training=\"{trainingName}\""
                );

                return Ok(new
                {
                    firstName = trainee.FirstName,
                    lastName = trainee.LastName,
                    isLate = true,
                    removed = false
                });
            }

            if (trainingRecord.IsCompleted)
            {
                trainingRecord.IsCompleted = false;
                trainingRecord.CompletionDate = null;
                _context.SaveChanges();

                LogAudit(
                    trainee.UserName,
                    "Trainee",
                    "Checked out (username)",
                    $"TrainingId={trainingId}, Training=\"{trainingName}\""
                );

                return Ok(new
                {
                    firstName = trainee.FirstName,
                    lastName = trainee.LastName,
                    isLate = trainingRecord.IsLate,
                    removed = true
                });
            }
            else
            {
                trainingRecord.IsCompleted = true;
                trainingRecord.CompletionDate = DateTime.UtcNow;
                _context.SaveChanges();

                LogAudit(
                    trainee.UserName,
                    "Trainee",
                    "Checked in (username)",
                    $"TrainingId={trainingId}, Training=\"{trainingName}\""
                );

                return Ok(new
                {
                    firstName = trainee.FirstName,
                    lastName = trainee.LastName,
                    isLate = trainingRecord.IsLate,
                    removed = false
                });
            }
        }

        [HttpGet("expected/{trainingId}")]
        public IActionResult GetExpectedTrainees(int trainingId)
        {
            var trainees = from tt in _context.TraineeTraining
                           join t in _context.Trainees on tt.TraineeId equals t.Id
                           where tt.TrainingId == trainingId
                           select new
                           {
                               firstName = t.FirstName,
                               lastName = t.LastName,
                               userName = t.UserName
                           };

            return Ok(trainees.ToList());
        }

        [HttpGet("report/{trainingId}")]
        public IActionResult GetTrainingReport(int trainingId)
        {
            var report = from tt in _context.TraineeTraining
                         join t in _context.Trainees on tt.TraineeId equals t.Id
                         where tt.TrainingId == trainingId
                         select new
                         {
                             fullName = $"{t.FirstName} {t.LastName}",
                             userName = t.UserName,
                             isCompleted = tt.IsCompleted,
                             isLate = tt.IsLate
                         };

            return Ok(report.ToList());
        }

        [HttpPost("byUsername/checkin/{username}")]
        public IActionResult ManualCheckInByUsername(string username, [FromQuery] int trainingId)
        {
            var trainee = _context.Trainees.FirstOrDefault(t => t.UserName.ToLower().Trim() == username.ToLower().Trim());
            if (trainee == null) return NotFound();

            var training = _context.Trainings.FirstOrDefault(t => t.Id == trainingId);
            var trainingName = training?.Name ?? $"TrainingId={trainingId}";

            var trainingRecord = _context.TraineeTraining.FirstOrDefault(tt => tt.TraineeId == trainee.Id && tt.TrainingId == trainingId);

            bool isLateCheckIn = false;

            if (trainingRecord == null)
            {
                _context.TraineeTraining.Add(new TraineeTraining
                {
                    TraineeId = trainee.Id,
                    TrainingId = trainingId,
                    IsCompleted = true,
                    CompletionDate = DateTime.UtcNow,
                    IsLate = true
                });
                isLateCheckIn = true;
            }
            else if (!trainingRecord.IsCompleted)
            {
                trainingRecord.IsCompleted = true;
                trainingRecord.CompletionDate = DateTime.UtcNow;
            }

            _context.SaveChanges();

            var adminUser = HttpContext.Session.GetString("user_email") ?? "kiosk";
            LogAudit(
                adminUser,
                "Admin",
                isLateCheckIn ? "Manual late check-in" : "Manual check-in",
                $"Trainee=\"{trainee.UserName}\", TrainingId={trainingId}, Training=\"{trainingName}\""
            );

            return Ok(new
            {
                firstName = trainee.FirstName,
                lastName = trainee.LastName,
                isLate = trainingRecord?.IsLate ?? true,
                removed = false
            });
        }

        [HttpPost("byUsername/checkout/{username}")]
        public IActionResult ManualCheckOutByUsername(string username, [FromQuery] int trainingId)
        {
            var trainee = _context.Trainees.FirstOrDefault(t => t.UserName.ToLower().Trim() == username.ToLower().Trim());
            if (trainee == null) return NotFound();

            Console.WriteLine($"[SCAN] Trainee found: {trainee.Id} | TrainingId: {trainingId}");

            var training = _context.Trainings.FirstOrDefault(t => t.Id == trainingId);
            var trainingName = training?.Name ?? $"TrainingId={trainingId}";

            var trainingRecord = _context.TraineeTraining
                .FirstOrDefault(tt => tt.TraineeId == trainee.Id && tt.TrainingId == trainingId);

            if (trainingRecord == null)
            {
                Console.WriteLine($"[SCAN] No existing record found for TraineeId={trainee.Id}, TrainingId={trainingId}");
                return NotFound("Training record not found");
            }
            else
            {
                Console.WriteLine($"[SCAN] Existing record found: IsCompleted={trainingRecord.IsCompleted}, IsLate={trainingRecord.IsLate}");
            }

            trainingRecord.IsCompleted = false;
            trainingRecord.CompletionDate = null;

            _context.SaveChanges();

            var adminUser = HttpContext.Session.GetString("user_email") ?? "kiosk";
            LogAudit(
                adminUser,
                "Admin",
                "Manual check-out",
                $"Trainee=\"{trainee.UserName}\", TrainingId={trainingId}, Training=\"{trainingName}\""
            );

            return Ok(new
            {
                firstName = trainee.FirstName,
                lastName = trainee.LastName,
                isLate = trainingRecord.IsLate,
                removed = true
            });
        }
    }
}