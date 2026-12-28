using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;
using System.Net;

namespace Lab.Application.Features.LabTests
{
    // Soft delete — row DB mein rehti hai, purani booking / report use padh sakti hai.
    // Test ke parameters aur unki ranges bhi saath mein hat jaate hain. Package mein laga test delete nahi hota
    public record DeleteLabTestCommand(Guid Id) : IRequest<ApiResponse<bool>>;

    public class DeleteLabTestCommandHandler(
        ILabTestRepository tests, ITestParameterRepository parameters, IReferenceRangeRepository ranges,
        IPackageRepository packages, IBookingRepository bookings, IUnitOfWork unitOfWork)
        : IRequestHandler<DeleteLabTestCommand, ApiResponse<bool>>
    {
        public async Task<ApiResponse<bool>> Handle(DeleteLabTestCommand request, CancellationToken cancellationToken)
        {
            var test = await tests.GetByIdAsync(request.Id, cancellationToken);
            if (test is null)
                return ApiResponse<bool>.Fail("Test not found. It may have been deleted.", HttpStatusCode.NotFound);

            var packageCount = await packages.CountWithTestAsync(test.Id, cancellationToken);
            if (packageCount > 0)
                return ApiResponse<bool>.Fail(
                    $"This test is in {packageCount} {(packageCount == 1 ? "package" : "packages")}. Remove it from there first.",
                    HttpStatusCode.Conflict);

            if (await bookings.CountForTestAsync(test.Id, cancellationToken) > 0)
                return ApiResponse<bool>.Fail("This test has bookings. Set it to Inactive instead.", HttpStatusCode.Conflict);

            var own = await parameters.GetByTestAsync(test.Id, cancellationToken);
            foreach (var range in await ranges.GetByParametersAsync([.. own.Select(x => x.Id)], cancellationToken))
                ranges.SoftDelete(range);
            foreach (var parameter in own)
                parameters.SoftDelete(parameter);
            tests.SoftDelete(test);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, "Test deleted.");
        }
    }
}
