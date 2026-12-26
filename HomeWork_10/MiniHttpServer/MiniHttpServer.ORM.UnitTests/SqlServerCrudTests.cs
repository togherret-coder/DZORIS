using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniHttpServer.Models;

namespace MiniHttpServer.ORM.UnitTests;

[TestClass]
public class SqlServerCrudTests
{
    [TestMethod]
    [TestCategory("Integration")]
    public Task UsersSupportCrud() => VerifyCrud(
        "Name NVARCHAR(100) NOT NULL, Email NVARCHAR(255) NOT NULL, Age INT NOT NULL",
        new User { Name = "O'Neil", Email = "oneil@example.com", Age = 22 },
        new User { Id = 99, Name = "Oleg", Email = "oleg@example.com", Age = 23 },
        user => user.Id,
        user => (user.Name, user.Email, user.Age));

    [TestMethod]
    [TestCategory("Integration")]
    public Task ProductsSupportCrud() => VerifyCrud(
        "Name NVARCHAR(100) NOT NULL, Price DECIMAL(10,2) NOT NULL",
        new Product { Name = "Pen", Price = 4.50m },
        new Product { Id = 99, Name = "Notebook", Price = 25.55m },
        product => product.Id,
        product => (product.Name, product.Price));

    private static async Task VerifyCrud<T, TValues>(string columns, T original, T updated,
        Func<T, int> getId, Func<T, TValues> getValues) where T : class, new()
    {
        string? connectionString = Environment.GetEnvironmentVariable("MINIHTTPSERVER_TEST_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connectionString))
            Assert.Inconclusive("Set MINIHTTPSERVER_TEST_CONNECTION_STRING to a dedicated SQL Server test database.");

        string table = $"OrmTest_{Guid.NewGuid():N}";
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var create = new SqlCommand($"CREATE TABLE [{table}] (Id INT IDENTITY PRIMARY KEY, {columns})", connection);
        await create.ExecuteNonQueryAsync();

        try
        {
            IOrmContext orm = new OrmContext(connectionString);
            Assert.AreEqual(0, (await orm.GetAllAsync<T>(table)).Count);
            Assert.AreEqual(1, await orm.InsertAsync(table, original));
            T created = (await orm.GetAllAsync<T>(table)).Single();
            int id = getId(created);
            Assert.IsTrue(id > 0);
            Assert.AreEqual(getValues(original), getValues(created));

            Assert.AreEqual(1, await orm.UpdateAsync(table, id, updated));
            T? stored = await orm.GetByIdAsync<T>(table, id);
            Assert.IsNotNull(stored);
            Assert.AreEqual(id, getId(stored));
            Assert.AreEqual(getValues(updated), getValues(stored));

            Assert.AreEqual(1, await orm.DeleteAsync(table, id));
            Assert.IsNull(await orm.GetByIdAsync<T>(table, id));
            Assert.AreEqual(0, await orm.DeleteAsync(table, id));
            Assert.AreEqual(0, (await orm.GetAllAsync<T>(table)).Count);
        }
        finally
        {
            await using var drop = new SqlCommand($"DROP TABLE [{table}]", connection);
            await drop.ExecuteNonQueryAsync();
        }
    }
}
