using System.Data;

namespace Lab.Application.Interfaces.IContext
{
    // Dapper (read side)
    public interface IDapperDbContext
    {
        IDbConnection CreateConnection();
    }
}
