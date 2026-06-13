using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class ExerciseLog
{
    public long Id { get; set; }

    public long GymId { get; set; }

    public long TraineeId { get; set; }

    public long WorkoutExerciseId { get; set; }

    public int? ActualSets { get; set; }

    public int? ActualReps { get; set; }

    public decimal? ActualWeight { get; set; }

    public bool Completed { get; set; }

    public DateTime LoggedAt { get; set; }

    public virtual Gym Gym { get; set; } = null!;

    public virtual Trainee Trainee { get; set; } = null!;

    public virtual WorkoutExercise WorkoutExercise { get; set; } = null!;
}

