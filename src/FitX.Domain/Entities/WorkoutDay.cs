using System;
using System.Collections.Generic;

namespace FitX.Domain.Entities;

public partial class WorkoutDay
{
    public long Id { get; set; }

    public long WorkoutPlanId { get; set; }

    public string DayName { get; set; } = null!;

    public int SortOrder { get; set; }

    public virtual ICollection<WorkoutExercise> WorkoutExercises { get; set; } = new List<WorkoutExercise>();

    public virtual WorkoutPlan WorkoutPlan { get; set; } = null!;
}

