using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CivicPulse.Infrastructure.Persistence;

/// <summary>Parameterised row locks on the current EF transaction (TRD §14.2).</summary>
public sealed class MySqlRowLock : IComplaintRowLock
{
    private readonly CivicPulseDbContext _db;

    public MySqlRowLock(CivicPulseDbContext db)
    {
        _db = db;
    }

    public Task LockComplaintForUpdateAsync(long complaintId, CancellationToken cancellationToken = default)
        => LockAsync("complaints", complaintId, forUpdate: true, asComplaint: true, cancellationToken);

    public Task LockComplaintForShareAsync(long complaintId, CancellationToken cancellationToken = default)
        => LockAsync("complaints", complaintId, forUpdate: false, asComplaint: true, cancellationToken);

    public Task LockUserForUpdateAsync(long userId, CancellationToken cancellationToken = default)
        => LockAsync("users", userId, forUpdate: true, asComplaint: false, cancellationToken);

    public Task LockUserForShareAsync(long userId, CancellationToken cancellationToken = default)
        => LockAsync("users", userId, forUpdate: false, asComplaint: false, cancellationToken);

    private async Task LockAsync(
        string table,
        long id,
        bool forUpdate,
        bool asComplaint,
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
        // Table names are fixed literals from this method; id is always parameterised (EF1002 / NFR-SEC-04).
        command.CommandText = forUpdate
            ? $"SELECT id FROM `{table}` WHERE id = @id FOR UPDATE"
            : $"SELECT id FROM `{table}` WHERE id = @id FOR SHARE";

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@id";
        parameter.Value = id;
        command.Parameters.Add(parameter);

        var value = await command.ExecuteScalarAsync(cancellationToken);
        if (value is null or DBNull)
        {
            if (asComplaint)
            {
                throw new NotFoundException(ErrorCodes.ReportNotFound);
            }

            throw new ValidationException(ErrorCodes.OfficerUnknown);
        }
    }
}
