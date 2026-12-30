namespace Lab.Application.Common.Exceptions
{
    // Unique index tootne par (PostgreSQL 23505) Persistence ye throw karta hai
    public sealed class DuplicateKeyException(string? indexName, Exception inner)
        : Exception("Duplicate key.", inner)
    {
        public string? IndexName { get; } = indexName;
    }
}
