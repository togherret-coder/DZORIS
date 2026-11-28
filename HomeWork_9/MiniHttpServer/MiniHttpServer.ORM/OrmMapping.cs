using System.Data.Common;
using System.Globalization;
using System.Reflection;

namespace MiniHttpServer.ORM;

internal static class OrmMapping
{
    internal static IEnumerable<PropertyInfo> Properties(Type type) =>
        type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(property => property.GetIndexParameters().Length == 0);

    internal static Func<DbDataReader, T> CreateReader<T>(DbDataReader reader) where T : class, new()
    {
        var columns = Enumerable.Range(0, reader.FieldCount)
            .ToDictionary(reader.GetName, StringComparer.OrdinalIgnoreCase);

        var bindings = Properties(typeof(T))
            .Where(property => property.SetMethod?.IsPublic == true && columns.ContainsKey(property.Name))
            .Select(property => (Property: property, Ordinal: columns[property.Name]))
            .ToArray();

        return row =>
        {
            var entity = new T();
            foreach (var (property, ordinal) in bindings)
            {
                object? value = ConvertValue(row.GetValue(ordinal), property.PropertyType);
                property.SetValue(entity, value);
            }
            return entity;
        };
    }

    internal static object? ConvertValue(object value, Type destination)
    {
        Type? nullableType = Nullable.GetUnderlyingType(destination);
        if (value is DBNull)
        {
            if (destination.IsValueType && nullableType is null)
                throw new InvalidCastException($"SQL NULL cannot be assigned to {destination.Name}.");
            return null;
        }

        Type target = nullableType ?? destination;
        if (target.IsInstanceOfType(value))
            return value;
        if (target.IsEnum)
            return Enum.ToObject(target, Convert.ChangeType(value, Enum.GetUnderlyingType(target), CultureInfo.InvariantCulture));
        if (target == typeof(Guid) && value is string guid)
            return Guid.Parse(guid);

        return Convert.ChangeType(value, target, CultureInfo.InvariantCulture);
    }
}
