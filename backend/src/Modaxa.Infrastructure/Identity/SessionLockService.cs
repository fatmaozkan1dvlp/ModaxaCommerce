using Modaxa.Application.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Modaxa.Application.Interfaces.Authentication;
using Modaxa.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace Modaxa.Infrastructure.Identity
{
    public class SessionLockService : ISessionLockService
    {
        private readonly AppDbContext _context;

        public SessionLockService(AppDbContext context)
        {
            _context = context;
        }

        public async Task AcquireAsync(
            Guid sessionId,
            CancellationToken cancellationToken = default)
        {
            var transaction = _context.Database.CurrentTransaction
                ?? throw new InvalidOperationException(
                    "An active transaction is required.");

            var connection = _context.Database.GetDbConnection();

            await using var command = connection.CreateCommand();

            command.Transaction = transaction.GetDbTransaction();

            command.CommandText = "sp_getapplock";

            command.CommandType = CommandType.StoredProcedure;

            command.CommandTimeout = 15;

            AddParameter(
                command,
                "@Resource",
                $"auth-session:{sessionId:N}");

            AddParameter(
                command,
                "@LockMode",
                "Exclusive");

            AddParameter(
                command,
                "@LockOwner",
                "Transaction");

            AddParameter(
                command,
                "@LockTimeout",
                5000);

            var returnParameter = command.CreateParameter();

            returnParameter.ParameterName = "@RETURN_VALUE";

            returnParameter.DbType = DbType.Int32;

            returnParameter.Direction =
                ParameterDirection.ReturnValue;

            command.Parameters.Add(returnParameter);

            await command.ExecuteNonQueryAsync(
                cancellationToken);

            var result = Convert.ToInt32(
                returnParameter.Value);

            if (result < 0)
            {
                throw new SessionLockException(
                    $"Session lock acquisition failed. Code: {result}");
            }
        }

        private static void AddParameter(
            System.Data.Common.DbCommand command,
            string name,
            object value)
        {
            var parameter = command.CreateParameter();

            parameter.ParameterName = name;

            parameter.Value = value;

            command.Parameters.Add(parameter);
        }
    }
}
