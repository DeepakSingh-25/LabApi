using FluentValidation;
using Lab.Application.Common.Exceptions;
using Lab.Application.Common.Validation;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using System.Net;

namespace Lab.Application.Features.ReferenceRanges
{
    // 1. Request — add aur edit dono. Id null = nayi range (Id URL se aata hai, body se nahi)
    public record SaveReferenceRangeCommand(
        Guid? ParameterId, string Gender, int? AgeFrom, int? AgeTo, string AgeUnit,
        decimal? MinValue, decimal? MaxValue, decimal? CriticalLow, decimal? CriticalHigh)
        : IRequest<ApiResponse<ReferenceRangeDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid? Id { get; init; }
    }

    // 2. Validation
    public class SaveReferenceRangeCommandValidator : AbstractValidator<SaveReferenceRangeCommand>
    {
        public const int MaxAgeYears = 150;

        public SaveReferenceRangeCommandValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(x => x.ParameterId).NotEmpty().WithMessage("Select a parameter");
            RuleFor(x => x.Gender).Must(g => Genders.Values.Contains(g)).WithMessage("Select a valid Gender");
            RuleFor(x => x.AgeUnit).Must(u => AgeUnits.Values.Contains(u)).WithMessage("Select days, months or years");

            RuleFor(x => x.AgeFrom).NotNull().WithMessage("Age From is required")
                .Must((x, age) => IsPossibleAge(age!.Value, x.AgeUnit)).WithMessage($"Age must be between 0 and {MaxAgeYears} years");
            RuleFor(x => x.AgeTo)
                .Must((x, age) => age is null || IsPossibleAge(age.Value, x.AgeUnit)).WithMessage($"Age must be between 0 and {MaxAgeYears} years")
                .Must((x, age) => age is null || age >= x.AgeFrom).WithMessage("Age To can't be less than Age From");

            RuleFor(x => x.MinValue).LabValue("Minimum")
                .Must((x, min) => min is not null || x.MaxValue is not null).WithMessage("Enter a minimum, a maximum or both");
            RuleFor(x => x.MaxValue).LabValue("Maximum")
                .Must((x, max) => max is null || x.MinValue is null || max > x.MinValue).WithMessage("Maximum must be more than Minimum");

            // Critical hamesha normal range ke bahar
            RuleFor(x => x.CriticalLow).LabValue("Critical Low")
                .Must((x, low) => low is null || !(low >= (x.MinValue ?? x.MaxValue))).WithMessage("Critical Low must be below the normal range");
            RuleFor(x => x.CriticalHigh).LabValue("Critical High")
                .Must((x, high) => high is null || !(high <= (x.MaxValue ?? x.MinValue))).WithMessage("Critical High must be above the normal range");
        }

        private static bool IsPossibleAge(int age, string unit) =>
            age >= 0 && age * AgeUnits.Days(unit) <= MaxAgeYears * AgeUnits.Days(AgeUnits.Years);
    }

    // 3. Handler
    public class SaveReferenceRangeCommandHandler(
        ICurrentUserService currentUser,
        IReferenceRangeRepository ranges,
        ITestParameterRepository parameters,
        IUnitOfWork unitOfWork)
        : IRequestHandler<SaveReferenceRangeCommand, ApiResponse<ReferenceRangeDto>>
    {
        public async Task<ApiResponse<ReferenceRangeDto>> Handle(SaveReferenceRangeCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is null)
                return Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);

            ReferenceRange range;
            if (request.Id is { } id)
            {
                var existing = await ranges.GetByIdAsync(id, cancellationToken);
                if (existing is null)
                    return Fail("Range not found. It may have been deleted.", HttpStatusCode.NotFound);
                range = existing;
            }
            else
            {
                range = new ReferenceRange();
            }

            // Doosri lab ka parameter yahan null aata hai
            var parameter = await parameters.GetByIdAsync(request.ParameterId!.Value, cancellationToken);
            if (parameter is null)
                return Fail("This parameter is not available. Select another one.", HttpStatusCode.BadRequest);

            range.ParameterId = parameter.Id;
            range.Gender = request.Gender;
            range.AgeFrom = request.AgeFrom!.Value;
            range.AgeTo = request.AgeTo;
            range.AgeUnit = request.AgeUnit;
            range.MinValue = request.MinValue;
            range.MaxValue = request.MaxValue;
            range.CriticalLow = request.CriticalLow;
            range.CriticalHigh = request.CriticalHigh;

            var others = await ranges.GetByParametersAsync([parameter.Id], cancellationToken);
            var clash = others.FirstOrDefault(x => x.Id != range.Id && x.Overlaps(range));
            if (clash is not null)
                return Fail($"This overlaps the range for {clash.Describe()}. Change the age or gender.", HttpStatusCode.Conflict);

            if (request.Id is null)
                await ranges.AddAsync(range, cancellationToken);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.ReferenceRangeStart)
            {
                // Do log ek saath save karein — unique index ne rok diya
                return Fail("A range for this gender and age was just added. Refresh the page.", HttpStatusCode.Conflict);
            }

            return request.Id is null
                ? ApiResponse<ReferenceRangeDto>.Success(ReferenceRangeDto.From(range), "Range added.", HttpStatusCode.Created)
                : ApiResponse<ReferenceRangeDto>.Success(ReferenceRangeDto.From(range), "Range updated.");
        }

        private static ApiResponse<ReferenceRangeDto> Fail(string error, HttpStatusCode code) =>
            ApiResponse<ReferenceRangeDto>.Fail(error, code);
    }
}
