using FluentValidation;
using Lab.Application.Common;
using Lab.Application.Common.Exceptions;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Laboratory
{
    // ---- Kaun karega aur kitna zaroori ----
    public record AssignLabOrderCommand(Guid? TechnicianId, string Priority) : IRequest<ApiResponse<LabOrderDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid Id { get; init; }
    }

    public class AssignLabOrderCommandValidator : AbstractValidator<AssignLabOrderCommand>
    {
        public AssignLabOrderCommandValidator() =>
            RuleFor(x => x.Priority).Must(p => Priorities.All.Contains(p)).WithMessage("Select a valid Priority");
    }

    public class AssignLabOrderCommandHandler(
        ILabOrderRepository orders, IUserRepository users, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        : IRequestHandler<AssignLabOrderCommand, ApiResponse<LabOrderDto>>
    {
        public async Task<ApiResponse<LabOrderDto>> Handle(AssignLabOrderCommand request, CancellationToken cancellationToken)
        {
            var order = await orders.GetFullAsync(request.Id, cancellationToken);
            if (order is null) return ApiResponse<LabOrderDto>.Fail("Test not found.", HttpStatusCode.NotFound);
            if (order.Status is OrderStatuses.Approved or OrderStatuses.Cancelled)
                return ApiResponse<LabOrderDto>.Fail($"This test is already {order.Status.ToLowerInvariant()}.", HttpStatusCode.Conflict);

            User? technician = null;
            if (request.TechnicianId is { } id)
            {
                // User par company filter apne aap nahi lagta
                technician = await users.GetByIdAsync(id, cancellationToken);
                if (technician is null || technician.CompanyId != currentUser.CompanyId || !technician.IsActive
                    || !TechnicianRules.CanTest.Contains(technician.Role))
                    return ApiResponse<LabOrderDto>.Fail("This person can't be assigned. Select someone else.", HttpStatusCode.BadRequest);
            }
            order.TechnicianId = technician?.Id;
            order.Technician = technician;
            order.SetPriority(request.Priority);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<LabOrderDto>.Success(LabOrderDto.From(order), "Test assigned.");
        }
    }

    // ---- Result likhna ----
    public record ResultInput(Guid? ParameterId, string? Value);

    // Submit false = draft
    public record SaveResultsCommand(List<ResultInput>? Results, string? Remarks, bool Submit) : IRequest<ApiResponse<LabOrderDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid Id { get; init; }
        public List<ResultInput> Results { get; init; } = [.. (Results ?? []).Select(x => x with { Value = (x.Value ?? "").Trim() })];
        public string? Remarks { get; init; } = string.IsNullOrWhiteSpace(Remarks) ? null : Remarks.Trim();
    }

    public class SaveResultsCommandValidator : AbstractValidator<SaveResultsCommand>
    {
        public SaveResultsCommandValidator()
        {
            RuleFor(x => x.Results).Must(r => r.Count <= 500 && r.DistinctBy(x => x.ParameterId).Count() == r.Count)
                .WithMessage("Each parameter can have only one result");
            RuleFor(x => x.Results).Must(r => r.TrueForAll(x => x.Value!.Length <= 500)).WithMessage("A result must be 500 characters or fewer");
            RuleFor(x => x.Remarks).MaximumLength(500).WithMessage("Remarks must be 500 characters or fewer");
        }
    }

    public class SaveResultsCommandHandler(
        ILabOrderRepository orders, ITestParameterRepository parameters, IReferenceRangeRepository ranges,
        ICurrentUserService currentUser, IUnitOfWork unitOfWork, LabNotifier notifier, TimeProvider clock)
        : IRequestHandler<SaveResultsCommand, ApiResponse<LabOrderDto>>
    {
        public async Task<ApiResponse<LabOrderDto>> Handle(SaveResultsCommand request, CancellationToken cancellationToken)
        {
            var order = await orders.GetFullAsync(request.Id, cancellationToken);
            if (order is null) return Fail("Test not found.", HttpStatusCode.NotFound);
            if (order.Status is not (OrderStatuses.Ready or OrderStatuses.Draft))
                return Fail(order.Status is OrderStatuses.AwaitingSample or OrderStatuses.Collected
                    ? "The sample has not been received in the lab yet." : "These results can't be changed now. Reload the page.", HttpStatusCode.Conflict);

            var active = (await parameters.GetByTestAsync(order.TestId, cancellationToken)).Where(x => x.IsActive).ToList();
            if (request.Results.Exists(r => active.Count == 0 ? r.ParameterId is not null : !active.Exists(p => p.Id == r.ParameterId)))
                return Fail("The parameters of this test have changed. Reload the page.", HttpStatusCode.Conflict);

            var filled = request.Results.Where(x => x.Value!.Length > 0).ToList();
            var expected = Math.Max(1, active.Count);
            if (request.Submit && filled.Count < expected)
                return Fail($"Fill every result before submitting. {expected - filled.Count} left.", HttpStatusCode.BadRequest);

            var allRanges = await ranges.GetByParametersAsync([.. active.Select(x => x.Id)], cancellationToken);
            var current = order.Results.Where(x => x.Attempt == order.Attempt).ToList();
            foreach (var gone in current.Where(x => !filled.Exists(f => f.ParameterId == x.ParameterId)))
            {
                order.Results.Remove(gone);
                orders.Remove(gone);
            }
            var position = current.Count == 0 ? 0 : current.Max(x => x.Position);
            // Parameter list ke kram mein
            foreach (var input in filled.OrderBy(f => active.FindIndex(p => p.Id == f.ParameterId)))
            {
                var parameter = active.Find(x => x.Id == input.ParameterId);
                var range = parameter is null ? null
                    : ResultCalculator.RangeFor(allRanges, parameter.Id, order.Booking!.Patient!, order.Booking.BookingDate);
                var result = current.Find(x => x.ParameterId == input.ParameterId);
                if (result is null)
                {
                    result = new TestResult { OrderId = order.Id, Attempt = order.Attempt, Position = ++position, ParameterId = parameter?.Id };
                    order.Results.Add(result);
                }
                result.Name = parameter?.Name ?? order.TestName;
                result.Unit = parameter?.Unit;
                result.Value = input.Value!;
                result.RangeText = range?.RangeText;
                result.Flag = parameter is null ? null : ResultCalculator.Flag(input.Value!, parameter, range);
            }

            order.Remarks = request.Remarks;
            order.EnteredBy = currentUser.Name;
            order.EnteredOn = clock.UtcNow();
            order.Status = request.Submit ? OrderStatuses.Submitted : OrderStatuses.Draft;
            order.Booking!.RefreshStatus();
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException)
            {
                return Fail("Someone else just saved results for this test. Reload the page.", HttpStatusCode.Conflict);
            }

            var saved = LabOrderDto.From(order);
            if (request.Submit && saved.IsCritical) await notifier.CriticalResultAsync(order, cancellationToken);
            return ApiResponse<LabOrderDto>.Success(saved, request.Submit ? "Results submitted for verification." : "Draft saved.");
        }

        private static ApiResponse<LabOrderDto> Fail(string error, HttpStatusCode code) => ApiResponse<LabOrderDto>.Fail(error, code);
    }

    // ---- Pathologist ka faisla ----
    public static class ReviewActions
    {
        public const string Accept = "accept";
        public const string Return = "return";
        public const string Retest = "retest";
        public static readonly string[] All = [Accept, Return, Retest];
    }

    // Accept: verify karta hai, aur jo verify ho chuka hai use approve. Retest approved report par bhi (correction)
    public record ReviewLabOrderCommand(string Action, string? Remarks, bool NewSample = false) : IRequest<ApiResponse<LabOrderDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid Id { get; init; }
        public string? Remarks { get; init; } = string.IsNullOrWhiteSpace(Remarks) ? null : Remarks.Trim();
    }

    public class ReviewLabOrderCommandValidator : AbstractValidator<ReviewLabOrderCommand>
    {
        public ReviewLabOrderCommandValidator()
        {
            RuleFor(x => x.Action).Must(a => ReviewActions.All.Contains(a)).WithMessage("Select a valid action");
            RuleFor(x => x.Remarks).NotEmpty().When(x => x.Action is ReviewActions.Return or ReviewActions.Retest).WithMessage("Reason is required");
            RuleFor(x => x.Remarks).MaximumLength(300).WithMessage("Remarks must be 300 characters or fewer");
        }
    }

    public class ReviewLabOrderCommandHandler(
        ILabOrderRepository orders, ISettingsRepository settings, ICurrentUserService currentUser,
        IUnitOfWork unitOfWork, LabNotifier notifier, TimeProvider clock)
        : IRequestHandler<ReviewLabOrderCommand, ApiResponse<LabOrderDto>>
    {
        public async Task<ApiResponse<LabOrderDto>> Handle(ReviewLabOrderCommand request, CancellationToken cancellationToken)
        {
            var order = await orders.GetFullAsync(request.Id, cancellationToken);
            if (order is null) return ApiResponse<LabOrderDto>.Fail("Test not found.", HttpStatusCode.NotFound);

            var waiting = order.Status is OrderStatuses.Submitted or OrderStatuses.Verified;
            if (!waiting && !(order.Status == OrderStatuses.Approved && request.Action == ReviewActions.Retest))
                return ApiResponse<LabOrderDto>.Fail("This result is not waiting for review. Reload the page.", HttpStatusCode.Conflict);

            var by = currentUser.Name ?? "";
            string message;
            switch (request.Action)
            {
                case ReviewActions.Accept when order.Status == OrderStatuses.Submitted:
                    order.VerifiedBy = by;
                    order.VerifiedOn = clock.UtcNow();
                    order.VerifierRemarks = request.Remarks;
                    order.Status = OrderStatuses.Verified;
                    message = "Result verified. The report is waiting for approval.";
                    if (!(await settings.GetAsync(cancellationToken)).RequireApproval)
                    {
                        order.Approve(by, clock.UtcNow());
                        message = "Result verified. The report is ready.";
                    }
                    break;
                case ReviewActions.Accept:
                    order.Approve(by, clock.UtcNow());
                    message = "Report approved.";
                    break;
                case ReviewActions.Return:
                    order.Status = OrderStatuses.Draft;
                    order.VerifierRemarks = request.Remarks;
                    message = "Returned to the technician.";
                    break;
                default:
                    order.RequestRetest(request.Remarks!, by, request.NewSample);
                    message = "Retest requested.";
                    break;
            }
            order.Booking!.RefreshStatus();
            await unitOfWork.SaveChangesAsync(cancellationToken);

            if (order.Status == OrderStatuses.Approved) await notifier.ReportsReadyAsync(order.Booking, cancellationToken);
            return ApiResponse<LabOrderDto>.Success(LabOrderDto.From(order), message);
        }
    }
}
