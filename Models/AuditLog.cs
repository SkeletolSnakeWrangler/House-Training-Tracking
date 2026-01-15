using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace house_training_tracking.Models
{
    public class AuditLog
    {
        [Key]
        public int ID { get; set; }

        [Required, MaxLength(200)]
        public string User { get; set; } = default!;

        // "Trainee" | "Admin"
        [Required, MaxLength(32)]
        public string UserType { get; set; } = default!;

        [Required, MaxLength(200)]
        public string Action { get; set; } = default!;

        [MaxLength(4000)]
        public string? Details { get; set; }

        // store UTC
        public DateTime TimeStamp { get; set; } = DateTime.UtcNow;
    }
}
