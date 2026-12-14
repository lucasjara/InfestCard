using InfestCard.Data.Entities;

namespace InfestCard.Data.Repositories;

public sealed class CardRepository(AppDatabase database) : ICardRepository
{
    public async Task<IReadOnlyList<CardEntity>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var connection = await database.GetConnectionAsync(cancellationToken);
        return await connection.Table<CardEntity>()
            .OrderByDescending(card => card.CreatedAt)
            .ToListAsync();
    }

    public async Task<CardEntity?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        var connection = await database.GetConnectionAsync(cancellationToken);
        return await connection.FindAsync<CardEntity>(id);
    }

    public async Task UpsertAsync(CardEntity card, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentException.ThrowIfNullOrWhiteSpace(card.Id);
        cancellationToken.ThrowIfCancellationRequested();

        var connection = await database.GetConnectionAsync(cancellationToken);
        var existingCard = await connection.FindAsync<CardEntity>(card.Id);
        cancellationToken.ThrowIfCancellationRequested();

        if (existingCard is null)
        {
            await connection.InsertAsync(card);
            return;
        }

        await connection.UpdateAsync(card);
    }

    public async Task SetFavoriteAsync(
        string id,
        bool isFavorite,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        cancellationToken.ThrowIfCancellationRequested();

        var connection = await database.GetConnectionAsync(cancellationToken);
        var updatedRows = await connection.ExecuteAsync(
            "UPDATE Cards SET IsFavorite = ? WHERE Id = ?",
            isFavorite,
            id);

        if (updatedRows != 1)
        {
            throw new InvalidOperationException(
                $"No se encontró la carta con identificador '{id}'.");
        }
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        cancellationToken.ThrowIfCancellationRequested();

        var connection = await database.GetConnectionAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        await connection.DeleteAsync<CardEntity>(id);
    }
}
