using Lab.Domain.Configurations;
using Lab.Persistence.Service;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Options;

namespace Lab.Persistence.Context
{
    // Sirf `dotnet ef migrations` ke liye. Jaan-boojhkar asli connection nahi: yahan se koi database badal nahi sakta
    public class PostgresDbContextFactory : IDesignTimeDbContextFactory<PostgresDbContext>
    {
        public PostgresDbContext CreateDbContext(string[] args) => new(
            new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql("Host=design-time-only.invalid").Options,
            Options.Create(new ConnectionStrings()),
            new CurrentUserService(new HttpContextAccessor()));
    }
}
