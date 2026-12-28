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

namespace Lab.Application.Features.Reports
{
    public record ReportTemplateDto(
        Guid Id, string Name, Guid? CategoryId, string? CategoryName, string PageSize, string? HeaderText, string? FooterText,
        bool ShowLogo, bool ShowSignature, string? SignatureText, bool IsActive)
    {
        public static ReportTemplateDto From(ReportTemplate x) => new(
            x.Id, x.Name, x.CategoryId, x.Category?.Name, x.PageSize, x.HeaderText, x.FooterText, x.ShowLogo, x.ShowSignature, x.SignatureText, x.IsActive);
    }

    public record SearchReportTemplatesQuery(string? Text, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<ReportTemplateDto>>>, IPagedQuery;

    public class SearchReportTemplatesQueryValidator : PagedQueryValidator<SearchReportTemplatesQuery>;

    public class SearchReportTemplatesQueryHandler(ISettingsRepository settings)
        : IRequestHandler<SearchReportTemplatesQuery, ApiResponse<DataGridResult<ReportTemplateDto>>>
    {
        public async Task<ApiResponse<DataGridResult<ReportTemplateDto>>> Handle(SearchReportTemplatesQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await settings.SearchTemplatesAsync(request.Text, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<ReportTemplateDto>>.Success(new([.. rows.Select(ReportTemplateDto.From)], total));
        }
    }

    public record SaveReportTemplateCommand(
        string Name, Guid? CategoryId, string PageSize, string? HeaderText, string? FooterText, bool ShowLogo, bool ShowSignature,
        string? SignatureText, bool IsActive = true) : IRequest<ApiResponse<ReportTemplateDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid? Id { get; init; }
        public string Name { get; init; } = (Name ?? "").Trim();
        public string? HeaderText { get; init; } = TrimOrNull(HeaderText);
        public string? FooterText { get; init; } = TrimOrNull(FooterText);
        public string? SignatureText { get; init; } = TrimOrNull(SignatureText);

        private static string? TrimOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public class SaveReportTemplateCommandValidator : AbstractValidator<SaveReportTemplateCommand>
    {
        public SaveReportTemplateCommandValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.Name).NotEmpty().WithMessage("Template Name is required")
                .MaximumLength(100).WithMessage("Template Name must be 100 characters or fewer");
            RuleFor(x => x.PageSize).Must(p => PageSizes.All.Contains(p)).WithMessage("Select a valid Page Size");
            RuleFor(x => x.HeaderText).MaximumLength(300).WithMessage("Header must be 300 characters or fewer");
            RuleFor(x => x.FooterText).MaximumLength(500).WithMessage("Footer must be 500 characters or fewer");
            RuleFor(x => x.SignatureText).MaximumLength(200).WithMessage("Signature must be 200 characters or fewer");
        }
    }

    public class SaveReportTemplateCommandHandler(
        ICurrentUserService currentUser, ISettingsRepository settings, ITestCategoryRepository categories, IUnitOfWork unitOfWork)
        : IRequestHandler<SaveReportTemplateCommand, ApiResponse<ReportTemplateDto>>
    {
        private const string NameTaken = "A template with this name already exists.";

        public async Task<ApiResponse<ReportTemplateDto>> Handle(SaveReportTemplateCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is null) return Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);
            var isNew = request.Id is null;
            var template = isNew ? new ReportTemplate() : await settings.GetTemplateAsync(request.Id!.Value, cancellationToken);
            if (template is null) return Fail("Template not found.", HttpStatusCode.NotFound);

            TestCategory? category = null;
            if (request.CategoryId is { } categoryId && (category = await categories.GetByIdAsync(categoryId, cancellationToken)) is null)
                return Fail("This category is not available. Select another one.", HttpStatusCode.BadRequest);
            if (await settings.TemplateNameExistsAsync(request.Name, request.Id, cancellationToken))
                return Fail(NameTaken, HttpStatusCode.Conflict);
            // Do chalu template ho to report kaunsa le, ye saaf nahi rehta
            if (request.IsActive && (await settings.GetTemplatesAsync(cancellationToken))
                .Find(x => x.IsActive && x.CategoryId == request.CategoryId && x.Id != template.Id) is { } other)
                return Fail($"{other.Name} is already used for {category?.Name ?? "all other categories"}. Set it to Inactive first.", HttpStatusCode.Conflict);

            template.Name = request.Name;
            template.CategoryId = category?.Id;
            template.Category = category;
            template.PageSize = request.PageSize;
            template.HeaderText = request.HeaderText;
            template.FooterText = request.FooterText;
            template.ShowLogo = request.ShowLogo;
            template.ShowSignature = request.ShowSignature;
            template.SignatureText = request.SignatureText;
            template.IsActive = request.IsActive;
            if (isNew) await settings.AddTemplateAsync(template, cancellationToken);
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.ReportTemplateName)
            {
                return Fail(NameTaken, HttpStatusCode.Conflict);
            }
            return ApiResponse<ReportTemplateDto>.Success(
                ReportTemplateDto.From(template), isNew ? "Template added." : "Template updated.", isNew ? HttpStatusCode.Created : HttpStatusCode.OK);
        }

        private static ApiResponse<ReportTemplateDto> Fail(string error, HttpStatusCode code) => ApiResponse<ReportTemplateDto>.Fail(error, code);
    }

    public record DeleteReportTemplateCommand(Guid Id) : IRequest<ApiResponse<bool>>;

    public class DeleteReportTemplateCommandHandler(ISettingsRepository settings, IUnitOfWork unitOfWork)
        : IRequestHandler<DeleteReportTemplateCommand, ApiResponse<bool>>
    {
        public async Task<ApiResponse<bool>> Handle(DeleteReportTemplateCommand request, CancellationToken cancellationToken)
        {
            var template = await settings.GetTemplateAsync(request.Id, cancellationToken);
            if (template is null) return ApiResponse<bool>.Fail("Template not found.", HttpStatusCode.NotFound);
            template.IsDeleted = true;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, "Template deleted.");
        }
    }
}
