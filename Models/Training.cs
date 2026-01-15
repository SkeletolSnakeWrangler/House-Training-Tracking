using System;
using System.Collections.Generic;

namespace house_training_tracking.Models;

public class Training
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string Description { get; set; } = null!;

    public DateTime StartDateTime { get; set; }

    public DateTime EndDateTime { get; set; }

    public string? Location { get; set; }

    public int? MaxCapacity { get; set; }

    public virtual ICollection<TraineeTraining> TraineeTrainings { get; set; } = new List<TraineeTraining>();
}
