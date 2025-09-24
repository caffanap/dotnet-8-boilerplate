using FluentValidation;
using Contact.Controllers;

namespace Contact.Validators;

public class TestValidationDtoValidator : AbstractValidator<TestValidationDto>
{
    public TestValidationDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Name is required")
            .MinimumLength(2).WithMessage("Name must be at least 2 characters")
            .MaximumLength(50).WithMessage("Name cannot exceed 50 characters")
            .Matches(@"^[a-zA-Z\s]+$").WithMessage("Name can only contain letters and spaces");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Please provide a valid email address")
            .MaximumLength(100).WithMessage("Email cannot exceed 100 characters");

        RuleFor(x => x.Age)
            .GreaterThan(0).WithMessage("Age must be greater than 0")
            .LessThan(150).WithMessage("Age must be less than 150");

        RuleFor(x => x.Phone)
            .Matches(@"^\+?[1-9]\d{8,14}$").WithMessage("Please provide a valid phone number")
            .When(x => !string.IsNullOrEmpty(x.Phone));
    }
}