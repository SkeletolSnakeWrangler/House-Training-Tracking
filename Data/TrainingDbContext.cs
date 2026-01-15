using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using house_training_tracking.Models;

namespace house_training_tracking.Data;

public partial class TrainingDbContext : DbContext
{
    public TrainingDbContext()
    {
    }

    public TrainingDbContext(DbContextOptions<TrainingDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AdminSetting> AdminSettings { get; set; }

    public virtual DbSet<Trainee> Trainees { get; set; }

    public virtual DbSet<TraineeTraining> TraineeTraining { get; set; }

    public virtual DbSet<Training> Trainings { get; set; }

    public DbSet<AuditLog> AuditLogs { get; set; } = default!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.HasIndex(a => a.TimeStamp);
            e.HasIndex(a => a.UserType);
            e.Property(a => a.TimeStamp).HasConversion(
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc),
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });
    }
}
