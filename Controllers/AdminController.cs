using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using Microsoft.EntityFrameworkCore;
using house_training_tracking.Data;
using house_training_tracking.Models;
using house_training_tracking.DTOs;
using house_training_tracking.RequestObjects;
using Microsoft.Extensions.Configuration;
using MimeKit;
using MailKit.Net.Smtp;
using System.Text;
using house_training_tracking.Services;
using System.CodeDom.Compiler;



namespace house_training_tracking.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        // FIXED: Now pulls from session instead of Identity (which is null in session-based auth)
        private string CurrentUser() => HttpContext.Session.GetString("user_email") ?? "admin";

        private readonly TrainingDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly EmailService _emailService;

        public AdminController(TrainingDbContext context, IConfiguration configuration, EmailService emailService)
        {
            _context = context;
            _configuration = configuration;
            _emailService = emailService;
        }

        [HttpGet("get-enrolled-trainings/{traineeId}")]
        public IActionResult GetEnrolledTrainingsById(int traineeId)
        {
            var trainee = _context.Trainees.FirstOrDefault(t => t.Id == traineeId);
            if (trainee == null)
            {
                return NotFound("Trainee not found");
            }

            if (!trainee.IsEnrolled)
            {
                return Ok(new List<object>());
            }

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
                    tt.Training.Location,
                    tt.IsCompleted,
                    tt.IsLate
                })
                .ToList();

            return Ok(trainings);
        }


        [HttpPost("remove-training")]
        public IActionResult RemoveTraining([FromBody] TrainingRemoveRequest request)
        {
            var trainee = _context.Trainees.FirstOrDefault(t => t.Id == request.TraineeId);
            if (trainee == null)
                return NotFound("Trainee not found");

            var trainingToRemove = _context.Trainings.FirstOrDefault(t => t.Id == request.TrainingId);
            if (trainingToRemove == null)
                return NotFound("Training not found");

            var record = _context.TraineeTraining
                .FirstOrDefault(tt => tt.TraineeId == request.TraineeId && tt.TrainingId == request.TrainingId);

            if (record == null)
                return NotFound("Training enrollment not found");

            _context.TraineeTraining.Remove(record);
            _context.SaveChanges();

            // Log The Action into the Audit
            _context.AuditLogs.Add(new AuditLog
            {
                User = CurrentUser(),
                UserType = "Admin",
                Action = "Removed training",
                Details = $"TraineeId={request.TraineeId}, TrainingId={request.TrainingId}",
                TimeStamp = DateTime.UtcNow
            });
            _context.SaveChanges();

            return Ok("Training removed");
        }


        [HttpGet("get-unenrolled-trainees")]
        public IActionResult GetUnenrolledTrainees()
        {
            var unenrolled = _context.Trainees
                .Where(t => !t.IsEnrolled)
                .OrderBy(t => t.UserName)
                .Select(t => new
                {
                    t.Id,
                    t.UserName,
                    t.Email
                })
                .ToList();

            return Ok(unenrolled);
        }

        [HttpGet("enrolled-trainees")]
        public IActionResult GetEnrolledTrainees()
        {
            var enrolledTrainees = _context.Trainees
                .Where(t => t.IsEnrolled)
                .OrderBy(t => t.UserName)
                .Select(t => new
                {
                    t.Id,
                    t.UserName,
                    t.Email
                })
                .ToList();

            return Ok(enrolledTrainees);
        }

        // Get all trainings
        [HttpGet("trainings")]
        public IActionResult GetTrainings()
        {
            var trainings = _context.Trainings.ToList();
            return Ok(trainings);
        }

        // Add training
        [HttpPost("trainings")]
        public IActionResult AddTraining([FromBody] Training t)
        {
            _context.Trainings.Add(t);
            _context.SaveChanges();

            // Log the Action for Audit
            _context.AuditLogs.Add(new AuditLog
            {
                User = CurrentUser(),
                UserType = "Admin",
                Action = "Created training",
                Details = $"TrainingId={t.Id}, Name=\"{t.Name}\"",
                TimeStamp = DateTime.UtcNow
            });
            _context.SaveChanges();

            return Ok(t);
        }

        [HttpPut("trainings/{id}")]
        public IActionResult EditTraining(int id, [FromBody] Training t)
        {
            var existing = _context.Trainings
                .Include(tr => tr.TraineeTrainings.OrderByDescending(tt => tt.EnrollmentDate))
                .FirstOrDefault(tr => tr.Id == id);
            if (existing == null) return NotFound();

            // Update fields
            existing.Name = t.Name;
            existing.Description = t.Description;
            existing.StartDateTime = t.StartDateTime;
            existing.EndDateTime = t.EndDateTime;
            existing.Location = t.Location;

            // Only handle max capacity changes if it actually changed
            if (existing.MaxCapacity != t.MaxCapacity)
            {
                existing.MaxCapacity = t.MaxCapacity;

                if (t.MaxCapacity.HasValue)
                {
                    var capacity = t.MaxCapacity.Value;
                    var enrolledCount = existing.TraineeTrainings.Count;

                    if (enrolledCount > capacity)
                    {
                        var excess = enrolledCount - capacity;
                        var toRemove = existing.TraineeTrainings
                            .OrderByDescending(tt => tt.EnrollmentDate)
                            .Take(excess)
                            .ToList();

                        _context.TraineeTraining.RemoveRange(toRemove);

                        if (toRemove.Count > 0)
                        {
                            _context.AuditLogs.Add(new AuditLog
                            {
                                User = CurrentUser(),
                                UserType = "Admin",
                                Action = "Trimmed enrollment",
                                Details = $"TrainingId={existing.Id}, RemovedCount={toRemove.Count}",
                                TimeStamp = DateTime.UtcNow
                            });
                            _context.SaveChanges();
                        }
                    }
                }
            }

            _context.SaveChanges();

            // Log the Action for Audit
            var trimmed = (existing.MaxCapacity.HasValue && t.MaxCapacity.HasValue && existing.MaxCapacity != t.MaxCapacity)
                ? $" (capacity set to {t.MaxCapacity})"
                : string.Empty;

            _context.AuditLogs.Add(new AuditLog
            {
                User = CurrentUser(),
                UserType = "Admin",
                Action = "Edited training",
                Details = $"TrainingId={existing.Id}, Name=\"{existing.Name}\"{trimmed}",
                TimeStamp = DateTime.UtcNow
            });
            _context.SaveChanges();

            return Ok();
        }

        // Delete training
        [HttpDelete("trainings/{id}")]
        public IActionResult DeleteTraining(int id)
        {
            var t = _context.Trainings.Find(id);
            if (t == null) return NotFound();

            _context.Trainings.Remove(t);
            _context.SaveChanges();

            // Log the Action for Audit
            _context.AuditLogs.Add(new AuditLog
            {
                User = CurrentUser(),
                UserType = "Admin",
                Action = "Deleted training",
                Details = $"TrainingId={id}, Name=\"{t.Name}\"",
                TimeStamp = DateTime.UtcNow
            });
            _context.SaveChanges();

            return Ok();
        }

        [HttpGet("mandatory-training-types")]
        public IActionResult GetMandatoryTrainingTypes()
        {
            var mandatoryTypes = _context.Trainings
                .Where(t => t.Name.Contains("MANDATORY"))
                .AsEnumerable()
                .Select(t => t.Name.Split("|")[0].Trim())
                .Distinct()
                .ToList();

            return Ok(mandatoryTypes);
        }

        [HttpPost("add-trainee")]
        public IActionResult AddTrainee([FromBody] Trainee newTrainee)
        {
            if (string.IsNullOrWhiteSpace(newTrainee.UserName) || string.IsNullOrWhiteSpace(newTrainee.Email))
            {
                return BadRequest("Username and Email are required.");
            }

            newTrainee.IsEnrolled = false;
            _context.Trainees.Add(newTrainee);
            _context.SaveChanges();

            // Log the Action for Audit
            _context.AuditLogs.Add(new AuditLog
            {
                User = CurrentUser(),
                UserType = "Admin",
                Action = "Created trainee",
                Details = $"TraineeId={newTrainee.Id}, UserName=\"{newTrainee.UserName}\"",
                TimeStamp = DateTime.UtcNow
            });
            _context.SaveChanges();

            return Ok(newTrainee);
        }

        [HttpDelete("delete-trainee/{id}")]
        public IActionResult DeleteTrainee(int id)
        {
            var trainee = _context.Trainees
                .Include(t => t.TraineeTrainings)
                .FirstOrDefault(t => t.Id == id);

            if (trainee == null)
                return NotFound("Trainee not found");

            _context.TraineeTraining.RemoveRange(trainee.TraineeTrainings);
            _context.Trainees.Remove(trainee);
            _context.SaveChanges();

            // Log the Action for Audit
            _context.AuditLogs.Add(new AuditLog
            {
                User = CurrentUser(),
                UserType = "Admin",
                Action = "Deleted trainee",
                Details = $"TraineeId={trainee.Id}, UserName=\"{trainee.UserName}\", RemovedTrainings={trainee.TraineeTrainings?.Count ?? 0}",
                TimeStamp = DateTime.UtcNow
            });
            _context.SaveChanges();

            return Ok($"Trainee {trainee.UserName} deleted successfully.");
        }

        [HttpGet("export-training/{trainingId}")]
        public IActionResult ExportTrainingCsv(int trainingId)
        {
            var training = _context.Trainings.FirstOrDefault(t => t.Id == trainingId);
            if (training == null)
                return NotFound("Training not found.");

            var trainees = _context.TraineeTraining
                .Where(tt => tt.TrainingId == trainingId)
                .Include(tt => tt.Trainee)
                .Select(tt => new
                {
                    tt.Trainee.UserName,
                    tt.Trainee.Email,
                    tt.Trainee.JobTitle,
                    tt.Trainee.Party,
                    tt.IsCompleted,
                    tt.IsLate
                })
                .ToList();

            var csv = new StringBuilder();
            csv.AppendLine($"Training Report for: {training.Name}");
            csv.AppendLine($"Description: {training.Description}");
            csv.AppendLine($"Start: {training.StartDateTime}, End: {training.EndDateTime}\n");
            csv.AppendLine("Username,Email,JobTitle,Party,CheckedIn,LateCheckIn");

            foreach (var t in trainees)
            {
                var isLateUserReadable = "No";
                if (t.IsLate.HasValue && t.IsLate.Value)
                {
                    isLateUserReadable = "Yes";
                }
                csv.AppendLine($"{t.UserName},{t.Email},{t.JobTitle},{t.Party},{(t.IsCompleted ? "Yes" : "No")},{isLateUserReadable}");
            }

            // Log the action for audit
            _context.AuditLogs.Add(new AuditLog
            {
                User = CurrentUser(),
                UserType = "Admin",
                Action = "Exported training CSV",
                Details = $"TrainingId={training.Id}, Name=\"{training.Name}\", Count={trainees.Count}",
                TimeStamp = DateTime.UtcNow
            });
            _context.SaveChanges();

            return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"{training.Name}_Report.csv");
        }

        [HttpPost("change-mandatory-training")]
        public IActionResult ChangeMandatoryTraining([FromBody] MandatoryTrainingChangeRequest request)
        {
            var traineeTraining = _context.TraineeTraining
                .Include(tt => tt.Training)
                .FirstOrDefault(tt => tt.TraineeId == request.TraineeId && tt.Training.Name.Contains(request.BaseMandatoryName));

            if (traineeTraining == null)
                return NotFound("Mandatory training record not found.");

            // Find new training by base name match + specific session ID
            var newTraining = _context.Trainings
                .FirstOrDefault(t => t.Id == request.NewTrainingId && t.Name.Contains(request.BaseMandatoryName));

            if (newTraining == null)
                return NotFound("Selected new mandatory training session not found.");

            traineeTraining.TrainingId = newTraining.Id;
            _context.SaveChanges();

            // Log the Action for Audit
            _context.AuditLogs.Add(new AuditLog
            {
                User = CurrentUser(),
                UserType = "Admin",
                Action = "Changed mandatory session",
                Details = $"TraineeId={request.TraineeId}, Base=\"{request.BaseMandatoryName}\", NewTrainingId={request.NewTrainingId}",
                TimeStamp = DateTime.UtcNow
            });
            _context.SaveChanges();

            return Ok("Mandatory training session changed successfully.");
        }

        [HttpGet("filter-trainees")]
        public IActionResult FilterTrainees([FromQuery] string? party, [FromQuery] string? jobTitle, bool? isEnrolled)
        {
            var query = _context.Trainees.AsQueryable(); // Removed forced !IsEnrolled

            if (isEnrolled.HasValue)
                query = query.Where(t => t.IsEnrolled == isEnrolled.Value); // Apply filter conditionally

            if (!string.IsNullOrEmpty(party))
                query = query.Where(t => t.Party == party);

            if (!string.IsNullOrEmpty(jobTitle))
                query = query.Where(t => t.JobTitle == jobTitle);

            var result = query
                .OrderBy(t => t.UserName)
                .Select(t => new
                {
                    t.Id,
                    t.UserName,
                    t.Email,
                    t.IsEnrolled,
                    t.JobTitle,
                    t.Party
                })
                .ToList();

            return Ok(result);
        }

        [HttpGet("job-titles")]
        public IActionResult GetDistinctJobTitles()
        {
            var jobTitles = _context.Trainees
                .Where(t => !string.IsNullOrEmpty(t.JobTitle))
                .Select(t => t.JobTitle)
                .Distinct()
                .OrderBy(title => title)
                .ToList();

            return Ok(jobTitles);
        }


        [HttpGet("enrolled-emails/{trainingId}")]
        public IActionResult GetEnrolledEmailsForTraining(int trainingId)
        {
            var emails = _context.TraineeTraining
                .Where(tt => tt.TrainingId == trainingId)
                .Include(tt => tt.Trainee)
                .Select(tt => tt.Trainee.Email)
                .Distinct()
                .ToList();

            return Ok(emails);
        }

        [HttpPost("send-reminder-email")]
        public async Task<IActionResult> SendReminderEmail([FromBody] EmailRequest request)
        {
            var success = await _emailService.SendEmail(request);
            if (!success)
                return StatusCode(500, "Failed to send emails");

            // Log the Action for Audit
            _context.AuditLogs.Add(new AuditLog
            {
                User = CurrentUser(),
                UserType = "Admin",
                Action = "Sent reminder email",
                Details = $"Subject=\"{request.Subject}\", Recipients={string.Join(";", request.Recipients ?? new List<string>())}",
                TimeStamp = DateTime.UtcNow
            });
            _context.SaveChanges();

            return Ok("Emails sent!");
        }

        [HttpGet("GetCheckoutEnabled")]
        public IActionResult GetCheckoutEnabled()
        {
            var setting = _context.AdminSettings.FirstOrDefault(s => s.Key == "EnableCheckout");
            bool enabled = setting != null && setting.Value == "true";
            return Ok(new { enabled });
        }

        [HttpPost("SetCheckoutEnabled")]
        public IActionResult SetCheckoutEnabled([FromBody] CheckoutSettingDto payload)
        {
            var enabled = payload.Enabled;

            var setting = _context.AdminSettings.FirstOrDefault(s => s.Key == "EnableCheckout");

            if (setting == null)
            {
                _context.AdminSettings.Add(new AdminSetting { Key = "EnableCheckout", Value = enabled.ToString().ToLower() });
            }
            else
            {
                setting.Value = enabled.ToString().ToLower();
            }

            _context.SaveChanges();

            // Log the Action for Audit
            _context.AuditLogs.Add(new AuditLog
            {
                User = CurrentUser(),
                UserType = "Admin",
                Action = "Set checkout enabled",
                Details = $"Enabled={enabled.ToString().ToLower()}",
                TimeStamp = DateTime.UtcNow
            });
            _context.SaveChanges();

            return Ok();
        }

        [HttpGet("editable-trainees")]
        public IActionResult GetEditableTrainees([FromQuery] string? party, [FromQuery] string? jobTitle, [FromQuery] int? isEnrolled, [FromQuery] string? search)
        {
            var query = _context.Trainees.AsQueryable();

            if (!string.IsNullOrEmpty(party))
                query = query.Where(t => t.Party == party);

            if (!string.IsNullOrEmpty(jobTitle))
                query = query.Where(t => t.JobTitle == jobTitle);

            if (isEnrolled.HasValue)
                query = query.Where(t => t.IsEnrolled == (isEnrolled == 1));

            if (!string.IsNullOrEmpty(search))
                query = query.Where(t =>
                    t.UserName.Contains(search) ||
                    t.Email.Contains(search));

            var result = query
                .OrderBy(t => t.UserName)
                .ToList();

            return Ok(result);
        }

        [HttpPost("update-trainee")]
        public IActionResult UpdateTrainee([FromBody] UpdateTraineeRequest updated)
        {
            var original = _context.Trainees.FirstOrDefault(t => t.Id == updated.OriginalId);
            if (original == null)
                return NotFound("Trainee not found");

            // If ID didn't change, just update fields
            if (updated.OriginalId == updated.NewId)
            {
                original.UserName = updated.UserName;
                original.Email = updated.Email;
                original.JobTitle = updated.JobTitle;
                original.Party = updated.Party;
                original.IsEnrolled = updated.IsEnrolled;
                _context.SaveChanges();

                // Log the Action for Audit
                _context.AuditLogs.Add(new AuditLog
                {
                    User = CurrentUser(),
                    UserType = "Admin",
                    Action = "Updated trainee",
                    Details = $"TraineeId={original.Id}, UserName=\"{original.UserName}\"",
                    TimeStamp = DateTime.UtcNow
                });
                _context.SaveChanges();

                return Ok("Trainee updated");
            }

            // ID changed — create new, update related, delete old
            var newTrainee = new Trainee
            {
                Id = updated.NewId,
                UserName = updated.UserName,
                Email = updated.Email,
                JobTitle = updated.JobTitle,
                Party = updated.Party,
                IsEnrolled = updated.IsEnrolled
            };

            _context.Trainees.Add(newTrainee);

            var relatedTrainings = _context.TraineeTraining
                .Where(tt => tt.TraineeId == updated.OriginalId)
                .ToList();

            foreach (var tt in relatedTrainings)
            {
                tt.TraineeId = updated.NewId;
            }

            _context.Trainees.Remove(original);
            _context.SaveChanges();

            // Log the Action for Audit
            _context.AuditLogs.Add(new AuditLog
            {
                User = CurrentUser(),
                UserType = "Admin",
                Action = "Changed trainee ID",
                Details = $"OldId={updated.OriginalId}, NewId={updated.NewId}, UserName=\"{updated.UserName}\"",
                TimeStamp = DateTime.UtcNow
            });
            _context.SaveChanges();

            return Ok("Trainee ID changed and updated");
        }
    }
}