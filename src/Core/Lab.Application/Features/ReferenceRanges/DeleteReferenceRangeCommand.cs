using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;
using System.Net;

namespace Lab.Application.Features.ReferenceRanges
{
    // Soft delete — row DB mein rehti hai
    public record DeleteReferenceRangeCommand(Guid Id) : IRequest<ApiResponse<bool>>;

    public class DeleteReferenceRangeCommandHandler(IReferenceRangeRepository ranges, IUnitOfWork unitOfWork)
        : IRequestHandler<DeleteReferenceRangeCommand, ApiResponse<bool>>
    {
        public async Task<ApiResponse<bool>> Handle(DeleteReferenceRangeCommand request, CancellationToken cancellationToken)
        {
            var range = await ranges.GetByIdAsync(request.Id, cancellationToken);
            if (range is null)
                return ApiResponse<bool>.Fail("Range not found. It may have been deleted.", HttpStatusCode.NotFound);

            ranges.SoftDelete(range);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, "Range deleted.");
        }
    }
}
