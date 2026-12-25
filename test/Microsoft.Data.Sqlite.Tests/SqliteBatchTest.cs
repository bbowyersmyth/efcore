// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite.Properties;
using Xunit;

namespace Microsoft.Data.Sqlite;

public class SqliteBatchTest
{
    [Fact]
    public void ExecuteReader_uses_parameters_from_each_batch_command()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var batch = connection.CreateBatch();
        var first = batch.CreateBatchCommand();
        first.CommandText = "SELECT $value";
        first.Parameters.AddWithValue("$value", 11);
        batch.BatchCommands.Add(first);
        var second = batch.CreateBatchCommand();
        second.CommandText = "SELECT $value";
        second.Parameters.AddWithValue("$value", 22);
        batch.BatchCommands.Add(second);

        using var reader = batch.ExecuteReader();
        Assert.True(reader.Read());
        Assert.Equal(11L, reader.GetInt64(0));
        Assert.True(reader.NextResult());
        Assert.True(reader.Read());
        Assert.Equal(22L, reader.GetInt64(0));
        Assert.False(reader.NextResult());
    }

    [Fact]
    public void ExecuteReader_executes_multiple_statements_in_a_batch_command()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var batch = connection.CreateBatch();
        batch.BatchCommands.Add(new SqliteBatchCommand { CommandText = "SELECT 1; SELECT 2" });

        using var reader = batch.ExecuteReader();
        Assert.True(reader.Read());
        Assert.Equal(1L, reader.GetInt64(0));
        Assert.True(reader.NextResult());
        Assert.True(reader.Read());
        Assert.Equal(2L, reader.GetInt64(0));
        Assert.False(reader.NextResult());
    }

    [Fact]
    public void ExecuteNonQuery_returns_rows_affected_for_each_batch_command()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using (var setup = connection.CreateCommand())
        {
            setup.CommandText = "CREATE TABLE rows (value INTEGER)";
            setup.ExecuteNonQuery();
        }

        using var batch = connection.CreateBatch();
        var first = new SqliteBatchCommand { CommandText = "INSERT INTO rows VALUES ($value)" };
        first.Parameters.AddWithValue("$value", 1);
        batch.BatchCommands.Add(first);
        var second = new SqliteBatchCommand { CommandText = "INSERT INTO rows VALUES ($value)" };
        second.Parameters.AddWithValue("$value", 2);
        batch.BatchCommands.Add(second);

        Assert.Equal(2, batch.ExecuteNonQuery());
        Assert.Equal(1, first.RecordsAffected);
        Assert.Equal(1UL, first.Rows);
        Assert.Equal(1, second.RecordsAffected);
        Assert.Equal(1UL, second.Rows);
    }

    [Fact]
    public void Batch_command_CommandType_text_by_default()
        => Assert.Equal(CommandType.Text, new SqliteBatchCommand().CommandType);

    [Theory, InlineData(CommandType.StoredProcedure), InlineData(CommandType.TableDirect)]
    public void Batch_command_CommandType_validates_value(CommandType commandType)
    {
        var exception = Assert.Throws<ArgumentException>(() => new SqliteBatchCommand().CommandType = commandType);

        Assert.Equal(Resources.InvalidCommandType(commandType), exception.Message);
    }

    [Fact]
    public void Batch_command_can_create_parameters()
    {
        var command = new SqliteBatchCommand();

        Assert.True(command.CanCreateParameter);
        Assert.IsType<SqliteParameter>(command.CreateParameter());
    }

    [Fact]
    public void Batch_command_exposes_wide_rows_count_and_guards_records_affected_overflow()
    {
        var command = new SqliteBatchCommand();
        command.AddRowsAffected((ulong)int.MaxValue + 1, reportsAffectedRows: true);

        Assert.Equal((ulong)int.MaxValue + 1, command.Rows);
        var exception = Assert.Throws<OverflowException>(() => command.RecordsAffected);
        Assert.Equal(Resources.RecordsAffectedOverflow(nameof(SqliteBatchCommand.Rows)), exception.Message);
    }

    [Fact]
    public void Reader_updates_records_affected_for_batch_commands()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using (var setup = connection.CreateCommand())
        {
            setup.CommandText = "CREATE TABLE rows (value INTEGER)";
            setup.ExecuteNonQuery();
        }

        using var batch = connection.CreateBatch();
        var insert = new SqliteBatchCommand { CommandText = "INSERT INTO rows VALUES (1), (2)" };
        var query = new SqliteBatchCommand { CommandText = "SELECT value FROM rows" };
        batch.BatchCommands.Add(insert);
        batch.BatchCommands.Add(query);

        using (var reader = batch.ExecuteReader())
        {
            while (reader.Read()) { }
            while (reader.NextResult())
            {
                while (reader.Read()) { }
            }
        }

        Assert.Equal(2, insert.RecordsAffected);
        Assert.Equal(2UL, insert.Rows);
        Assert.Equal(-1, query.RecordsAffected);
        Assert.Equal(0UL, query.Rows);
    }

    [Fact]
    public void Reader_reports_changes_completed_before_the_current_result()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using (var setup = connection.CreateCommand())
        {
            setup.CommandText = "CREATE TABLE rows (value INTEGER)";
            setup.ExecuteNonQuery();
        }

        using var batch = connection.CreateBatch();
        var command = new SqliteBatchCommand { CommandText = "INSERT INTO rows VALUES (1); SELECT value FROM rows" };
        batch.BatchCommands.Add(command);

        using var reader = batch.ExecuteReader();
        Assert.Equal(1, reader.RecordsAffected);
        Assert.True(reader.Read());

        Assert.Equal(1, command.RecordsAffected);
    }

    [Fact]
    public void Batch_commands_execute_after_connection_reopens()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var batch = connection.CreateBatch();
        batch.BatchCommands.Add(new SqliteBatchCommand { CommandText = "SELECT 21" });

        using (var reader = batch.ExecuteReader())
        {
            Assert.True(reader.Read());
            Assert.Equal(21L, reader.GetInt64(0));
        }

        connection.Close();
        connection.Open();

        using (var reader = batch.ExecuteReader())
        {
            Assert.True(reader.Read());
            Assert.Equal(21L, reader.GetInt64(0));
        }

        connection.Close();
        connection.Open();
        using var reopenedReader = batch.ExecuteReader();
        Assert.True(reopenedReader.Read());
        Assert.Equal(21L, reopenedReader.GetInt64(0));
    }

    [Fact]
    public void Batch_properties_are_shared_with_DbBatch_properties()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var batch = new SqliteBatch();
        DbBatch dbBatch = batch;
        var command = batch.CreateBatchCommand();

        batch.Timeout = 17;
        dbBatch.Connection = connection;
        dbBatch.Transaction = transaction;
        dbBatch.BatchCommands.Add(command);

        Assert.Equal(17, batch.Timeout);
        Assert.Same(connection, batch.Connection);
        Assert.Same(transaction, batch.Transaction);
        Assert.Same(batch.BatchCommands, dbBatch.BatchCommands);
        Assert.Same(command, dbBatch.BatchCommands[0]);
        Assert.IsType<SqliteBatchCommand>(dbBatch.CreateBatchCommand());
    }

    [Fact]
    public void Prepare_caches_first_batch_command_and_clears_cache_for_different_command_text()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var batch = connection.CreateBatch();
        var first = new SqliteBatchCommand { CommandText = "SELECT $value" };
        first.Parameters.AddWithValue("$value", 1);
        var second = new SqliteBatchCommand { CommandText = "SELECT $value" };
        second.Parameters.AddWithValue("$value", 2);
        var third = new SqliteBatchCommand { CommandText = "SELECT 3" };
        batch.BatchCommands.Add(first);
        batch.BatchCommands.Add(second);
        batch.BatchCommands.Add(third);

        batch.Prepare();

        using var reader = batch.ExecuteReader();
        var preparedStatement = reader.Handle;
        Assert.True(reader.Read());
        Assert.Equal(1L, reader.GetInt64(0));

        Assert.True(reader.NextResult());
        Assert.Same(preparedStatement, reader.Handle);
        Assert.True(reader.Read());
        Assert.Equal(2L, reader.GetInt64(0));

        Assert.True(reader.NextResult());
        Assert.NotSame(preparedStatement, reader.Handle);
        Assert.True(reader.Read());
        Assert.Equal(3L, reader.GetInt64(0));
        Assert.False(reader.NextResult());
    }

    [Fact]
    public void Batch_requires_an_open_connection_to_execute_or_prepare()
    {
        using var batch = new SqliteBatch();

        Assert.Throws<InvalidOperationException>(() => batch.Prepare());
        Assert.Throws<InvalidOperationException>(() => batch.ExecuteReader());
        Assert.Throws<InvalidOperationException>(() => batch.ExecuteNonQuery());
    }

    [Fact]
    public async Task Async_methods_observe_cancellation()
    {
        using var batch = new SqliteBatch();
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => batch.ExecuteReaderAsync(cancellationSource.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => batch.ExecuteNonQueryAsync(cancellationSource.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => batch.ExecuteScalarAsync(cancellationSource.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => batch.PrepareAsync(cancellationSource.Token));
    }

    [Fact]
    public void SingleResult_returns_only_the_first_result_set()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var batch = connection.CreateBatch();
        batch.BatchCommands.Add(new SqliteBatchCommand { CommandText = "SELECT 1; SELECT 2" });
        batch.BatchCommands.Add(new SqliteBatchCommand { CommandText = "SELECT 3" });

        using var reader = batch.ExecuteReader(CommandBehavior.SingleResult);
        Assert.True(reader.Read());
        Assert.Equal(1L, reader.GetInt64(0));
        Assert.False(reader.NextResult());
    }

    [Fact]
    public void SingleRow_returns_only_the_first_row_and_result_set()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var batch = connection.CreateBatch();
        batch.BatchCommands.Add(new SqliteBatchCommand { CommandText = "SELECT 1 UNION ALL SELECT 2" });
        batch.BatchCommands.Add(new SqliteBatchCommand { CommandText = "SELECT 3" });

        using var reader = batch.ExecuteReader(CommandBehavior.SingleRow);
        Assert.True(reader.Read());
        Assert.Equal(1L, reader.GetInt64(0));
        Assert.False(reader.Read());
        Assert.False(reader.NextResult());
    }

    [Fact]
    public void ExecuteReader_error_stops_later_batch_commands()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using (var setup = connection.CreateCommand())
        {
            setup.CommandText = "CREATE TABLE rows (value INTEGER)";
            setup.ExecuteNonQuery();
        }

        using var batch = connection.CreateBatch();
        batch.BatchCommands.Add(new SqliteBatchCommand { CommandText = "SELECT 1; SELECT FROM" });
        batch.BatchCommands.Add(new SqliteBatchCommand { CommandText = "INSERT INTO rows VALUES (1)" });
        using var reader = batch.ExecuteReader();
        Assert.True(reader.Read());
        Assert.Throws<SqliteException>(() => reader.NextResult());

        using var verify = connection.CreateCommand();
        verify.CommandText = "SELECT count(*) FROM rows";
        Assert.Equal(0L, verify.ExecuteScalar());
    }

    [Fact]
    public void CloseConnection_behavior_closes_connection_when_batch_reader_is_disposed()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var batch = connection.CreateBatch();
        batch.BatchCommands.Add(new SqliteBatchCommand { CommandText = "SELECT 1" });

        using (var reader = batch.ExecuteReader(CommandBehavior.CloseConnection))
        {
            Assert.True(reader.Read());
        }

        Assert.Equal(ConnectionState.Closed, connection.State);
    }
}
