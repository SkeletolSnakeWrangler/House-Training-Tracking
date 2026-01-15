using house_training_tracking.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using house_training_tracking.Data;

namespace house_training_tracking.Controllers
{
    [ApiController]
    public class TraineesController : ControllerBase
    {
        private readonly TrainingDbContext _context;

        public TraineesController(TrainingDbContext context)
        {
            _context = context;
        }

        [HttpGet("api/trainees")]
        public IActionResult GetTrainees()
        {
            List<Trainee> trainees = new();
            return Ok();
        }

        [HttpGet("api/trainees/{id}")]
        public IActionResult GetTrainee(int id)
        {
            return Ok();
        }

        [HttpPost("api/trainees/add")]
        public IActionResult AddTrainee([FromForm] string username, [FromForm] string password)
        {
            var response = new
            {
                message = "Added a Trainee successfully",
                timestamp = DateTime.UtcNow
            };

            return StatusCode(StatusCodes.Status201Created, response);
        }

        // [HttpPut("api/trainees/update/{id}")]
        //
        // [HttpDelete("api/trainees/delete/{id}")]

        [HttpGet("api/admin/trainees")]
        public IActionResult GetAllTrainees()
        {
            var dbTrainees = _context.Trainees
                .OrderBy(t => t.UserName)
                .ToList();  // <-- materialize first (runs SQL here)

            var trainees = dbTrainees.Select(t => new
            {
                Id = t.Id,
                FirstName = t.UserName.Contains('.') ? t.UserName.Split('.')[0] : t.UserName,
                LastName = t.UserName.Contains('.') ? t.UserName.Split('.')[1] : "",
                Email = t.Email
            }).ToList();  // <-- this happens in C# memory (safe!)

            return Ok(trainees);
        }
    }

}