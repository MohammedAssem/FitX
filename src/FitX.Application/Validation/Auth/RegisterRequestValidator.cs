using FitX.Application.DTOs.Auth;
using FluentValidation;

namespace FitX.Application.Validation.Auth;

/// <summary>
/// Server-side validation for <see cref="RegisterRequest"/>.
/// Runs as part of the model-binding pipeline; failures are projected into a
/// ValidationProblemDetails response by the global handler in Program.cs.
/// </summary>
public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(300);

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .MaximumLength(40)
            .Matches(@"^[\+0-9\-\s\(\)]{6,}$")
                .WithMessage("Phone number contains unsupported characters.");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("Email address is not valid.")
            .MaximumLength(300)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
            .Matches("[A-Z]").WithMessage("Password must contain an uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain a lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.");

        RuleFor(x => x.Role)
            .Must(r => r is "Trainee" or "Coach" or "Admin" or "SuperAdmin")
            .WithMessage("Role must be one of: Trainee, Coach, Admin, SuperAdmin.");

        RuleFor(x => x.GymId)
            .GreaterThan(0).WithMessage("Pick a gym before creating the account.");

        // Optional fitness fields — when supplied, must be in a sane range.
        When(x => x.Age.HasValue, () =>
            RuleFor(x => x.Age!.Value)
                .InclusiveBetween(8, 120).WithMessage("Age must be between 8 and 120."));

        When(x => x.Height.HasValue, () =>
            RuleFor(x => x.Height!.Value)
                .InclusiveBetween(50, 260).WithMessage("Height (cm) must be between 50 and 260."));

        When(x => x.Weight.HasValue, () =>
            RuleFor(x => x.Weight!.Value)
                .InclusiveBetween(20, 400).WithMessage("Weight (kg) must be between 20 and 400."));
    }
}
