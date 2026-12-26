using System.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MiniHttpServer.Models;

namespace MiniHttpServer.ORM.UnitTests;

[TestClass]
public class OrmContextTests
{
    [DataTestMethod]
    [DataRow("Users")]
    [DataRow("Products_2")]
    [DataRow("_Table")]
    public void IdentifierQuotesValidNames(string name)
    {
        Assert.AreEqual($"[{name}]", OrmCommands.Identifier(name));
    }

    [DataTestMethod]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("1Users")]
    [DataRow("dbo.Users")]
    [DataRow("Users]")]
    [DataRow("Users;")]
    [DataRow("Users\n")]
    public void IdentifierRejectsInvalidNames(string name)
    {
        Assert.ThrowsException<ArgumentException>(() => OrmCommands.Identifier(name));
    }

    [TestMethod]
    public void MappingUsesColumnNamesAndConvertsNumericValues()
    {
        using var table = new DataTable();
        table.Columns.Add("price", typeof(int));
        table.Columns.Add("NAME", typeof(string));
        table.Columns.Add("Id", typeof(short));
        table.Columns.Add("Unused", typeof(string));
        table.Rows.Add(25, "Pen", (short)3, "ignored");

        using var reader = table.CreateDataReader();
        var map = OrmMapping.CreateReader<Product>(reader);
        Assert.IsTrue(reader.Read());
        Product product = map(reader);
        Assert.AreEqual(3, product.Id);
        Assert.AreEqual("Pen", product.Name);
        Assert.AreEqual(25m, product.Price);
    }

    [TestMethod]
    public void MappingHandlesSqlNullAndRejectsInvalidConversions()
    {
        Assert.IsNull(OrmMapping.ConvertValue(DBNull.Value, typeof(int?)));
        Assert.IsNull(OrmMapping.ConvertValue(DBNull.Value, typeof(string)));
        Assert.ThrowsException<InvalidCastException>(() => OrmMapping.ConvertValue(DBNull.Value, typeof(int)));
        Assert.ThrowsException<FormatException>(() => OrmMapping.ConvertValue("abc", typeof(decimal)));
    }

    [TestMethod]
    public void InsertUsesParametersAndOmitsIdentity()
    {
        var user = new User { Id = 99, Name = "O'Neil", Email = "user@example.com", Age = 22 };
        using var command = OrmCommands.Insert("Users", user);
        StringAssert.StartsWith(command.CommandText, "INSERT INTO [Users] (");
        Assert.IsFalse(command.CommandText.Contains("[Id]"));
        Assert.IsFalse(command.CommandText.Contains(user.Name));
        Assert.AreEqual(3, command.Parameters.Count);
        CollectionAssert.AreEquivalent(new object[] { user.Name, user.Email, user.Age },
            command.Parameters.Cast<Microsoft.Data.SqlClient.SqlParameter>().Select(parameter => parameter.Value).ToArray());
    }

    [TestMethod]
    public void UpdateTargetsGivenIdWithoutChangingPrimaryKey()
    {
        using var command = OrmCommands.Update("Products", 7, new Product { Id = 99, Name = "Pen", Price = 4.50m });
        Assert.AreEqual("UPDATE [Products] SET [Name] = @p0, [Price] = @p1 WHERE [Id] = @id", command.CommandText);
        Assert.AreEqual(7, command.Parameters["@id"].Value);
        Assert.AreEqual(4.50m, command.Parameters["@p1"].Value);
    }

    [TestMethod]
    public void DeleteAndSelectByIdUseParameterizedPredicates()
    {
        using var delete = OrmCommands.Delete("Users", 4);
        using var select = OrmCommands.Select("Products", 6);
        Assert.AreEqual("DELETE FROM [Users] WHERE [Id] = @id", delete.CommandText);
        Assert.AreEqual(4, delete.Parameters["@id"].Value);
        Assert.AreEqual("SELECT * FROM [Products] WHERE [Id] = @id", select.CommandText);
        Assert.AreEqual(6, select.Parameters["@id"].Value);
    }

    [TestMethod]
    public void InvalidInputIsRejectedBeforeDatabaseAccess()
    {
        Assert.ThrowsException<ArgumentNullException>(() => OrmCommands.Identifier(null!));
        Assert.ThrowsException<ArgumentNullException>(() => OrmCommands.Insert("Users", null!));
        Assert.ThrowsException<ArgumentException>(() => OrmCommands.Update("Users", 1, new object()));
        Assert.ThrowsException<ArgumentException>(() => OrmCommands.Insert("Users", new { Value = new object() }));
        Assert.ThrowsException<ArgumentException>(() => new OrmContext(" "));
    }
}
