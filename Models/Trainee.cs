using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace house_training_tracking.Models;

public class Trainee
{
    [Key]
    public int Id { get; set; }

    public string UserName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public bool IsEnrolled { get; set; }

    public string? JobTitle { get; set; }

    public string? Party { get; set; }

    public virtual ICollection<TraineeTraining> TraineeTrainings { get; set; } = new List<TraineeTraining>();

    [NotMapped]
    public string FirstName
    {
        get
        {
            if (!string.IsNullOrEmpty(UserName) && UserName.Contains('.'))
            {
                return UserName.Split('.')[0];
            }
            return string.Empty;
        }
    }

    [NotMapped]
    public string LastName
    {
        get
        {
            if (!string.IsNullOrEmpty(UserName) && UserName.Contains('.'))
            {
                return UserName.Split('.')[1];
            }
            return string.Empty;
        }
    }
}
