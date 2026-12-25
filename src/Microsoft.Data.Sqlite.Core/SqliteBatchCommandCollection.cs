// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Generic;
using System.Data.Common;
using Microsoft.Data.Sqlite.Properties;

namespace Microsoft.Data.Sqlite;

/// <summary>
///     Represents a collection of <see cref="SqliteBatchCommand" /> objects.
/// </summary>
public sealed class SqliteBatchCommandCollection : DbBatchCommandCollection, IList<SqliteBatchCommand>
{
    private readonly List<SqliteBatchCommand> _commands = [];

    /// <inheritdoc />
    public override int Count
        => _commands.Count;

    /// <inheritdoc />
    public override bool IsReadOnly
        => false;

    /// <inheritdoc />
    public override IEnumerator<DbBatchCommand> GetEnumerator()
        => _commands.GetEnumerator();

    IEnumerator<SqliteBatchCommand> IEnumerable<SqliteBatchCommand>.GetEnumerator()
        => _commands.GetEnumerator();

    /// <inheritdoc />
    public override void Add(DbBatchCommand item)
        => Add(Cast(item));

    /// <summary>
    ///     Adds a command to the collection.
    /// </summary>
    /// <param name="item">The command to add.</param>
    public void Add(SqliteBatchCommand item)
        => _commands.Add(item);

    /// <inheritdoc />
    public override void Clear()
        => _commands.Clear();

    /// <inheritdoc />
    public override bool Contains(DbBatchCommand item)
        => Contains(Cast(item));

    /// <summary>
    ///     Gets a value indicating whether the collection contains the specified command.
    /// </summary>
    /// <param name="item">The command to locate.</param>
    /// <returns><see langword="true" /> if the command is in the collection; otherwise, <see langword="false" />.</returns>
    public bool Contains(SqliteBatchCommand item)
        => _commands.Contains(item);

    /// <inheritdoc />
    public override void CopyTo(DbBatchCommand[] array, int arrayIndex)
    {
        for (var index = 0; index < _commands.Count; index++)
        {
            array[arrayIndex + index] = _commands[index];
        }
    }

    /// <summary>
    ///     Copies the collection to a typed array.
    /// </summary>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The index in the destination array at which copying begins.</param>
    public void CopyTo(SqliteBatchCommand[] array, int arrayIndex)
        => _commands.CopyTo(array, arrayIndex);

    /// <inheritdoc />
    public override int IndexOf(DbBatchCommand item)
        => IndexOf(Cast(item));

    /// <summary>
    ///     Gets the index of the specified command.
    /// </summary>
    /// <param name="item">The command to locate.</param>
    /// <returns>The index of the command, or -1 if it is not in the collection.</returns>
    public int IndexOf(SqliteBatchCommand item)
        => _commands.IndexOf(item);

    /// <inheritdoc />
    public override void Insert(int index, DbBatchCommand item)
        => Insert(index, Cast(item));

    /// <summary>
    ///     Inserts a command at the specified index.
    /// </summary>
    /// <param name="index">The zero-based index at which the command should be inserted.</param>
    /// <param name="item">The command to insert.</param>
    public void Insert(int index, SqliteBatchCommand item)
        => _commands.Insert(index, item);

    /// <inheritdoc />
    public override bool Remove(DbBatchCommand item)
        => Remove(Cast(item));

    /// <summary>
    ///     Removes the specified command from the collection.
    /// </summary>
    /// <param name="item">The command to remove.</param>
    /// <returns><see langword="true" /> if the command was removed; otherwise, <see langword="false" />.</returns>
    public bool Remove(SqliteBatchCommand item)
        => _commands.Remove(item);

    /// <inheritdoc />
    public override void RemoveAt(int index)
        => _commands.RemoveAt(index);

    /// <summary>
    ///     Gets or sets the command at the specified index.
    /// </summary>
    /// <param name="index">The zero-based index of the command.</param>
    /// <value>The command at the specified index.</value>
    public new SqliteBatchCommand this[int index]
    {
        get => _commands[index];
        set => _commands[index] = value;
    }

    SqliteBatchCommand IList<SqliteBatchCommand>.this[int index]
    {
        get => _commands[index];
        set => _commands[index] = value;
    }

    /// <summary>
    ///     Gets the command at the specified index.
    /// </summary>
    /// <param name="index">The zero-based index of the command.</param>
    /// <returns>The command at the specified index.</returns>
    protected override DbBatchCommand GetBatchCommand(int index)
        => _commands[index];

    /// <summary>
    ///     Replaces the command at the specified index.
    /// </summary>
    /// <param name="index">The zero-based index of the command.</param>
    /// <param name="batchCommand">The replacement command.</param>
    protected override void SetBatchCommand(int index, DbBatchCommand batchCommand)
        => _commands[index] = Cast(batchCommand);

    private static SqliteBatchCommand Cast(DbBatchCommand? batchCommand)
        => batchCommand as SqliteBatchCommand
            ?? throw new InvalidCastException(Resources.InvalidBatchCommandType(batchCommand, nameof(SqliteBatchCommand)));
}
