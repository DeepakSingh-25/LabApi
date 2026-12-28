using FluentValidation;
using Lab.Application.Common;
using Lab.Application.Common.Exceptions;
using Lab.Application.Common.Validation;
using Lab.Application.Features.Bookings;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Samples
{
    public record SampleDto(
        Guid Id, string Code, Guid BookingId, string BookingCode, PatientBriefDto Patient, string SampleType, string? Container,
        string TestNames, string Status, bool IsHomeCollection, DateTime CollectedOn, string CollectedBy, string? Notes,
        DateTime? ReceivedOn, string? ReceivedBy, DateTime? RejectedOn, string? RejectedBy, string? RejectReason, string? RejectRemarks)
    {
        // Booking aur uska Patient saath mein load hona chahiye
        public static SampleDto From(Sample x) => new(
            x.Id, x.Code, x.BookingId, x.Booking!.Code, PatientBriefDto.From(x.Booking.Patient!), x.SampleType, x.Container,
            x.TestNames, x.Status, x.IsHomeCollection, x.CollectedOn.AsUtc(), x.CollectedBy, x.Notes, x.ReceivedOn.AsUtc(), x.ReceivedBy,
            x.RejectedOn.AsUtc(), x.RejectedBy, x.RejectReason, x.RejectRemarks);
    }

    public record SearchSamplesQuery(string? Text, string? Status, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<SampleDto>>>, IPagedQuery;

    public class SearchSamplesQueryValidator : PagedQueryValidator<SearchSamplesQuery>
    {
        public SearchSamplesQueryValidator() =>
            RuleFor(x => x.Status).Must(s => s is null || SampleStatuses.All.Contains(s)).WithMessage("Select a valid Status");
    }

    public class SearchSamplesQueryHandler(ISampleRepository samples)
        : IRequestHandler<SearchSamplesQuery, ApiResponse<DataGridResult<SampleDto>>>
    {
        public async Task<ApiResponse<DataGridResult<SampleDto>>> Handle(SearchSamplesQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await samples.SearchAsync(request.Text, request.Status, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<SampleDto>>.Success(new([.. rows.Select(SampleDto.From)], total));
        }
    }

    // Jinka sample lena baaki hai. Receptionist aur technician dono, isliye bookings search se alag (usme paisa bhi hota hai)
    public record WaitingSampleDto(
        Guid BookingId, string BookingCode, DateOnly BookingDate, PatientBriefDto Patient, bool IsHomeCollection, List<BookingTestDto> Tests);

    public record SearchWaitingSamplesQuery(string? Text, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<WaitingSampleDto>>>, IPagedQuery;

    public class SearchWaitingSamplesQueryValidator : PagedQueryValidator<SearchWaitingSamplesQuery>;

    public class SearchWaitingSamplesQueryHandler(IBookingRepository bookings)
        : IRequestHandler<SearchWaitingSamplesQuery, ApiResponse<DataGridResult<WaitingSampleDto>>>
    {
        public async Task<ApiResponse<DataGridResult<WaitingSampleDto>>> Handle(SearchWaitingSamplesQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await bookings.SearchAsync(
                new(request.Text, BookingView.AwaitingSample, null, null, null, request.Skip, request.Take), cancellationToken);
            return ApiResponse<DataGridResult<WaitingSampleDto>>.Success(new([.. rows.Select(x => new WaitingSampleDto(
                x.Id, x.Code, x.BookingDate, PatientBriefDto.From(x.Patient!), x.IsHomeCollection,
                [.. x.Orders.Where(o => o.Status == OrderStatuses.AwaitingSample).OrderBy(o => o.Sequence)
                    .Select(o => new BookingTestDto(o.Id, o.Code, o.TestName, o.SampleType, o.Container, o.Status))]))], total));
        }
    }

    // OrderIds ke tests ka sample liya; ek hi type aur container wale tests ek tube mein
    public record CollectSamplesCommand(
        Guid? BookingId, List<Guid>? OrderIds, DateTime? CollectedOn, string CollectedBy, bool IsHomeCollection, string? Notes)
        : IRequest<ApiResponse<List<SampleDto>>>
    {
        public List<Guid> OrderIds { get; init; } = [.. (OrderIds ?? []).Distinct()];
        public string CollectedBy { get; init; } = (CollectedBy ?? "").Trim();
        public string? Notes { get; init; } = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim();
    }

    public class CollectSamplesCommandValidator : AbstractValidator<CollectSamplesCommand>
    {
        public CollectSamplesCommandValidator(TimeProvider clock)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.BookingId).NotEmpty().WithMessage("Select a booking");
            RuleFor(x => x.OrderIds).NotEmpty().WithMessage("Select at least one test");
            RuleFor(x => x.CollectedBy).NotEmpty().WithMessage("Collected By is required")
                .MaximumLength(100).WithMessage("Collected By must be 100 characters or fewer");
            // 5 minute: phone aur server ki ghadi mein farak
            RuleFor(x => x.CollectedOn).NotNull().WithMessage("Collection time is required")
                .Must(t => t!.Value.ToUniversalTime() <= clock.UtcNow().AddMinutes(5)).WithMessage("Collection time can't be in the future")
                .Must(t => t!.Value.ToUniversalTime() >= clock.UtcNow().AddDays(-30)).WithMessage("Collection time can't be more than 30 days ago");
            RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Notes must be 500 characters or fewer");
        }
    }

    public class CollectSamplesCommandHandler(IBookingRepository bookings, ISampleRepository samples, IUnitOfWork unitOfWork)
        : IRequestHandler<CollectSamplesCommand, ApiResponse<List<SampleDto>>>
    {
        public async Task<ApiResponse<List<SampleDto>>> Handle(CollectSamplesCommand request, CancellationToken cancellationToken)
        {
            const string changed = "These tests were just updated by someone else. Reload and try again.";
            var booking = await bookings.GetFullAsync(request.BookingId!.Value, cancellationToken);
            if (booking is null) return ApiResponse<List<SampleDto>>.Fail("Booking not found.", HttpStatusCode.NotFound);

            var orders = booking.Orders.Where(x => request.OrderIds.Contains(x.Id) && x.Status == OrderStatuses.AwaitingSample).ToList();
            if (orders.Count != request.OrderIds.Count) return ApiResponse<List<SampleDto>>.Fail(changed, HttpStatusCode.Conflict);

            var sequence = booking.Samples.Count;
            var made = new List<Sample>();
            foreach (var tube in orders.GroupBy(x => (x.SampleType, x.Container)))
            {
                var sample = new Sample
                {
                    BookingId = booking.Id, Booking = booking, Sequence = ++sequence, Code = $"SMP-{booking.Number}-{sequence}",
                    SampleType = tube.Key.SampleType, Container = tube.Key.Container,
                    TestNames = string.Join(", ", tube.OrderBy(x => x.Sequence).Select(x => x.TestName)),
                    IsHomeCollection = request.IsHomeCollection, CollectedOn = request.CollectedOn!.Value.ToUniversalTime(),
                    CollectedBy = request.CollectedBy, Notes = request.Notes
                };
                if (sample.TestNames.Length > 2000) sample.TestNames = sample.TestNames[..2000];
                await samples.AddAsync(sample, cancellationToken);
                made.Add(sample);
                foreach (var order in tube)
                {
                    order.SampleId = sample.Id;
                    order.Status = OrderStatuses.Collected;
                }
            }
            booking.RefreshStatus();
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException)
            {
                return ApiResponse<List<SampleDto>>.Fail(changed, HttpStatusCode.Conflict);
            }
            return ApiResponse<List<SampleDto>>.Success(
                [.. made.Select(SampleDto.From)], made.Count == 1 ? "Sample collected." : $"{made.Count} samples collected.", HttpStatusCode.Created);
        }
    }

    // Sample lab mein pahuncha
    public record ReceiveSampleCommand(Guid Id) : IRequest<ApiResponse<SampleDto>>;

    public class ReceiveSampleCommandHandler(
        ISampleRepository samples, ILabOrderRepository orders, IBookingRepository bookings, ICurrentUserService currentUser,
        IUnitOfWork unitOfWork, TimeProvider clock)
        : IRequestHandler<ReceiveSampleCommand, ApiResponse<SampleDto>>
    {
        public async Task<ApiResponse<SampleDto>> Handle(ReceiveSampleCommand request, CancellationToken cancellationToken)
        {
            var sample = await samples.GetByIdAsync(request.Id, cancellationToken);
            if (sample is null) return ApiResponse<SampleDto>.Fail("Sample not found.", HttpStatusCode.NotFound);
            await bookings.GetFullAsync(sample.BookingId, cancellationToken);
            if (sample.Status != SampleStatuses.Collected)
                return ApiResponse<SampleDto>.Fail($"This sample is already {sample.Status.ToLowerInvariant()}.", HttpStatusCode.Conflict);
            if (sample.Booking!.IsCancelled)
                return ApiResponse<SampleDto>.Fail("This booking is cancelled.", HttpStatusCode.Conflict);

            sample.Status = SampleStatuses.Received;
            sample.ReceivedOn = clock.UtcNow();
            sample.ReceivedBy = currentUser.Name;
            foreach (var order in await orders.GetBySampleAsync(sample.Id, cancellationToken))
                if (order.Status == OrderStatuses.Collected) order.Status = OrderStatuses.Ready;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<SampleDto>.Success(SampleDto.From(sample), "Sample received.");
        }
    }

    // Kharab sample: uske tests wapas "Awaiting sample" mein
    public record RejectSampleCommand(string Reason, string? Remarks) : IRequest<ApiResponse<SampleDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid Id { get; init; }
        public string? Remarks { get; init; } = string.IsNullOrWhiteSpace(Remarks) ? null : Remarks.Trim();
    }

    public class RejectSampleCommandValidator : AbstractValidator<RejectSampleCommand>
    {
        public RejectSampleCommandValidator()
        {
            RuleFor(x => x.Reason).Must(r => RejectionReasons.All.Contains(r)).WithMessage("Select a valid Rejection Reason");
            RuleFor(x => x.Remarks).MaximumLength(500).WithMessage("Remarks must be 500 characters or fewer")
                .NotEmpty().When(x => x.Reason == "Other").WithMessage("Write the reason in Remarks");
        }
    }

    public class RejectSampleCommandHandler(
        ISampleRepository samples, ILabOrderRepository orders, IBookingRepository bookings, ICurrentUserService currentUser,
        IUnitOfWork unitOfWork, TimeProvider clock)
        : IRequestHandler<RejectSampleCommand, ApiResponse<SampleDto>>
    {
        public async Task<ApiResponse<SampleDto>> Handle(RejectSampleCommand request, CancellationToken cancellationToken)
        {
            var sample = await samples.GetByIdAsync(request.Id, cancellationToken);
            if (sample is null) return ApiResponse<SampleDto>.Fail("Sample not found.", HttpStatusCode.NotFound);
            var booking = (await bookings.GetFullAsync(sample.BookingId, cancellationToken))!;
            if (sample.Status == SampleStatuses.Rejected)
                return ApiResponse<SampleDto>.Fail("This sample is already rejected.", HttpStatusCode.Conflict);

            var tests = await orders.GetBySampleAsync(sample.Id, cancellationToken);
            if (tests.Exists(x => x.Status is OrderStatuses.Verified or OrderStatuses.Approved))
                return ApiResponse<SampleDto>.Fail(
                    "A result from this sample is already verified. Request a retest with a new sample instead.", HttpStatusCode.Conflict);

            sample.Status = SampleStatuses.Rejected;
            sample.RejectedOn = clock.UtcNow();
            sample.RejectedBy = currentUser.Name;
            sample.RejectReason = request.Reason;
            sample.RejectRemarks = request.Remarks;
            foreach (var order in tests.Where(x => x.Status != OrderStatuses.Cancelled))
            {
                // Is sample ke likhe hue results naye sample par nahi jaane chahiye
                if (order.Results.Exists(r => r.Attempt == order.Attempt))
                {
                    order.RequestRetest($"Sample rejected: {request.Reason}", currentUser.Name ?? "", newSample: true);
                    continue;
                }
                order.Status = OrderStatuses.AwaitingSample;
                order.SampleId = null;
                order.Sample = null;
            }
            booking.RefreshStatus();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<SampleDto>.Success(SampleDto.From(sample), "Sample rejected. Its tests are waiting for a new sample.");
        }
    }
}
