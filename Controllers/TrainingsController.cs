// Add these endpoints to your existing TrainingsController or create a new one

/// <summary>
/// Get all trainings for a specific year
/// Filters trainings where the start date is within the specified year
/// </summary>
[HttpGet("year/{year}")]
public IActionResult GetTrainingsByYear(int year)
{
    try
    {
        var startOfYear = new DateTime(year, 1, 1);
        var endOfYear = new DateTime(year, 12, 31, 23, 59, 59);

        var trainings = _context.Trainings
            .Where(t => t.StartDateTime >= startOfYear && t.StartDateTime <= endOfYear)
            .OrderBy(t => t.StartDateTime)
            .Select(t => new
            {
                t.Id,
                t.Name,
                t.Description,
                t.StartDateTime,
                t.EndDateTime,
                t.Location
            })
            .ToList();

        return Ok(trainings);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error fetching trainings for year {year}: {ex.Message}");
        return StatusCode(500, "Failed to load trainings");
    }
}

/// <summary>
/// Alternative: Get all trainings and let the frontend filter
/// This is useful if you want more flexibility on the client side
/// </summary>
[HttpGet("all")]
public IActionResult GetAllTrainings()
{
    try
    {
        var trainings = _context.Trainings
            .OrderBy(t => t.StartDateTime)
            .Select(t => new
            {
                t.Id,
                t.Name,
                t.Description,
                t.StartDateTime,
                t.EndDateTime,
                t.Location
            })
            .ToList();

        return Ok(trainings);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error fetching all trainings: {ex.Message}");
        return StatusCode(500, "Failed to load trainings");
    }
}