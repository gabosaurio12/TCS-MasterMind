using MasterMind_Server.Exceptions;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;

namespace MasterMind_Server.Services.ErrorHelpers
{
    internal static class DbFaultClassifier
    {
        private const int TimeoutErrorNumber = -2;
        private const int NetworkPathNotFoundErrorNumber = 53;
        private const int ServerNotFoundErrorNumber = 2;
        private const int LoginFailedErrorNumber = 18456;
        private const int DatabaseUnavailableErrorNumber = 4060;
        private const int ServerShuttingDownErrorNumber = 6005;
        private const int ConnectionBrokenErrorNumber = 10054;

        private const int PrimaryKeyViolationErrorNumber = 2627;
        private const int UniqueIndexViolationErrorNumber = 2601;

        private static readonly HashSet<int> connectionErrorNumbers = new HashSet<int>
        {
            TimeoutErrorNumber,
            NetworkPathNotFoundErrorNumber,
            ServerNotFoundErrorNumber,
            LoginFailedErrorNumber,
            DatabaseUnavailableErrorNumber,
            ServerShuttingDownErrorNumber,
            ConnectionBrokenErrorNumber
        };

        private static readonly HashSet<int> uniqueViolationErrorNumbers = new HashSet<int>
        {
            PrimaryKeyViolationErrorNumber,
            UniqueIndexViolationErrorNumber
        };

        public static ErrorMessages Classify(Exception exception)
        {
            if (IsCatalogError(exception))
            {
                return ErrorMessages.CatalogError;
            }

            return SqlExceptionsIn(exception).Any(IsConnectionError)
                ? ErrorMessages.DbServerError
                : ErrorMessages.DataBaseError;
        }

        public static bool IsCatalogError(Exception exception)
        {
            return exception is InvalidOperationException
                && exception.Message == ErrorMessages.CatalogError.ToString();
        }

        public static bool IsUniqueViolation(Exception exception)
        {
            return SqlExceptionsIn(exception)
                .Any(sqlException => HasErrorNumber(sqlException, uniqueViolationErrorNumbers));
        }

        private static IEnumerable<SqlException> SqlExceptionsIn(Exception exception)
        {
            var current = exception;

            while (current != null)
            {
                if (current is SqlException sqlException)
                {
                    yield return sqlException;
                }

                current = current.InnerException;
            }
        }

        private static bool IsConnectionError(SqlException sqlException)
        {
            return HasErrorNumber(sqlException, connectionErrorNumbers);
        }

        private static bool HasErrorNumber(SqlException sqlException, ISet<int> errorNumbers)
        {
            return sqlException.Errors.Cast<SqlError>().Any(error => errorNumbers.Contains(error.Number));
        }
    }
}
