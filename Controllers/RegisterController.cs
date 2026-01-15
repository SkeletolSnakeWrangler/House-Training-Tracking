using house_training_tracking.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;
using Microsoft.EntityFrameworkCore;
using house_training_tracking.Data;

namespace house_training_tracking.Controllers
{
    [ApiController]
    public class RegisterController : ControllerBase
    {
        private readonly TrainingDbContext _context;

        public RegisterController(TrainingDbContext context)
        {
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

        [HttpPost("api/register")]
        public IActionResult Register([FromForm] IEnumerable<string> options)
        {
            var userEmail = HttpContext.Session.GetString("user_email");

            if (string.IsNullOrEmpty(userEmail))
                return Unauthorized("No user logged in.");

            var trainee = _context.Trainees.FirstOrDefault(t => t.Email.ToLower().Trim() == userEmail.ToLower().Trim());
            if (trainee == null)
                return NotFound("Trainee not found.");

            var selectedIds = options?.Select(idStr => int.TryParse(idStr, out var id) ? id : (int?)null)
                                     .Where(id => id.HasValue)
                                     .Select(id => id.Value)
                                     .ToList() ?? new List<int>();

            var trainingEntities = _context.Trainings
                .Where(t => selectedIds.Contains(t.Id))
                .ToList();

            bool wasFirstEnrollment = !trainee.IsEnrolled;

            if (!trainee.IsEnrolled)
            {
                var isOther = trainee.JobTitle == "Other";
                var isStrict = trainee.JobTitle == "LA" || trainee.JobTitle == "LSC Fellow";

                if (isOther)
                {
                    if (selectedIds.Count < 1)
                    {
                        return BadRequest("Please select at least 1 training.");
                    }
                }
                else if (isStrict)
                {
                    if (selectedIds.Count < 1)
                    {
                        return BadRequest("Please select at minimum 3 additional trainings, and a time for the mandatory training.");
                    }

                    var optionalCount = trainingEntities
                        .Count(t => !t.Name.Contains("MANDATORY"));

                    if (optionalCount < 3)
                    {
                        return BadRequest("Please select a minimum of three additional trainings.");
                    }

                    if (trainingEntities.Count != selectedIds.Count)
                    {
                        return BadRequest("Some selected trainings were not found in the database.");
                    }

                    var mandatoryTrainings = _context.Trainings
                        .Where(t => t.Name.Contains("MANDATORY"))
                        .AsEnumerable()
                        .GroupBy(t => t.Name.Split("|")[0].Trim())
                        .Select(g => g.Key)
                        .ToList();

                    var selectedMandatory = trainingEntities
                        .Where(t => t.Name.Contains("MANDATORY"))
                        .Select(t => t.Name.Split("|")[0].Trim())
                        .Distinct()
                        .ToList();

                    if (selectedMandatory.Count < mandatoryTrainings.Count)
                    {
                        return BadRequest("You must select a date/time for each mandatory training.");
                    }
                }
                else
                {
                    if (selectedIds.Count < 1)
                    {
                        return BadRequest("Please select at least 1 training to continue.");
                    }
                }

                trainee.IsEnrolled = true;
            }

            var existingEnrollments = _context.TraineeTraining
                .Where(tt => tt.TraineeId == trainee.Id)
                .Select(tt => tt.TrainingId)
                .ToHashSet();

            var newTrainings = trainingEntities
                .Where(t => !existingEnrollments.Contains(t.Id))
                .ToList();

            if (newTrainings.Count == 0)
                return BadRequest("You are already enrolled in all selected trainings.");

            var traineeTrainings = newTrainings.Select(t => new TraineeTraining
            {
                TraineeId = trainee.Id,
                TrainingId = t.Id,
                EnrollmentDate = DateTime.UtcNow,
                IsCompleted = false
            }).ToList();

            foreach (var training in newTrainings)
            {
                var currentCount = _context.TraineeTraining.Count(tt => tt.TrainingId == training.Id);
                if (training.MaxCapacity.HasValue && currentCount >= training.MaxCapacity.Value)
                {
                    return BadRequest($"Training '{training.Name}' is full.");
                }
            }

            try
            {
                _context.TraineeTraining.AddRange(traineeTrainings);
                _context.SaveChanges();

                var trainingNames = string.Join(", ", newTrainings.Select(t => t.Name));
                LogAudit(
                    trainee.UserName,
                    "Trainee",
                    wasFirstEnrollment ? "Initial registration" : "Added trainings",
                    $"TraineeId={trainee.Id}, TrainingCount={newTrainings.Count}, Trainings=[{trainingNames}]"
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegisterController] Save failed: {ex.Message}");
                return StatusCode(500, "Failed to save training data. Please try again.");
            }

            var jsonTrainings = JsonConvert.SerializeObject(newTrainings.Select(t => t.Name));
            HttpContext.Session.SetString("selected_trainings", jsonTrainings);

            return Redirect("/confirmation/index.html");
        }

        [HttpPost("api/admin/register-for-trainee/{traineeId}")]
        public IActionResult RegisterForTrainee(int traineeId, [FromForm] IFormCollection form)
        {
            var selectedTrainingIds = form["options"]
                .Select(idStr => int.TryParse(idStr, out var id) ? id : (int?)null)
                .Where(id => id.HasValue)
                .Select(id => id.Value)
                .ToList();

            var trainee = _context.Trainees.FirstOrDefault(t => t.Id == traineeId);
            if (trainee == null)
                return NotFound("Trainee not found.");

            var trainingEntities = _context.Trainings
                .Where(t => selectedTrainingIds.Contains(t.Id))
                .ToList();

            bool wasFirstEnrollment = !trainee.IsEnrolled;

            if (!trainee.IsEnrolled)
            {
                var requiresStrictValidation = trainee.JobTitle == "LA" || trainee.JobTitle == "LSC Fellow";

                if (requiresStrictValidation)
                {
                    if (selectedTrainingIds.Count == 0)
                    {
                        return BadRequest("Please select at minimum 3 additional trainings, and a time for the mandatory training.");
                    }

                    var optionalCount = trainingEntities
                        .Count(t => !t.Name.Contains("MANDATORY"));

                    if (optionalCount < 3)
                    {
                        return BadRequest("Please select at least three additional trainings.");
                    }

                    if (trainingEntities.Count != selectedTrainingIds.Count)
                    {
                        return BadRequest("Some selected trainings were not found in the database.");
                    }

                    var mandatoryTrainings = _context.Trainings
                        .Where(t => t.Name.Contains("MANDATORY"))
                        .AsEnumerable()
                        .GroupBy(t => t.Name.Split("|")[0].Trim())
                        .Select(g => g.Key)
                        .ToList();

                    var selectedMandatory = trainingEntities
                        .Where(t => t.Name.Contains("MANDATORY"))
                        .Select(t => t.Name.Split("|")[0].Trim())
                        .Distinct()
                        .ToList();

                    if (selectedMandatory.Count < mandatoryTrainings.Count)
                    {
                        return BadRequest("You must select a date/time for each mandatory training.");
                    }
                }

                trainee.IsEnrolled = true;
            }

            var existingEnrollments = _context.TraineeTraining
                .Where(tt => tt.TraineeId == trainee.Id)
                .Select(tt => tt.TrainingId)
                .ToHashSet();

            var newTrainings = trainingEntities
                .Where(t => !existingEnrollments.Contains(t.Id))
                .ToList();

            if (newTrainings.Count == 0)
                return BadRequest("You are already enrolled in all selected trainings.");

            var traineeTrainings = newTrainings.Select(t => new TraineeTraining
            {
                TraineeId = trainee.Id,
                TrainingId = t.Id,
                EnrollmentDate = DateTime.UtcNow,
                IsCompleted = false
            }).ToList();

            try
            {
                _context.TraineeTraining.AddRange(traineeTrainings);
                _context.SaveChanges();

                var adminUser = HttpContext.Session.GetString("user_email") ?? "admin";
                var trainingNames = string.Join(", ", newTrainings.Select(t => t.Name));
                LogAudit(
                    adminUser,
                    "Admin",
                    wasFirstEnrollment ? "Registered trainee (initial)" : "Added trainings for trainee",
                    $"Trainee=\"{trainee.UserName}\", TraineeId={trainee.Id}, TrainingCount={newTrainings.Count}, Trainings=[{trainingNames}]"
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RegisterController] Save failed: {ex.Message}");
                return StatusCode(500, "Failed to save training data. Please try again.");
            }

            return Ok("Trainings successfully registered for trainee.");
        }

        [HttpGet("api/summary/trainings")]
        public IActionResult GetSelectedTrainings()
        {
            var trainingsJson = HttpContext.Session.GetString("selected_trainings");
            if (string.IsNullOrEmpty(trainingsJson))
                return Ok(new List<string>());

            var trainings = JsonConvert.DeserializeObject<IEnumerable<string>>(trainingsJson);
            return Ok(trainings);
        }

        [HttpGet("api/register/signup")]
        public IActionResult GetAllTrainings()
        {
            var trainings = _context.Trainings
                .OrderBy(t => t.StartDateTime)
                .Select(t => new
                {
                    id = t.Id,
                    name = t.Name,
                    description = t.Description,
                    start = t.StartDateTime,
                    end = t.EndDateTime,
                    location = t.Location,
                    maxCapacity = t.MaxCapacity,
                    currentCount = _context.TraineeTraining.Count(tt => tt.TrainingId == t.Id)
                })
                .ToList();

            return Ok(trainings);
        }

        [HttpGet("api/register/get-enrolled-trainings")]
        public IActionResult GetEnrolledTrainings()
        {
            var userEmail = HttpContext.Session.GetString("user_email");

            if (string.IsNullOrEmpty(userEmail))
                return Unauthorized("User not logged in.");

            var trainee = _context.Trainees.FirstOrDefault(t => t.Email.ToLower().Trim() == userEmail.ToLower().Trim());
            if (trainee == null)
                return NotFound("Trainee not found.");

            var enrolled = _context.TraineeTraining
                .Include(tt => tt.Training)
                .Where(tt => tt.TraineeId == trainee.Id)
                .Select(tt => new
                {
                    id = tt.Training.Id,
                    name = tt.Training.Name,
                    description = tt.Training.Description,
                    start = tt.Training.StartDateTime,
                    end = tt.Training.EndDateTime
                })
                .ToList();

            return Ok(enrolled);
        }

        [HttpGet("register/get-enrolled-trainings/{traineeId}")]
        public IActionResult GetEnrolledTrainingsForAdmin(int traineeId)
        {
            var trainee = _context.Trainees.FirstOrDefault(t => t.Id == traineeId);
            if (trainee == null)
                return NotFound("Trainee not found.");

            var enrolled = _context.TraineeTraining
                .Include(tt => tt.Training)
                .Where(tt => tt.TraineeId == traineeId)
                .Select(tt => new
                {
                    id = tt.Training.Id,
                    name = tt.Training.Name,
                    description = tt.Training.Description,
                    start = tt.Training.StartDateTime,
                    end = tt.Training.EndDateTime
                })
                .ToList();

            return Ok(enrolled);
        }
    }
}