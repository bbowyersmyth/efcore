// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Data.Sqlite.Properties;

namespace Microsoft.Data.Sqlite;

/// <summary>
///     Represents a command in a <see cref="SqliteBatch" />.
/// </summary>
public sealed class SqliteBatchCommand : DbBatchCommand
{
    private string _commandText = string.Empty;
    private ulong _rows;
    private bool _reportsRecordsAffected;

    /// <summary>
    ///     Gets or sets the SQL to execute against the database.
    /// </summary>
    /// <value>The SQL to execute against the database.</value>
    [AllowNull]
    public override string CommandText
    {
        get => _commandText;
        set => _commandText = value ?? string.Empty;
    }

    /// <summary>
    ///     Gets or sets how <see cref="CommandText" /> is interpreted. Only <see cref="CommandType.Text" /> is supported.
    /// </summary>
    /// <value>The command type.</value>
    public override CommandType CommandType
    {
        get => CommandType.Text;
        set
        {
            if (value != CommandType.Text)
            {
                throw new ArgumentException(Resources.InvalidCommandType(value));
            }
        }
    }

    internal SqliteParameterCollection? _parameters;

    /// <summary>
    ///     Gets the parameters for this command.
    /// </summary>
    /// <value>The parameters for this command.</value>
    public new SqliteParameterCollection Parameters
        => _parameters ??= [];

    /// <summary>
    ///     Gets the number of rows inserted, updated, or deleted by this command. -1 for statements that do not report affected rows.
    /// </summary>
    /// <value>The number of rows affected.</value>
    public override int RecordsAffected
        => !_reportsRecordsAffected
            ? -1
            : _rows > int.MaxValue
                ? throw new OverflowException(Resources.RecordsAffectedOverflow(nameof(Rows)))
                : (int)_rows;

    /// <summary>
    ///     Gets the number of rows affected by this command.
    /// </summary>
    /// <value>The number of rows affected.</value>
    public ulong Rows
        => _rows;

    /// <summary>
    ///     Gets the parameters for this command.
    /// </summary>
    /// <value>The parameters for this command.</value>
    protected override DbParameterCollection DbParameterCollection
        => Parameters;

    /// <summary>
    ///     Creates a new parameter.
    /// </summary>
    /// <returns>The new parameter.</returns>
    public override SqliteParameter CreateParameter()
        => new();

    /// <summary>
    ///     Gets a value indicating whether this command can create parameters.
    /// </summary>
    /// <value><see langword="true" />.</value>
    public override bool CanCreateParameter
        => true;

    internal void ResetRowsAffected()
    {
        _rows = 0;
        _reportsRecordsAffected = false;
    }

    internal void AddRowsAffected(ulong rows, bool reportsAffectedRows)
    {
        _rows = checked(_rows + rows);
        _reportsRecordsAffected |= reportsAffectedRows;
    }
}
