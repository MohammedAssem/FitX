namespace FitX.Domain.Entities;

/// <summary>
/// Trainee's actual log for a single set of a workout exercise.
/// One row per (WorkoutExerciseId, TraineeId, LoggedAt-session, SetNumber).
/// The latest <c>LoggedAt</c> per (TraineeId, WorkoutExerciseId, SetNumber) is
/// shown to the trainee as "previous weight" on the next session.
/// </summary>
public partial class WorkoutExerciseSetLog
{
    public long Id { get; set; }
    public long GymId { get; set; }
    public long TraineeId { get; set; }
    public long WorkoutExerciseId { get; set; }
    public int SetNumber { get; set; }
    public int? ActualReps { get; set; }
    public decimal? ActualWeight { get; set; }
    public bool Completed { get; set; }
    public DateTime LoggedAt { get; set; }

    public virtual WorkoutExercise WorkoutExercise { get; set; } = null!;
    public virtual Trainee Trainee { get; set; } = null!;
    public virtual Gym Gym { get; set; } = null!;
}
