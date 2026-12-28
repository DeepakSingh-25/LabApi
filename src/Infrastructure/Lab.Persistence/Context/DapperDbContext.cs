using Lab.Application.Interfaces.IContext;
using Lab.Domain.Configurations;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using System.Data;

namespace Lab.Persistence.Context
{
    public class DapperDbContext(IOptions<ConnectionStrings> connectionStrings) : IDapperDbContext
    {
        private readonly string _connectionString = connectionStrings.Value.DefaultConnection ?? string.Empty;

        public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
    }
}
