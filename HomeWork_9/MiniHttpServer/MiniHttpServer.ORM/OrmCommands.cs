using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace MiniHttpServer.ORM;

internal static class OrmCommands
{
    internal static string Identifier(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!Regex.IsMatch(name, @"\A[A-Za-z_][A-Za-z0-9_]{0,127}\z"))
            throw new ArgumentException("Invalid SQL identifier.", nameof(name));
        return $"[{name}]";
    }

    internal static SqlCommand Select(string tableName, int? id = null)
    {
        string table = Identifier(tableName);
        return id.HasValue
            ? WithId($"SELECT * FROM {table} WHERE [Id] = @id", id.Value)
            : new SqlCommand($"SELECT * FROM {table}");
    }

    internal static SqlCommand Insert(string tableName, object entity) => Write(tableName, entity, null);

    internal static SqlCommand Update(string tableName, int id, object entity) => Write(tableName, entity, id);

    internal static SqlCommand Delete(string tableName, int id) =>
        WithId($"DELETE FROM {Identifier(tableName)} WHERE [Id] = @id", id);

    private static SqlCommand WithId(string sql, int id)
    {
        var command = new SqlCommand(sql);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
        return command;
    }

    private static SqlCommand Write(string tableName, object entity, int? id)
    {
        string table = Identifier(tableName);
        ArgumentNullException.ThrowIfNull(entity);
        var fields = OrmMapping.Properties(entity.GetType())
            .Where(property => property.GetMethod?.IsPublic == true && property.SetMethod?.IsPublic == true &&
                               !property.Name.Equals("Id", StringComparison.OrdinalIgnoreCase))
            .Select((property, index) => (Column: Identifier(property.Name), Parameter: $"@p{index}",
                Value: GetParameterValue(property.PropertyType, property.GetValue(entity))))
            .ToArray();

        if (fields.Length == 0)
            throw new ArgumentException("The model has no writable columns other than Id.", nameof(entity));

        SqlCommand command;
        if (id.HasValue)
        {
            string assignments = string.Join(", ", fields.Select(field => $"{field.Column} = {field.Parameter}"));
            command = WithId($"UPDATE {table} SET {assignments} WHERE [Id] = @id", id.Value);
        }
        else
        {
            string columns = string.Join(", ", fields.Select(field => field.Column));
            string parameters = string.Join(", ", fields.Select(field => field.Parameter));
            command = new SqlCommand($"INSERT INTO {table} ({columns}) VALUES ({parameters})");
        }

        foreach (var field in fields)
            command.Parameters.AddWithValue(field.Parameter, field.Value);

        return command;
    }

    private static object GetParameterValue(Type type, object? value)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type.IsEnum)
            return value is null ? DBNull.Value : Convert.ChangeType(value, Enum.GetUnderlyingType(type));

        if (type != typeof(string) && type != typeof(byte[]) && type != typeof(Guid) &&
            type != typeof(bool) && type != typeof(byte) && type != typeof(short) &&
            type != typeof(int) && type != typeof(long) && type != typeof(float) &&
            type != typeof(double) && type != typeof(decimal) && type != typeof(DateTime) &&
            type != typeof(DateTimeOffset) && type != typeof(TimeSpan))
            throw new ArgumentException($"Unsupported column type: {type.Name}.");

        return value ?? DBNull.Value;
    }
}
