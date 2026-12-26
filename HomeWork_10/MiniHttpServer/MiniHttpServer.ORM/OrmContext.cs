using Microsoft.Data.SqlClient;

namespace MiniHttpServer.ORM;

public sealed class OrmContext : IOrmContext
{
    private readonly string _connectionString;

    public OrmContext(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = new SqlConnectionStringBuilder(connectionString).ConnectionString;
    }

    public async Task<IReadOnlyList<T>> GetAllAsync<T>(string tableName, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = OrmCommands.Select(tableName);
        command.Connection = connection;
        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var map = OrmMapping.CreateReader<T>(reader);
        var entities = new List<T>();
        while (await reader.ReadAsync(cancellationToken))
            entities.Add(map(reader));
        return entities;
    }

    public async Task<T?> GetByIdAsync<T>(string tableName, int id, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = OrmCommands.Select(tableName, id);
        command.Connection = connection;
        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? OrmMapping.CreateReader<T>(reader)(reader) : null;
    }

    public Task<int> InsertAsync<T>(string tableName, T entity, CancellationToken cancellationToken = default)
        where T : class => ExecuteAsync(OrmCommands.Insert(tableName, entity), cancellationToken);

    public Task<int> UpdateAsync<T>(string tableName, int id, T entity, CancellationToken cancellationToken = default)
        where T : class => ExecuteAsync(OrmCommands.Update(tableName, id, entity), cancellationToken);

    public Task<int> DeleteAsync(string tableName, int id, CancellationToken cancellationToken = default) =>
        ExecuteAsync(OrmCommands.Delete(tableName, id), cancellationToken);

    private async Task<int> ExecuteAsync(SqlCommand command, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var ownedCommand = command;
        command.Connection = connection;
        await connection.OpenAsync(cancellationToken);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
