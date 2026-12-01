using FluentValidation;
using ResumeOptim.API.DTOs;

namespace ResumeOptim.API.Validators;

public class AnalysisRequestValidator : AbstractValidator<AnalysisRequestDto>
{
    public AnalysisRequestValidator()
    {
        RuleFor(x => x.ResumeFile)
            .NotNull()
            .WithMessage("Resume file is required");

        RuleFor(x => x.JobDescription)
            .NotEmpty()
            .WithMessage("Job description is required")
            .MinimumLength(JobDescriptionText.MinLength)
            .WithMessage($"Job description must be at least {JobDescriptionText.MinLength} characters")
            .MaximumLength(JobDescriptionText.MaxLength)
            .WithMessage($"Job description cannot exceed {JobDescriptionText.MaxLength:N0} characters");
    }
}