using FluentValidation;
using Contact.DTOs;
using Contact.Data;
using Microsoft.EntityFrameworkCore;

namespace Contact.Validators;

public class CreateCarrierDtoValidator : AbstractValidator<CreateCarrierDto>
{
    private readonly ApplicationDbContext _context;

    public CreateCarrierDtoValidator(ApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.CompanyName)
            .NotEmpty().WithMessage("Company name is required")
            .MaximumLength(100).WithMessage("Company name cannot exceed 100 characters")
            .MinimumLength(2).WithMessage("Company name must be at least 2 characters long");

        RuleFor(x => x.Position)
            .NotEmpty().WithMessage("Position is required")
            .MaximumLength(100).WithMessage("Position cannot exceed 100 characters")
            .MinimumLength(2).WithMessage("Position must be at least 2 characters long");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage("Start date is required")
            .LessThanOrEqualTo(DateTime.Today).WithMessage("Start date cannot be in the future");

        RuleFor(x => x.EndDate)
            .GreaterThan(x => x.StartDate).WithMessage("End date must be after start date")
            .LessThanOrEqualTo(DateTime.Today).WithMessage("End date cannot be in the future")
            .When(x => x.EndDate.HasValue);

        // Note: Overlapping employment validation will be handled in the service layer
        // since we now need the userId context to determine the contact
    }
}

public class UpdateCarrierDtoValidator : AbstractValidator<UpdateCarrierDto>
{
    public UpdateCarrierDtoValidator()
    {
        RuleFor(x => x.CompanyName)
            .NotEmpty().WithMessage("Company name is required")
            .MaximumLength(100).WithMessage("Company name cannot exceed 100 characters")
            .MinimumLength(2).WithMessage("Company name must be at least 2 characters long");

        RuleFor(x => x.Position)
            .NotEmpty().WithMessage("Position is required")
            .MaximumLength(100).WithMessage("Position cannot exceed 100 characters")
            .MinimumLength(2).WithMessage("Position must be at least 2 characters long");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.StartDate)
            .NotEmpty().WithMessage("Start date is required")
            .LessThanOrEqualTo(DateTime.Today).WithMessage("Start date cannot be in the future");

        RuleFor(x => x.EndDate)
            .GreaterThan(x => x.StartDate).WithMessage("End date must be after start date")
            .LessThanOrEqualTo(DateTime.Today).WithMessage("End date cannot be in the future")
            .When(x => x.EndDate.HasValue);

        // Additional business rules
        RuleFor(x => x)
            .Must(HaveReasonableEmploymentDuration)
            .WithMessage("Employment duration seems unrealistic (check your dates)")
            .When(x => x.EndDate.HasValue);
    }

    private bool HaveReasonableEmploymentDuration(UpdateCarrierDto dto)
    {
        if (!dto.EndDate.HasValue) return true;

        var duration = dto.EndDate.Value - dto.StartDate;
        
        // Employment duration should be at least 1 day and less than 50 years
        return duration.Days >= 1 && duration.Days <= (50 * 365);
    }
}