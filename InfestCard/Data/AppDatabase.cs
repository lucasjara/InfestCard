using SQLite;
using InfestCard.Data.Entities;

namespace InfestCard.Data;

public sealed class AppDatabase
{
    private readonly SQLiteAsyncConnection connection;
    private readonly SemaphoreSlim initializationLock = new(1, 1);
    private bool isInitialized;

    public AppDatabase()
    {
        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "infestcard.db3");
        connection = new SQLiteAsyncConnection(databasePath);
    }

    public async Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (isInitialized)
        {
            return connection;
        }

        await initializationLock.WaitAsync(cancellationToken);
        try
        {
            if (!isInitialized)
            {
                await connection.ExecuteAsync("PRAGMA journal_mode=WAL;");
                await connection.CreateTableAsync<CardEntity>();
                await connection.ExecuteAsync(
                    "CREATE INDEX IF NOT EXISTS IX_Cards_Type ON Cards(Type);");
                await connection.ExecuteAsync(
                    "CREATE INDEX IF NOT EXISTS IX_Cards_CreatedAt ON Cards(CreatedAt);");

                var columns = await connection.GetTableInfoAsync("Cards");
                if (!columns.Any(column =>
                        string.Equals(
                            column.Name,
                            nameof(CardEntity.IsFavorite),
                            StringComparison.OrdinalIgnoreCase)))
                {
                    await connection.ExecuteAsync(
                        "ALTER TABLE Cards ADD COLUMN IsFavorite INTEGER NOT NULL DEFAULT 0");
                }

                isInitialized = true;
            }
        }
        finally
        {
            initializationLock.Release();
        }

        return connection;
    }
}
