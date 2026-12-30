using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Packages
{
    // Soft delete — sirf package hat-ta hai, uske tests rehte hain
    public record DeletePackageCommand(Guid Id) : IRequest<ApiResponse<bool>>;

    public class DeletePackageCommandHandler(IPackageRepository packages, IUnitOfWork unitOfWork)
        : IRequestHandler<DeletePackageCommand, ApiResponse<bool>>
    {
        public async Task<ApiResponse<bool>> Handle(DeletePackageCommand request, CancellationToken cancellationToken)
        {
            var package = await packages.GetByIdAsync(request.Id, cancellationToken);
            if (package is null)
                return ApiResponse<bool>.Fail("Package not found. It may have been deleted.", HttpStatusCode.NotFound);

            packages.SoftDelete(package);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, "Package deleted.");
        }
    }
}
