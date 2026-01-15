using house_training_tracking.Models;
using house_training_tracking.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace house_training_tracking.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EmployeeTrainingController : ControllerBase
    {
        private readonly TrainingDbContext _context;

        public EmployeeTrainingController(TrainingDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<TraineeTraining>>> GetAll()
        {
            return await _context.TraineeTraining.ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<TraineeTraining>> Add(TraineeTraining training)
        {
            _context.TraineeTraining.Add(training);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetAll), new { id = training.Id }, training);
        }
    }
}

