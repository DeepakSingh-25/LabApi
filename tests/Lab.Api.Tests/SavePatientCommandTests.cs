using Lab.Application.Common.Exceptions;
using Lab.Application.Features.Patients;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using System.Net;

namespace Lab.Api.Tests;

// Do counter ek saath save karein: SQLite SQL Server wala error nahi deta, isliye yahan fake se
public class SavePatientCommandTests
{
    private static readonly SavePatientCommand Request =
        new("Meera", null, new DateOnly(1990, 5, 17), false, "Female", null, "9876500001", null, null, null, null, null);

    [Fact]
    public async Task NumberTakenMeanwhile_TakesTheNextOne()
    {
        var db = new FakeDb(DbIndexes.PatientNumber, failures: 2);
        var result = await new SavePatientCommandHandler(db, db, db).Handle(Request, CancellationToken.None);

        Assert.Equal(HttpStatusCode.Created, result.Code);
        Assert.Equal("PAT-1003", result.Response!.Code);
        Assert.Equal(1, db.Added);
    }

    [Fact]
    public async Task SamePersonSavedMeanwhile_IsRefused()
    {
        var db = new FakeDb(DbIndexes.PatientMobileName, failures: 1);
        var result = await new SavePatientCommandHandler(db, db, db).Handle(Request, CancellationToken.None);

        Assert.Equal(HttpStatusCode.Conflict, result.Code);
    }

    private sealed class FakeDb(string index, int failures) : IPatientRepository, IUnitOfWork, ICurrentUserService
    {
        private int next = 1001;
        private int saves;
        public int Added { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            ++saves <= failures ? throw new DuplicateKeyException(index, new InvalidOperationException()) : Task.FromResult(1);
        public Task<int> NextNumberAsync(CancellationToken cancellationToken = default) => Task.FromResult(next++);
        public Task AddAsync(Patient entity, CancellationToken cancellationToken = default)
        {
            Added++;
            return Task.CompletedTask;
        }
        public Task<Patient?> FindSameAsync(string firstName, string? lastName, string mobileNo, Guid? excludeId,
            CancellationToken cancellationToken = default) => Task.FromResult<Patient?>(null);

        public Guid? UserId => Guid.Empty;
        public string? Email => null;
        public string? Role => Roles.Owner;
        public Guid? CompanyId => Guid.Empty;

        public Task<(List<Patient> Rows, int Total)> SearchAsync(string? text, bool? isActive, int skip, int take,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Patient?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<List<Patient>> GetAllAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public void Update(Patient entity) => throw new NotSupportedException();
        public void SoftDelete(Patient entity) => throw new NotSupportedException();
    }
}
