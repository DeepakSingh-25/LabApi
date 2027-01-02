using Lab.Application.Interfaces.IContext;
using Lab.Domain.Configurations;
using Microsoft.Extensions.Options;
using Npgsql;
using System.Data;

namespace Lab.Persistence.Context
{
    public class DapperDbContext(IOptions<ConnectionStrings> connectionStrings) : IDapperDbContext
    {
        private readonly string _connectionString = PostgresConnectionSettings.Build(connectionStrings.Value);

        public IDbConnection CreateConnection() => new NpgsqlConnection(_connectionString);
    }
}
