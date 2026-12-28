using Lab.Application.Features.Lookups;

namespace Lab.Application.Interfaces.IRepository
{
    public interface ILookupRepository
    {
        // companyId sirf Technicians ke liye: User par company filter apne aap nahi lagta
        Task<(List<LookupDto> Rows, int Total)> SearchAsync(LookupQuery query, Guid companyId, CancellationToken cancellationToken = default);
    }
}
