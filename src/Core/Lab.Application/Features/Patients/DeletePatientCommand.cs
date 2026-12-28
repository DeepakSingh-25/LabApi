using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Patients
{
    // Soft delete — row DB mein rehti hai, purani booking aur report use padh sakti hai
    public record DeletePatientCommand(Guid Id) : IRequest<ApiResponse<bool>>;

    public class DeletePatientCommandHandler(IPatientRepository patients, IBookingRepository bookings, IUnitOfWork unitOfWork)
        : IRequestHandler<DeletePatientCommand, ApiResponse<bool>>
    {
        public async Task<ApiResponse<bool>> Handle(DeletePatientCommand request, CancellationToken cancellationToken)
        {
            var patient = await patients.GetByIdAsync(request.Id, cancellationToken);
            if (patient is null)
                return ApiResponse<bool>.Fail("Patient not found. It may have been deleted.", HttpStatusCode.NotFound);

            if (await bookings.CountForPatientAsync(patient.Id, cancellationToken) > 0)
                return ApiResponse<bool>.Fail("This patient has bookings. Set them to Inactive instead.", HttpStatusCode.Conflict);

            patients.SoftDelete(patient);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, "Patient deleted.");
        }
    }
}
