// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite.Properties;

namespace Microsoft.Data.Sqlite;

/// <summary>
///     Represents a batch of SQL statements to be executed against a SQLite database.
/// </summary>
public sealed class SqliteBatch : DbBatch
{
    private readonly SqliteCommand _command = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="SqliteBatch" /> class.
    /// </summary>
    public SqliteBatch()
    {
        BatchCommands = new SqliteBatchCommandCollection();
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="SqliteBatch" /> class.
    /// </summary>
    /// <param name="connection">The connection used by the batch.</param>
    /// <param name="transaction">The transaction within which the batch executes.</param>
    public SqliteBatch(SqliteConnection? connection, SqliteTransaction? transaction = null)
        : this()
    {
        Connection = connection;
        Transaction = transaction ?? connection?.Transaction;
    }

    /// <summary>
    ///     Gets the commands contained in the batch.
    /// </summary>
    /// <value>The collection of batch commands.</value>
    public new SqliteBatchCommandCollection BatchCommands { get; }

    /// <summary>
    ///     Gets or sets the number of seconds to wait before terminating the attempt to execute the batch.
    /// </summary>
    /// <value>The timeout, in seconds.</value>
    public override int Timeout
    {
        get => _command.CommandTimeout;
        set => _command.CommandTimeout = value;
    }

    /// <summary>
    ///     Gets or sets the connection used by the batch.
    /// </summary>
    /// <value>The connection used by the batch.</value>
    public new SqliteConnection? Connection
    {
        get => _command.Connection;
        set => _command.Connection = value;
    }

    /// <inheritdoc />
    protected override DbConnection? DbConnection
    {
        get => Connection;
        set => Connection = (SqliteConnection?)value;
    }

    /// <summary>
    ///     Gets or sets the transaction within which the batch executes.
    /// </summary>
    /// <value>The transaction within which the batch executes.</value>
    public new SqliteTransaction? Transaction
    {
        get => _command.Transaction;
        set => _command.Transaction = value;
    }

    /// <inheritdoc />
    protected override DbTransaction? DbTransaction
    {
        get => Transaction;
        set => Transaction = (SqliteTransaction?)value;
    }

    /// <inheritdoc />
    protected override DbBatchCommandCollection DbBatchCommands
        => BatchCommands;

    /// <summary>
    ///     Creates a new command to add to the batch.
    /// </summary>
    /// <returns>The new batch command.</returns>
    public new SqliteBatchCommand CreateBatchCommand()
        => new();

    /// <inheritdoc />
    protected override DbBatchCommand CreateDbBatchCommand()
        => CreateBatchCommand();

    /// <summary>
    ///     Executes the batch and returns a data reader.
    /// </summary>
    /// <param name="behavior">A description of the results and their effect on the connection.</param>
    /// <returns>The data reader.</returns>
    public new SqliteDataReader ExecuteReader(CommandBehavior behavior = CommandBehavior.Default)
        => (SqliteDataReader)base.ExecuteReader(behavior);

    /// <summary>
    ///     Executes the batch asynchronously and returns a data reader.
    /// </summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public new Task<SqliteDataReader> ExecuteReaderAsync(CancellationToken cancellationToken = default)
        => ExecuteReaderAsync(CommandBehavior.Default, cancellationToken);

    /// <summary>
    ///     Executes the batch asynchronously and returns a data reader.
    /// </summary>
    /// <param name="behavior">A description of the results and their effect on the connection.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    public new Task<SqliteDataReader> ExecuteReaderAsync(CommandBehavior behavior, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<SqliteDataReader>(cancellationToken);
        }

        try
        {
            return Task.FromResult(ExecuteReader(behavior));
        }
        catch (Exception e)
        {
            return Task.FromException<SqliteDataReader>(e);
        }
    }

    /// <inheritdoc />
    public override void Cancel()
        => _command.Cancel();

    /// <inheritdoc />
    /// <remarks>
    ///     Prepares the first batch command. Its prepared statements are reused for subsequent commands with the same SQL.
    ///     A command with different SQL clears the prepared statements.
    /// </remarks>
    public override void Prepare()
    {
        EnsureConnectionOpen(nameof(Prepare));
        if (BatchCommands.Count > 0)
        {
            _command.CommandText = BatchCommands[0].CommandText;
            _command.Prepare();
        }
    }

    /// <inheritdoc />
    public override Task PrepareAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        try
        {
            Prepare();
            return Task.CompletedTask;
        }
        catch (Exception e)
        {
            return Task.FromException(e);
        }
    }

    /// <inheritdoc />
    public override int ExecuteNonQuery()
    {
        EnsureConnectionOpen(nameof(ExecuteNonQuery));
        var reader = ExecuteReader();
        reader.Dispose();

        var recordsAffected = -1;
        for (var index = 0; index < BatchCommands.Count; index++)
        {
            var affected = BatchCommands[index].RecordsAffected;
            if (affected >= 0)
            {
                recordsAffected = checked(Math.Max(recordsAffected, 0) + affected);
            }
        }

        return recordsAffected;
    }

    /// <inheritdoc />
    public override object? ExecuteScalar()
    {
        using var reader = ExecuteReader();
        return reader.Read() ? reader.GetValue(0) : null;
    }

    /// <inheritdoc />
    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
    {
        EnsureConnectionOpen(nameof(ExecuteReader));

        for (var index = 0; index < BatchCommands.Count; index++)
        {
            BatchCommands[index].ResetRowsAffected();
        }

        var reader = new SqliteDataReader(_command, BatchCommands, behavior);
        try
        {
            reader.NextResult();
            return reader;
        }
        catch
        {
            reader.Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    public override Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<int>(cancellationToken);
        }

        try
        {
            return Task.FromResult(ExecuteNonQuery());
        }
        catch (Exception e)
        {
            return Task.FromException<int>(e);
        }
    }

    /// <inheritdoc />
    public override Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<object?>(cancellationToken);
        }

        try
        {
            return Task.FromResult(ExecuteScalar());
        }
        catch (Exception e)
        {
            return Task.FromException<object?>(e);
        }
    }

    /// <inheritdoc />
    protected override async Task<DbDataReader> ExecuteDbDataReaderAsync(
        CommandBehavior behavior,
        CancellationToken cancellationToken)
        => await ExecuteReaderAsync(behavior, cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public override void Dispose()
    {
        _command.Dispose();
        base.Dispose();
    }

    private void EnsureConnectionOpen(string methodName)
    {
        if (Connection?.State != ConnectionState.Open)
        {
            throw new InvalidOperationException(Resources.CallRequiresOpenConnection(methodName));
        }

        if (Transaction != Connection.Transaction)
        {
            throw new InvalidOperationException(
                Transaction == null
                    ? Resources.TransactionRequired
                    : Resources.TransactionConnectionMismatch);
        }

        if (Connection.Transaction?.ExternalRollback == true)
        {
            throw new InvalidOperationException(Resources.TransactionCompleted);
        }
    }

}
