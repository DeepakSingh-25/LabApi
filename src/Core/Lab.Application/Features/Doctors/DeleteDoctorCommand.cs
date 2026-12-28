using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Doctors
{
    // Soft delete — row DB mein rehti hai, purani booking use padh sakti hai
    public record DeleteDoctorCommand(Guid Id) : IRequest<ApiResponse<bool>>;

    public class DeleteDoctorCommandHandler(IDoctorRepository doctors, IBookingRepository bookings, IUnitOfWork unitOfWork)
        : IRequestHandler<DeleteDoctorCommand, ApiResponse<bool>>
    {
        public async Task<ApiResponse<bool>> Handle(DeleteDoctorCommand request, CancellationToken cancellationToken)
        {
            var doctor = await doctors.GetByIdAsync(request.Id, cancellationToken);
            if (doctor is null)
                return ApiResponse<bool>.Fail("Doctor not found. It may have been deleted.", HttpStatusCode.NotFound);

            if (await bookings.CountForDoctorAsync(doctor.Id, cancellationToken) > 0)
                return ApiResponse<bool>.Fail("This doctor has bookings. Set them to Inactive instead.", HttpStatusCode.Conflict);

            doctors.SoftDelete(doctor);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, "Doctor deleted.");
        }
    }
}
