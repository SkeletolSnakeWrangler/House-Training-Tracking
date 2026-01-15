using System;
using System.Collections.Generic;

namespace house_training_tracking.Models;

public class TraineeTraining
{
    public int Id { get; set; }

    public int TraineeId { get; set; }

    public int TrainingId { get; set; }

    public DateTime EnrollmentDate { get; set; }

    public DateTime? CompletionDate { get; set; }

    public bool IsCompleted { get; set; }

    public bool? IsLate { get; set; }

    public virtual Trainee Trainee { get; set; } = null!;

    public virtual Training Training { get; set; } = null!;
}
