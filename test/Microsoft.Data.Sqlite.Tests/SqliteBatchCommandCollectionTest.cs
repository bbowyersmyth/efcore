// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using Microsoft.Data.Sqlite.Properties;
using Xunit;

namespace Microsoft.Data.Sqlite;

public class SqliteBatchCommandCollectionTest
{
    [Fact]
    public void Collection_supports_typed_operations()
    {
        var collection = new SqliteBatchCommandCollection();
        IList<SqliteBatchCommand> list = collection;
        var first = new SqliteBatchCommand { CommandText = "SELECT 1" };
        var second = new SqliteBatchCommand { CommandText = "SELECT 2" };
        var third = new SqliteBatchCommand { CommandText = "SELECT 3" };
        var replacement = new SqliteBatchCommand { CommandText = "SELECT 4" };

        Assert.Equal(0, collection.Count);
        Assert.False(collection.IsReadOnly);
        Assert.Empty(collection);

        collection.Add(first);
        list.Add(second);
        list.Insert(1, third);

        Assert.Equal(3, collection.Count);
        Assert.Same(first, collection[0]);
        Assert.Same(third, collection[1]);
        Assert.Same(second, list[2]);
        Assert.True(collection.Contains(third));
        Assert.False(collection.Contains(replacement));
        Assert.Equal(1, collection.IndexOf(third));
        Assert.Equal(-1, collection.IndexOf(replacement));
        Assert.Equal(new[] { first, third, second }, collection);

        var copy = new SqliteBatchCommand[5];
        copy[0] = replacement;
        collection.CopyTo(copy, 1);
        Assert.Same(replacement, copy[0]);
        Assert.Equal(new[] { first, third, second }, copy[1..4]);

        collection[1] = replacement;
        Assert.Same(replacement, list[1]);
        Assert.True(collection.Remove(replacement));
        Assert.False(collection.Remove(replacement));
        Assert.Same(second, collection[1]);
        collection.RemoveAt(0);
        Assert.Equal(new[] { second }, collection);

        collection.Clear();
        Assert.Empty(collection);
    }

    [Fact]
    public void Collection_supports_base_operations()
    {
        var collection = new SqliteBatchCommandCollection();
        DbBatchCommandCollection baseCollection = collection;
        var first = new SqliteBatchCommand { CommandText = "SELECT 1" };
        var second = new SqliteBatchCommand { CommandText = "SELECT 2" };
        var replacement = new SqliteBatchCommand { CommandText = "SELECT 3" };

        baseCollection.Add(first);
        baseCollection.Insert(0, second);

        Assert.Equal(2, baseCollection.Count);
        Assert.False(baseCollection.IsReadOnly);
        Assert.Same(second, baseCollection[0]);
        Assert.Same(first, baseCollection[1]);
        Assert.Contains(first, baseCollection);
        Assert.DoesNotContain(replacement, baseCollection);
        Assert.Equal(1, baseCollection.IndexOf(first));
        Assert.Equal(-1, baseCollection.IndexOf(replacement));
        Assert.Equal(new DbBatchCommand[] { second, first }, baseCollection);

        var copy = new DbBatchCommand[4];
        copy[0] = replacement;
        baseCollection.CopyTo(copy, 1);
        Assert.Same(replacement, copy[0]);
        Assert.Same(second, copy[1]);
        Assert.Same(first, copy[2]);

        baseCollection[1] = replacement;
        Assert.Same(replacement, collection[1]);
        Assert.True(baseCollection.Remove(replacement));
        Assert.False(baseCollection.Remove(replacement));
        baseCollection.RemoveAt(0);
        Assert.Empty(baseCollection);

        baseCollection.Add(first);
        baseCollection.Clear();
        Assert.Empty(collection);
    }

    [Fact]
    public void Base_collection_rejects_commands_of_other_types_and_null()
    {
        DbBatchCommandCollection collection = new SqliteBatchCommandCollection();
        var other = new OtherBatchCommand();
        DbBatchCommand? nullCommand = null;

        var exception = Assert.Throws<InvalidCastException>(() => collection.Add(other));
        Assert.Equal(Resources.InvalidBatchCommandType(other, nameof(SqliteBatchCommand)), exception.Message);
        Assert.Throws<InvalidCastException>(() => collection.Contains(other));
        Assert.Throws<InvalidCastException>(() => collection.IndexOf(other));
        Assert.Throws<InvalidCastException>(() => collection.Insert(0, other));
        Assert.Throws<InvalidCastException>(() => collection.Remove(other));
        Assert.Throws<InvalidCastException>(() => collection[0] = other);
        exception = Assert.Throws<InvalidCastException>(() => collection.Add(nullCommand!));
        Assert.Equal(Resources.InvalidBatchCommandType(nullCommand, nameof(SqliteBatchCommand)), exception.Message);
        Assert.Throws<InvalidCastException>(() => collection.Contains(nullCommand!));
        Assert.Throws<InvalidCastException>(() => collection.IndexOf(nullCommand!));
        Assert.Throws<InvalidCastException>(() => collection.Insert(0, nullCommand!));
        Assert.Throws<InvalidCastException>(() => collection.Remove(nullCommand!));
        Assert.Throws<InvalidCastException>(() => collection[0] = nullCommand!);
    }

    [Fact]
    public void Collection_throws_for_out_of_range_indexes()
    {
        var collection = new SqliteBatchCommandCollection();
        var command = new SqliteBatchCommand();

        Assert.Throws<ArgumentOutOfRangeException>(() => collection.Insert(-1, command));
        Assert.Throws<ArgumentOutOfRangeException>(() => collection.Insert(1, command));
        Assert.Throws<ArgumentOutOfRangeException>(() => collection.RemoveAt(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = collection[0]);
        Assert.Throws<ArgumentOutOfRangeException>(() => collection[0] = command);
        Assert.Throws<ArgumentOutOfRangeException>(() => ((DbBatchCommandCollection)collection)[0] = command);
    }

    private sealed class OtherBatchCommand : DbBatchCommand
    {
        public override string CommandText { get; set; } = string.Empty;
        public override CommandType CommandType { get; set; }
        protected override DbParameterCollection DbParameterCollection => throw new NotSupportedException();
        public override DbParameter CreateParameter() => throw new NotSupportedException();
        public override bool CanCreateParameter => false;
        public override int RecordsAffected => -1;
    }
}
