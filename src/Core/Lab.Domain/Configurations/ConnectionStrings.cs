namespace Lab.Domain.Configurations
{
    public class ConnectionStrings
    {
        public string? DefaultSchema { get; set; }
        public bool UseImportedSqlServerSchema { get; set; }
        // PostgreSQL (Neon), .NET format: Host=...;Database=...;Username=...;Password=...
        public string? DefaultConnection { get; set; }
    }
}
