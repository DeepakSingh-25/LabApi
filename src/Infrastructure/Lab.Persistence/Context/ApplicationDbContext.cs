using Lab.Application.Common.Exceptions;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Configurations;
using Lab.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Linq.Expressions;

namespace Lab.Persistence.Context
{
    public class ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        IOptions<ConnectionStrings> connectionStrings,
        ICurrentUserService currentUser)
        : DbContext(options), IUnitOfWork
    {
        // Repository ise tab hataati hai jab delete hui rows bhi ginni hon (jaise patient ka number)
        internal const string SoftDeleteFilter = "SoftDelete";
        private const string CompanyFilter = "Company";

        private readonly ConnectionStrings _connectionStrings = connectionStrings.Value;

        // Query filter isi property ko padhta hai, isliye har request apni company dekhti hai (model cache hota hai, value nahi)
        private Guid? CurrentCompanyId => currentUser.CompanyId;

        public DbSet<User> Users => Set<User>();
        public DbSet<Company> Companies => Set<Company>();
        public DbSet<OtpCode> OtpCodes => Set<OtpCode>();
        public DbSet<PendingSignup> PendingSignups => Set<PendingSignup>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<TestCategory> TestCategories => Set<TestCategory>();
        public DbSet<LabTest> LabTests => Set<LabTest>();
        public DbSet<TestParameter> TestParameters => Set<TestParameter>();
        public DbSet<ReferenceRange> ReferenceRanges => Set<ReferenceRange>();
        public DbSet<Doctor> Doctors => Set<Doctor>();
        public DbSet<Patient> Patients => Set<Patient>();
        public DbSet<Package> Packages => Set<Package>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<TestOrder> TestOrders => Set<TestOrder>();
        public DbSet<TestResult> TestResults => Set<TestResult>();
        public DbSet<Retest> Retests => Set<Retest>();
        public DbSet<Sample> Samples => Set<Sample>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<LabSettings> LabSettings => Set<LabSettings>();
        public DbSet<ReportTemplate> ReportTemplates => Set<ReportTemplate>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
        public DbSet<Supplier> Suppliers => Set<Supplier>();
        public DbSet<StockBatch> StockBatches => Set<StockBatch>();
        public DbSet<StockMovement> StockMovements => Set<StockMovement>();
        public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            if (!string.IsNullOrWhiteSpace(_connectionStrings.DefaultSchema))
                builder.HasDefaultSchema(_connectionStrings.DefaultSchema);

            // Configurations/ folder ki saari IEntityTypeConfiguration apne aap lagti hain
            builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

            // Soft-deleted rows har query se apne aap hat jaati hain
            foreach (var entityType in builder.Model.GetEntityTypes()
                         .Where(t => typeof(BaseEntity).IsAssignableFrom(t.ClrType)))
            {
                var param = Expression.Parameter(entityType.ClrType, "e");
                var body = Expression.Equal(Expression.Property(param, nameof(BaseEntity.IsDeleted)), Expression.Constant(false));
                builder.Entity(entityType.ClrType).HasQueryFilter(SoftDeleteFilter, Expression.Lambda(body, param));
            }

            // ICompanyOwned rows sirf apni company ko dikhti hain; company pata na ho to kuch nahi dikhta
            foreach (var entityType in builder.Model.GetEntityTypes()
                         .Where(t => typeof(ICompanyOwned).IsAssignableFrom(t.ClrType)).ToList())
            {
                var param = Expression.Parameter(entityType.ClrType, "e");
                var body = Expression.Equal(
                    Expression.Convert(Expression.Property(param, nameof(ICompanyOwned.CompanyId)), typeof(Guid?)),
                    Expression.Property(Expression.Constant(this, typeof(ApplicationDbContext)), nameof(CurrentCompanyId)));
                builder.Entity(entityType.ClrType).HasQueryFilter(CompanyFilter, Expression.Lambda(body, param));
            }
        }

        // Doosri company ka data likhne se rokta hai. Aisa hona code ki galti hai, isliye exception
        private void ApplyCompanyOwnership()
        {
            foreach (var entry in ChangeTracker.Entries<ICompanyOwned>()
                         .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                var companyId = entry.Property(x => x.CompanyId);
                if (entry.State == EntityState.Added && companyId.CurrentValue == Guid.Empty && CurrentCompanyId is { } mine)
                    companyId.CurrentValue = mine;

                if (companyId.CurrentValue == Guid.Empty)
                    throw new InvalidOperationException($"{entry.Metadata.ClrType.Name} cannot be saved without a company.");
                if (entry.State != EntityState.Added && companyId.OriginalValue != companyId.CurrentValue)
                    throw new InvalidOperationException($"{entry.Metadata.ClrType.Name} cannot be moved to another company.");

                // Login ke bina (jaise signup) company code khud deta hai; login ke saath sirf apni
                if (currentUser.UserId is not null && companyId.CurrentValue != CurrentCompanyId)
                    throw new InvalidOperationException($"{entry.Metadata.ClrType.Name} belongs to another company.");
            }
        }

        // Audit columns (CreatedBy / ModifiedBy) apne aap bharte hain
        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            AuditTrail.Write(ChangeTracker, currentUser);
            ApplyCompanyOwnership();

            var who = currentUser.Email ?? "system";
            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreatedOn = DateTime.UtcNow;
                    entry.Entity.CreatedBy ??= who;
                }
                else if (entry.State == EntityState.Modified)
                {
                    entry.Entity.ModifiedOn = DateTime.UtcNow;
                    entry.Entity.ModifiedBy = who;
                }
            }

            try
            {
                return await base.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                throw new ConcurrentChangeException(ex);
            }
            // Unique index toota (2601 / 2627) -> DuplicateKeyException, handler 409 banata hai
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 } sql)
            {
                throw new DuplicateKeyException(SqlExceptionParser.GetIndexName(sql.Number, sql.Message), ex);
            }
        }
    }
}
