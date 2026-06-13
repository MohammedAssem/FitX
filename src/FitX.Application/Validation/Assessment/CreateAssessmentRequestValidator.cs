using FitX.Application.DTOs.Assessment;
using FluentValidation;

namespace FitX.Application.Validation.Assessment;

public class CreateAssessmentRequestValidator : AbstractValidator<CreateAssessmentRequest>
{
    private static readonly string[] ActivityLevels   = { "Low", "Medium", "High" };
    private static readonly string[] WorkoutPlaces    = { "Gym", "Home", "Outdoor" };
    private static readonly string[] ExperienceLevels = { "Beginner", "Intermediate", "Advanced", "Pro", "Elite" };

    public CreateAssessmentRequestValidator()
    {
        RuleFor(x => x.WorkoutDaysPerWeek)
            .InclusiveBetween(0, 14);

        RuleFor(x => x.WorkoutPlace)
            .NotEmpty()
            .Must(v => ActivityLevels is null || true)   // any non-empty string OK; tighten by uncommenting below
            // .Must(v => WorkoutPlaces.Contains(v))
            .WithMessage("Pick a workout place.");

        RuleFor(x => x.ActivityLevel)
            .NotEmpty().WithMessage("Activity level is required.");
            // .Must(v => ActivityLevels.Contains(v)).WithMessage($"Activity must be one of: {string.Join(", ", ActivityLevels)}.");

        RuleFor(x => x.ExperienceLevel)
            .Must(v => string.IsNullOrEmpty(v) || ExperienceLevels.Contains(v!))
            .WithMessage($"Experience must be one of: {string.Join(", ", ExperienceLevels)}.");

        When(x => x.SleepHours.HasValue, () =>
            RuleFor(x => x.SleepHours!.Value).InclusiveBetween(0m, 24m));

        When(x => x.Age.HasValue, () =>
            RuleFor(x => x.Age!.Value).InclusiveBetween(1, 150));

        When(x => x.Height.HasValue, () =>
            RuleFor(x => x.Height!.Value).InclusiveBetween(0m, 300m));

        When(x => x.CurrentWeight.HasValue, () =>
            RuleFor(x => x.CurrentWeight!.Value).InclusiveBetween(0m, 1000m));

        When(x => x.TargetWeight.HasValue, () =>
            RuleFor(x => x.TargetWeight!.Value).InclusiveBetween(0m, 1000m));

        RuleFor(x => x.EquipmentDetails).MaximumLength(1000);
        RuleFor(x => x.InjuryDetails).MaximumLength(1000);
        RuleFor(x => x.DietType).MaximumLength(200);
        RuleFor(x => x.FitnessGoal).MaximumLength(200);
        RuleFor(x => x.Gender).MaximumLength(40);
    }
}

public class UpdateAssessmentRequestValidator : AbstractValidator<UpdateAssessmentRequest>
{
    public UpdateAssessmentRequestValidator()
    {
        // Same rules as create — UpdateAssessmentRequest inherits from CreateAssessmentRequest.
        Include(new CreateAssessmentRequestValidator());
    }
}
