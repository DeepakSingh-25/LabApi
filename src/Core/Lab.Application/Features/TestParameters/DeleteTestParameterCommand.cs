using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;
using System.Net;

namespace Lab.Application.Features.TestParameters
{
    // Soft delete — row DB mein rehti hai, purani report use padh sakti hai. Uski ranges bhi saath mein hat jaati hain
    public record DeleteTestParameterCommand(Guid Id) : IRequest<ApiResponse<bool>>;

    public class DeleteTestParameterCommandHandler(ITestParameterRepository parameters, IReferenceRangeRepository ranges, IUnitOfWork unitOfWork)
        : IRequestHandler<DeleteTestParameterCommand, ApiResponse<bool>>
    {
        public async Task<ApiResponse<bool>> Handle(DeleteTestParameterCommand request, CancellationToken cancellationToken)
        {
            var parameter = await parameters.GetByIdAsync(request.Id, cancellationToken);
            if (parameter is null)
                return ApiResponse<bool>.Fail("Parameter not found. It may have been deleted.", HttpStatusCode.NotFound);

            foreach (var range in await ranges.GetByParametersAsync([parameter.Id], cancellationToken))
                ranges.SoftDelete(range);
            parameters.SoftDelete(parameter);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, "Parameter deleted.");
        }
    }
}
