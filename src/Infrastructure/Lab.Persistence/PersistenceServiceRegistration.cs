using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Configurations;
using Lab.Persistence.Context;
using Lab.Persistence.Repository;
using Lab.Persistence.Service;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Lab.Persistence
{
    public static class PersistenceServiceRegistration
    {
        public const string JwtKeyError =
            "Jwt:Key is a placeholder or shorter than 32 bytes. Set a real key via user-secrets or the Jwt__Key env var.";
        public const string ConnectionError =
            "ConnectionStrings:DefaultConnection is empty. Set it via user-secrets or an env var.";

        public static IServiceCollection AddPersistenceServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Configurations
            services.Configure<ConnectionStrings>(configuration.GetSection("ConnectionStrings"));
            services.AddOptions<JwtConfig>()
                .Bind(configuration.GetSection("Jwt"))
                .Validate(k => k.HasStrongKey(), JwtKeyError)
                .ValidateOnStart();
            services.Configure<SmtpConfig>(configuration.GetSection("Smtp"));
            services.Configure<AuthConfig>(configuration.GetSection("Auth"));

            // DB Context — EF Core (write) + Dapper (fast read)
            var connection = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connection)) throw new InvalidOperationException(ConnectionError);
            connection = PostgresConnectionSettings.Build(configuration.GetSection("ConnectionStrings").Get<ConnectionStrings>()!);
            services.AddDbContext<ApplicationDbContext, PostgresDbContext>(options => options
                .UseNpgsql(connection, sql => sql.EnableRetryOnFailure(maxRetryCount: 3))
                // Duplicate-key exception text (PII) EF Error level par log na kare
                .ConfigureWarnings(w => w
                    .Log((CoreEventId.SaveChangesFailed, LogLevel.Debug))
                    .Log((RelationalEventId.CommandError, LogLevel.Debug))));
            services.AddScoped<IDapperDbContext, DapperDbContext>();
            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());

            // Services
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddSingleton<IPasswordHasher, PasswordHasher>();
            services.AddScoped<IJwtTokenService, JwtTokenService>();
            services.AddScoped<IEmailSender, SmtpEmailSender>();
            // IMemoryCache khud singleton hai — isme scoped kuch inject nahi hota
            services.AddSingleton<ICaptchaService, CaptchaService>();

            // Repositories — naya repository yahan register karo
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<ICompanyRepository, CompanyRepository>();
            services.AddScoped<IOtpCodeRepository, OtpCodeRepository>();
            services.AddScoped<IPendingSignupRepository, PendingSignupRepository>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
            services.AddScoped<ITestCategoryRepository, TestCategoryRepository>();
            services.AddScoped<ILabTestRepository, LabTestRepository>();
            services.AddScoped<ITestParameterRepository, TestParameterRepository>();
            services.AddScoped<IReferenceRangeRepository, ReferenceRangeRepository>();
            services.AddScoped<IDoctorRepository, DoctorRepository>();
            services.AddScoped<IPatientRepository, PatientRepository>();
            services.AddScoped<IPackageRepository, PackageRepository>();
            services.AddScoped<IBookingRepository, BookingRepository>();
            services.AddScoped<ILabOrderRepository, LabOrderRepository>();
            services.AddScoped<ISampleRepository, SampleRepository>();
            services.AddScoped<ISettingsRepository, SettingsRepository>();
            services.AddScoped<IInventoryRepository, InventoryRepository>();
            services.AddScoped<ISupplierRepository, SupplierRepository>();
            services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();
            services.AddScoped<IInsightsRepository, InsightsRepository>();
            services.AddScoped<ILookupRepository, LookupRepository>();

            return services;
        }
    }
}
