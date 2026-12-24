using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>Parameterised row locks on the current EF transaction (TRD §14.2).</summary>
public sealed class MySqlRowLock : IRowLock
{
    private const string ComplaintForUpdateSql = "SELECT id FROM `complaints` WHERE id = @id FOR UPDATE";
    private const string ComplaintForShareSql = "SELECT id FROM `complaints` WHERE id = @id FOR SHARE";
    private const string UserForUpdateSql = "SELECT id FROM `users` WHERE id = @id FOR UPDATE";
    private const string UserForShareSql = "SELECT id FROM `users` WHERE id = @id FOR SHARE";

    private readonly CivicPulseDbContext _db;

    public MySqlRowLock(CivicPulseDbContext db)
    {
        _db = db;
    }

    public async Task LockComplaintForUpdateAsync(long complaintId, CancellationToken cancellationToken = default)
    {
        if (!await TryLockAsync(ComplaintForUpdateSql, complaintId, cancellationToken))
        {
            throw new NotFoundException(ErrorCodes.ReportNotFound);
        }
    }

    public async Task LockComplaintForShareAsync(long complaintId, CancellationToken cancellationToken = default)
    {
        if (!await TryLockAsync(ComplaintForShareSql, complaintId, cancellationToken))
        {
            throw new NotFoundException(ErrorCodes.ReportNotFound);
        }
    }

    public Task<bool> TryLockUserForUpdateAsync(long userId, CancellationToken cancellationToken = default) =>
        TryLockAsync(UserForUpdateSql, userId, cancellationToken);

    public Task<bool> TryLockUserForShareAsync(long userId, CancellationToken cancellationToken = default) =>
        TryLockAsync(UserForShareSql, userId, cancellationToken);

    private async Task<bool> TryLockAsync(
        string sql,
        long id,
        CancellationToken cancellationToken)
    {
        if (_db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Row locks require an open ITransactionRunner transaction.");
        }

        var connection = _db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await _db.Database.OpenConnectionAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.Transaction = _db.Database.CurrentTransaction.GetDbTransaction();
        // SQL text is a fixed literal from this class; id is always parameterised (EF1002 / NFR-SEC-04).
        command.CommandText = sql;

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@id";
        parameter.Value = id;
        command.Parameters.Add(parameter);

        var value = await command.ExecuteScalarAsync(cancellationToken);
        return value is not null and not DBNull;
    }
}
