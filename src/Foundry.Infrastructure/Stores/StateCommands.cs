using System.Data.Common;
using System.Globalization;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The statements of the stores that read and write the same rows in SQLite and PostgreSQL (<see cref="IStateDatabase"/>),
/// through ADO.NET itself, which both providers implement: Dapper.AOT takes neither a token nor a transaction, and Dapper's
/// reflection would reach Native AOT.
/// </summary>
internal static class StateCommands
{
    /// <summary>A statement with its named parameters, run in the transaction when one is given: the rows it changed.</summary>
    internal static async Task<int> ExecuteAsync(DbConnection connection, DbTransaction? transaction, string sql, CancellationToken token, params (string Name, object Value)[] parameters)
    {
        await using var command = Command(connection, transaction, sql, parameters);
        return await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
    }

    /// <summary>The number of the first column of the first row of a query, run in the transaction when one is given.</summary>
    internal static async Task<long> NumberAsync(DbConnection connection, DbTransaction? transaction, string sql, CancellationToken token, params (string Name, object Value)[] parameters)
    {
        await using var command = Command(connection, transaction, sql, parameters);
        return Convert.ToInt64(await command.ExecuteScalarAsync(token).ConfigureAwait(false), CultureInfo.InvariantCulture);
    }

    /// <summary>The texts of the first column of a query, in the order it returns them, run in the transaction when one is given.</summary>
    internal static async Task<List<string>> TextsAsync(DbConnection connection, DbTransaction? transaction, string sql, CancellationToken token, params (string Name, object Value)[] parameters)
    {
        await using var command = Command(connection, transaction, sql, parameters);
        await using var reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);
        var texts = new List<string>();
        while (await reader.ReadAsync(token).ConfigureAwait(false))
        {
            texts.Add(reader.GetString(0));
        }

        return texts;
    }

    /// <summary>The texts of the first two columns of a query, in the order it returns them.</summary>
    internal static async Task<List<(string First, string Second)>> PairsAsync(DbConnection connection, string sql, CancellationToken token, params (string Name, object Value)[] parameters)
    {
        await using var command = Command(connection, null, sql, parameters);
        await using var reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);
        var pairs = new List<(string, string)>();
        while (await reader.ReadAsync(token).ConfigureAwait(false))
        {
            pairs.Add((reader.GetString(0), reader.GetString(1)));
        }

        return pairs;
    }

    private static DbCommand Command(DbConnection connection, DbTransaction? transaction, string sql, (string Name, object Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        return command;
    }
}
