using FluentValidation;
using Lab.Application.Common;
using Lab.Application.Common.Validation;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Laboratory
{
    // Laboratory aur Reports ki har list yahi hai, bas stage alag
    public static class OrderStages
    {
        public static readonly Dictionary<string, string[]> Statuses = new()
        {
            ["worklist"] = [OrderStatuses.Collected, OrderStatuses.Ready, OrderStatuses.Draft],
            ["entry"] = [OrderStatuses.Ready, OrderStatuses.Draft],
            ["verification"] = [OrderStatuses.Submitted],
            ["approval"] = [OrderStatuses.Verified],
            ["approved"] = [OrderStatuses.Approved],
            ["reports"] = [OrderStatuses.Submitted, OrderStatuses.Verified, OrderStatuses.Approved]
        };
        public static readonly string[] ForReports = ["approval", "approved", "reports"];
    }

    public record SearchLabOrdersQuery(string? Text, string Stage, DateOnly? From = null, DateOnly? To = null, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<LabOrderDto>>>, IPagedQuery;

    public class SearchLabOrdersQueryValidator : PagedQueryValidator<SearchLabOrdersQuery>
    {
        public SearchLabOrdersQueryValidator() =>
            RuleFor(x => x.Stage).Must(s => s is not null && OrderStages.Statuses.ContainsKey(s)).WithMessage("Select a valid stage");
    }

    public class SearchLabOrdersQueryHandler(ILabOrderRepository orders)
        : IRequestHandler<SearchLabOrdersQuery, ApiResponse<DataGridResult<LabOrderDto>>>
    {
        public async Task<ApiResponse<DataGridResult<LabOrderDto>>> Handle(SearchLabOrdersQuery request, CancellationToken cancellationToken)
        {
            var oldestFirst = request.Stage is not ("approved" or "reports");
            var (rows, total) = await orders.SearchAsync(request.Text, OrderStages.Statuses[request.Stage], oldestFirst,
                request.From, request.To, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<LabOrderDto>>.Success(new([.. rows.Select(LabOrderDto.From)], total));
        }
    }

    public record GetLabOrderQuery(Guid Id) : IRequest<ApiResponse<LabOrderDetailDto>>;

    public class GetLabOrderQueryHandler(
        ILabOrderRepository orders, ITestParameterRepository parameters, IReferenceRangeRepository ranges)
        : IRequestHandler<GetLabOrderQuery, ApiResponse<LabOrderDetailDto>>
    {
        public async Task<ApiResponse<LabOrderDetailDto>> Handle(GetLabOrderQuery request, CancellationToken cancellationToken)
        {
            var order = await orders.GetFullAsync(request.Id, cancellationToken);
            if (order is null) return ApiResponse<LabOrderDetailDto>.Fail("Test not found.", HttpStatusCode.NotFound);

            var current = order.Results.Where(x => x.Attempt == order.Attempt).OrderBy(x => x.Position).ToList();
            // Likhte waqt parameter ki aaj ki list; submit ke baad wahi jo likha gaya tha
            var lines = order.Status is OrderStatuses.Ready or OrderStatuses.Draft or OrderStatuses.Collected or OrderStatuses.AwaitingSample
                ? await EntryLinesAsync(order, current, cancellationToken)
                : [.. current.Select(Line)];
            var past = order.Results.Where(x => x.Attempt < order.Attempt).GroupBy(x => x.Attempt).OrderByDescending(x => x.Key)
                .Select(x => new PastAttemptDto(x.Key, Reason(order, x.Key), [.. x.OrderBy(r => r.Position).Select(Line)])).ToList();
            return ApiResponse<LabOrderDetailDto>.Success(new(
                LabOrderDto.From(order), lines, order.Remarks, order.VerifierRemarks, Reason(order, order.Attempt), past));
        }

        private async Task<List<ResultLineDto>> EntryLinesAsync(TestOrder order, List<TestResult> current, CancellationToken cancellationToken)
        {
            var active = (await parameters.GetByTestAsync(order.TestId, cancellationToken)).Where(x => x.IsActive).ToList();
            if (active.Count == 0)
            {
                var single = current.Find(x => x.ParameterId is null);
                return [new(null, order.TestName, null, single?.Value, single?.Flag, null)];
            }
            var all = await ranges.GetByParametersAsync([.. active.Select(x => x.Id)], cancellationToken);
            return [.. active.Select(p =>
            {
                var range = ResultCalculator.RangeFor(all, p.Id, order.Booking!.Patient!, order.Booking.BookingDate);
                var written = current.Find(x => x.ParameterId == p.Id);
                return new ResultLineDto(p.Id, p.Name, p.Unit, written?.Value, written?.Flag, range?.RangeText);
            })];
        }

        private static ResultLineDto Line(TestResult x) => new(x.ParameterId, x.Name, x.Unit, x.Value, x.Flag, x.RangeText);

        private static string? Reason(TestOrder order, int attempt) => order.Retests.Find(x => x.Attempt == attempt)?.Reason;
    }

    public record SearchRetestsQuery(string? Text, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<RetestDto>>>, IPagedQuery;

    public class SearchRetestsQueryValidator : PagedQueryValidator<SearchRetestsQuery>;

    public class SearchRetestsQueryHandler(ILabOrderRepository orders)
        : IRequestHandler<SearchRetestsQuery, ApiResponse<DataGridResult<RetestDto>>>
    {
        public async Task<ApiResponse<DataGridResult<RetestDto>>> Handle(SearchRetestsQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await orders.SearchRetestsAsync(request.Text, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<RetestDto>>.Success(new([.. rows.Select(x => new RetestDto(
                x.Id, x.Order!.Code, x.Order.Booking!.Code, Bookings.PatientBriefDto.From(x.Order.Booking.Patient!).Name, x.Order.TestName,
                x.Attempt, x.Reason, x.RequestedBy, x.CreatedOn.AsUtc(),
                // Iske baad ek aur retest hua to ye wala poora ho chuka
                x.Order.Attempt > x.Attempt ? "Repeated again" : x.Order.Status))], total));
        }
    }

    // Test kis ko diya ja sakta hai; naam dropdown mein api/lookups/technicians se aate hain
    public static class TechnicianRules
    {
        public static readonly string[] CanTest = [Roles.LabTechnician, Roles.Pathologist, Roles.Owner];
    }
}
