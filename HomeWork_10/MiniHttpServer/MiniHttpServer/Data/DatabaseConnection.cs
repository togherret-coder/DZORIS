using MiniHttpServer.Models;
using Microsoft.Data.SqlClient;

namespace MiniHttpServer.Data
{
    public class DatabaseConnection
    {
        private readonly string _connectionString;

        public DatabaseConnection(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<bool> TestConnectionAsync()
        {
            await using var connection =
                new SqlConnection(_connectionString);

            await connection.OpenAsync();

            return connection.State ==
                System.Data.ConnectionState.Open;
        }

        public async Task<int> GetUsersCountAsync()
        {
            await using var connection =
                new SqlConnection(_connectionString);

            await connection.OpenAsync();

            const string sql = "SELECT COUNT(*) FROM Users";

            await using var command =
                new SqlCommand(sql, connection);

            object? result = await command.ExecuteScalarAsync();

            return Convert.ToInt32(result);
        }

        public async Task<List<User>> GetUsersAsync()
        {
            var users = new List<User>();

            await using var connection =
                new SqlConnection(_connectionString);

            await connection.OpenAsync();

            const string sql = "SELECT Id, Name, Email, Age FROM Users";

            await using var command =
                new SqlCommand(sql, connection);

            await using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var user = new User
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Email = reader.GetString(2),
                    Age = reader.GetInt32(3)
                };

                users.Add(user);
            }

            return users;
        }

    }
}
