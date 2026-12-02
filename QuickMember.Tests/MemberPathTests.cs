using System;
using System.Data;
using QuickMember;
using Xunit;

namespace QuickMember.Tests;

public class MemberPathTests
{
    public sealed class Owner
    {
        public int Id { get; set; }
        public Address Home { get; set; }
        public Point Location { get; set; }
        public Point? Optional { get; set; }
    }

    public sealed class Address
    {
        public string City { get; set; }
        public int Zip { get; set; }
    }

    public struct Point
    {
        public int X { get; set; }
    }

    private static ObjectReader Reader(params Owner[] rows) =>
        ObjectReader.Create(rows, "Id", "Home.City", "Home.Zip", "Location.X", "Optional.X");

    [Fact]
    public void ReadsNestedMembers()
    {
        using var reader = Reader(new Owner { Id = 1, Home = new Address { City = "Oslo", Zip = 150 }, Location = new Point { X = 7 }, Optional = new Point { X = 9 } });

        Assert.True(reader.Read());
        Assert.Equal(1, reader.GetInt32(0));
        Assert.Equal("Oslo", reader.GetString(1));
        Assert.Equal(150, reader.GetInt32(2));
        Assert.Equal(7, reader.GetInt32(3));
        Assert.Equal(9, reader.GetInt32(4));
        Assert.Equal("Oslo", reader["Home.City"]);
    }

    [Fact]
    public void NullAlongPathReadsAsDbNull()
    {
        using var reader = Reader(new Owner { Id = 2, Home = null, Optional = null });

        Assert.True(reader.Read());
        Assert.True(reader.IsDBNull(1));
        Assert.True(reader.IsDBNull(2));
        Assert.True(reader.IsDBNull(4));
        Assert.False(reader.IsDBNull(3));

        var values = new object[5];
        Assert.Equal(5, reader.GetValues(values));
        Assert.Equal(new object[] { 2, DBNull.Value, DBNull.Value, 0, DBNull.Value }, values);
    }

    [Fact]
    public void SchemaUsesLeafTypeAndPathNullability()
    {
        using var reader = Reader();
        DataTable schema = reader.GetSchemaTable();

        Assert.Equal(typeof(string), reader.GetFieldType(1));
        Assert.Equal(typeof(int), reader.GetFieldType(2));
        Assert.False((bool)schema.Rows[0]["AllowDBNull"]);
        Assert.True((bool)schema.Rows[2]["AllowDBNull"]);
        Assert.False((bool)schema.Rows[3]["AllowDBNull"]);
        Assert.True((bool)schema.Rows[4]["AllowDBNull"]);
        Assert.Equal(2, reader.GetOrdinal("Home.Zip"));
    }

    [Fact]
    public void UnknownNestedMemberThrowsOnRead()
    {
        using var reader = ObjectReader.Create(new[] { new Owner { Home = new Address() } }, "Home.Missing");

        Assert.Equal(typeof(object), reader.GetFieldType(0));
        Assert.True(reader.Read());
        Assert.Throws<ArgumentOutOfRangeException>(() => reader.GetValue(0));
    }
}
