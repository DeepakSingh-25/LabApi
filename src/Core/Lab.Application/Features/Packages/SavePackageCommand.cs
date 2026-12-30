using FluentValidation;
using Lab.Application.Common.Exceptions;
using Lab.Application.Features.LabTests;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Packages
{
    // 1. Request — add aur edit dono. Id null = naya package (Id URL se aata hai, body se nahi)
    public record SavePackageCommand(
        string Code, string Name, decimal? Price, int? ValidityDays, string? Description,
        IReadOnlyCollection<Guid> TestIds, bool IsActive = true)
        : IRequest<ApiResponse<PackageDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid? Id { get; init; }
        public string Code { get; init; } = (Code ?? "").Trim().ToUpperInvariant();
        public string Name { get; init; } = (Name ?? "").Trim();
        public string? Description { get; init; } = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
        // Ek test do baar aaye to ek hi ginna
        public IReadOnlyCollection<Guid> TestIds { get; init; } = [.. (TestIds ?? []).Distinct()];
    }

    // 2. Validation
    public class SavePackageCommandValidator : AbstractValidator<SavePackageCommand>
    {
        public const int MaxValidityDays = 3650;

        public SavePackageCommandValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(x => x.Code).NotEmpty().WithMessage("Package Code is required")
                .MaximumLength(20).WithMessage("Package Code must be 20 characters or fewer")
                .Matches("^[A-Z0-9-]+$").WithMessage("Package Code can have only letters, numbers and hyphens");

            RuleFor(x => x.Name).NotEmpty().WithMessage("Package Name is required")
                .MaximumLength(150).WithMessage("Package Name must be 150 characters or fewer");

            RuleFor(x => x.TestIds).NotEmpty().WithMessage("Select at least one test");

            RuleFor(x => x.Price).NotNull().WithMessage("Price is required")
                .InclusiveBetween(0, SaveLabTestCommandValidator.MaxPrice).WithMessage("Price must be between 0 and 9999999.99")
                .Must(p => decimal.Round(p!.Value, 2) == p).WithMessage("Price can have at most 2 decimal places");

            RuleFor(x => x.ValidityDays)
                .InclusiveBetween(1, MaxValidityDays).WithMessage("Validity must be from 1 to 3650 days");

            RuleFor(x => x.Description).MaximumLength(500).WithMessage("Description must be 500 characters or fewer");
        }
    }

    // 3. Handler
    public class SavePackageCommandHandler(
        ICurrentUserService currentUser,
        IPackageRepository packages,
        ILabTestRepository tests,
        IUnitOfWork unitOfWork)
        : IRequestHandler<SavePackageCommand, ApiResponse<PackageDto>>
    {
        private const string CodeTaken = "This package code is already in use.";
        private const string NameTaken = "This package name is already in use.";

        public async Task<ApiResponse<PackageDto>> Handle(SavePackageCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is null)
                return Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);

            Package package;
            if (request.Id is { } id)
            {
                var existing = await packages.GetWithTestsAsync(id, cancellationToken);
                if (existing is null)
                    return Fail("Package not found. It may have been deleted.", HttpStatusCode.NotFound);
                package = existing;
            }
            else
            {
                package = new Package();
            }

            // Doosri lab ka ya delete hua test yahan nahi milta. Inactive test sirf tab chalega jab package mein pehle se ho
            var chosen = await tests.GetByIdsAsync(request.TestIds, cancellationToken);
            if (chosen.Count != request.TestIds.Count)
                return Fail("One of the tests is not available. Select the tests again.", HttpStatusCode.BadRequest);
            var inactive = chosen.Find(x => !x.IsActive && package.Tests.TrueForAll(t => t.Id != x.Id));
            if (inactive is not null)
                return Fail($"{inactive.Name} is inactive and can't be added to a package.", HttpStatusCode.BadRequest);

            if (await packages.CodeExistsAsync(request.Code, request.Id, cancellationToken))
                return Fail(CodeTaken, HttpStatusCode.Conflict);
            if (await packages.NameExistsAsync(request.Name, request.Id, cancellationToken))
                return Fail(NameTaken, HttpStatusCode.Conflict);

            package.Code = request.Code;
            package.Name = request.Name;
            package.Price = request.Price!.Value;
            package.ValidityDays = request.ValidityDays;
            package.Description = request.Description;
            package.IsActive = request.IsActive;
            // Sirf farak badlo, taaki jo test rehna hai uski row waisi hi rahe
            package.Tests.RemoveAll(t => chosen.TrueForAll(x => x.Id != t.Id));
            package.Tests.AddRange(chosen.Where(x => package.Tests.TrueForAll(t => t.Id != x.Id)).ToList());
            if (request.Id is null)
                await packages.AddAsync(package, cancellationToken);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.PackageCode or DbIndexes.PackageName)
            {
                // Do log ek saath save karein — unique index ne rok diya
                return Fail(ex.IndexName == DbIndexes.PackageCode ? CodeTaken : NameTaken, HttpStatusCode.Conflict);
            }

            return request.Id is null
                ? ApiResponse<PackageDto>.Success(PackageDto.From(package), "Package added.", HttpStatusCode.Created)
                : ApiResponse<PackageDto>.Success(PackageDto.From(package), "Package updated.");
        }

        private static ApiResponse<PackageDto> Fail(string error, HttpStatusCode code) =>
            ApiResponse<PackageDto>.Fail(error, code);
    }
}
