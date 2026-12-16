using MasterMind_Server.Exceptions;
using MasterMind_Server.Services.ErrorHelpers;
using MasterMind_Server.Tests.TestSupport;
using NUnit.Framework;
using System;
using System.Data.Entity.Core;
using System.Data.SqlClient;

namespace MasterMind_Server.Tests
{
    [TestFixture]
    public class DbFaultClassifierTests
    {
        private const string Failure = "failure";
        private const int NonConnectionError = 547;
        private const int ChainDepth = 50;

        [Test]
        public void TestClassifyEntityExceptionWithoutSqlErrorReturnsDataBaseError()
        {
            var exception = new EntityException("failure", new InvalidOperationException());

            ErrorMessages result = DbFaultClassifier.Classify(exception);

            Assert.That(result.ToString(), Is.EqualTo(ErrorMessages.DataBaseError.ToString()));
        }

        [Test]
        public void TestIsUniqueViolationWithoutSqlErrorReturnsFalse()
        {
            var exception = new EntityException("failure", new InvalidOperationException());

            bool result = DbFaultClassifier.IsUniqueViolation(exception);

            Assert.That(result, Is.False);
        }

        [Test]
        public void TestClassifyTimeoutErrorReturnsDbServerError()
        {
            var exception = SqlExceptionFactory.Create(-2);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DbServerError));
        }

        [Test]
        public void TestClassifyNetworkPathNotFoundErrorReturnsDbServerError()
        {
            var exception = SqlExceptionFactory.Create(53);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DbServerError));
        }

        [Test]
        public void TestClassifyServerNotFoundErrorReturnsDbServerError()
        {
            var exception = SqlExceptionFactory.Create(2);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DbServerError));
        }

        [Test]
        public void TestClassifyLoginFailedErrorReturnsDbServerError()
        {
            var exception = SqlExceptionFactory.Create(18456);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DbServerError));
        }

        [Test]
        public void TestClassifyDatabaseUnavailableErrorReturnsDbServerError()
        {
            var exception = SqlExceptionFactory.Create(4060);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DbServerError));
        }

        [Test]
        public void TestClassifyServerShuttingDownErrorReturnsDbServerError()
        {
            var exception = SqlExceptionFactory.Create(6005);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DbServerError));
        }

        [Test]
        public void TestClassifyConnectionBrokenErrorReturnsDbServerError()
        {
            var exception = SqlExceptionFactory.Create(10054);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DbServerError));
        }

        [Test]
        public void TestClassifyNeighbourNumber1ReturnsDataBaseError()
        {
            var exception = SqlExceptionFactory.Create(1);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DataBaseError));
        }

        [Test]
        public void TestClassifyNeighbourNumber3ReturnsDataBaseError()
        {
            var exception = SqlExceptionFactory.Create(3);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DataBaseError));
        }

        [Test]
        public void TestClassifyNeighbourNumber52ReturnsDataBaseError()
        {
            var exception = SqlExceptionFactory.Create(52);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DataBaseError));
        }

        [Test]
        public void TestClassifyNeighbourNumber54ReturnsDataBaseError()
        {
            var exception = SqlExceptionFactory.Create(54);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DataBaseError));
        }

        [Test]
        public void TestClassifyNeighbourNumber4059ReturnsDataBaseError()
        {
            var exception = SqlExceptionFactory.Create(4059);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DataBaseError));
        }

        [Test]
        public void TestClassifyNeighbourNumber4061ReturnsDataBaseError()
        {
            var exception = SqlExceptionFactory.Create(4061);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DataBaseError));
        }

        [Test]
        public void TestClassifyNeighbourNumber18455ReturnsDataBaseError()
        {
            var exception = SqlExceptionFactory.Create(18455);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DataBaseError));
        }

        [Test]
        public void TestClassifyNeighbourNumber18457ReturnsDataBaseError()
        {
            var exception = SqlExceptionFactory.Create(18457);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DataBaseError));
        }

        [Test]
        public void TestClassifyNeighbourNumberMinusOneReturnsDataBaseError()
        {
            var exception = SqlExceptionFactory.Create(-1);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DataBaseError));
        }

        [Test]
        public void TestClassifyNeighbourNumberZeroReturnsDataBaseError()
        {
            var exception = SqlExceptionFactory.Create(0);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DataBaseError));
        }

        [Test]
        public void TestClassifyNullReturnsDataBaseError()
        {
            Assert.That(DbFaultClassifier.Classify(null), Is.EqualTo(ErrorMessages.DataBaseError));
        }

        [Test]
        public void TestClassifyGenericExceptionReturnsDataBaseError()
        {
            var exception = new InvalidOperationException();

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DataBaseError));
        }

        [Test]
        public void TestClassifyConnectionErrorOneLevelDeepReturnsDbServerError()
        {
            var exception = new EntityException(Failure, SqlExceptionFactory.Create(53));

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DbServerError));
        }

        [Test]
        public void TestClassifyConnectionErrorThreeLevelsDeepReturnsDbServerError()
        {
            var exception = NestInThreeLevels(SqlExceptionFactory.Create(53));

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DbServerError));
        }

        [Test]
        public void TestClassifyConnectionErrorAmongOtherErrorsReturnsDbServerError()
        {
            var exception = SqlExceptionFactory.Create(NonConnectionError, 53, NonConnectionError);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DbServerError));
        }

        [Test]
        public void TestClassifyRepeatedConnectionErrorReturnsDbServerError()
        {
            var exception = SqlExceptionFactory.Create(53, 53, 53);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DbServerError));
        }

        [Test]
        public void TestClassifyUniqueViolationOnlyReturnsDataBaseError()
        {
            var exception = SqlExceptionFactory.Create(2601);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.DataBaseError));
        }

        [Test]
        public void TestClassifyCatalogErrorReturnsCatalogError()
        {
            var exception = new InvalidOperationException(ErrorMessages.CatalogError.ToString());

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(ErrorMessages.CatalogError));
        }

        [Test]
        public void TestIsCatalogErrorWithOtherMessageReturnsFalse()
        {
            var exception = new InvalidOperationException(ErrorMessages.RoomNotFound.ToString());

            Assert.That(DbFaultClassifier.IsCatalogError(exception), Is.False);
        }

        [Test]
        public void TestClassifyDoesNotModifyInputException()
        {
            var exception = SqlExceptionFactory.Create(53);
            DbFaultClassifier.Classify(exception);

            Assert.That(exception.Errors.Count, Is.EqualTo(1));
        }

        [Test]
        public void TestClassifyCalledTwiceReturnsSameResult()
        {
            var exception = SqlExceptionFactory.Create(53);
            var first = DbFaultClassifier.Classify(exception);

            Assert.That(DbFaultClassifier.Classify(exception), Is.EqualTo(first));
        }

        [Test]
        public void TestClassifyLongInnerChainDoesNotThrow()
        {
            var exception = BuildLongChain();

            Assert.DoesNotThrow(() => DbFaultClassifier.Classify(exception));
        }

        [Test]
        public void TestIsUniqueViolationUniqueIndexReturnsTrue()
        {
            var exception = SqlExceptionFactory.Create(2601);

            Assert.That(DbFaultClassifier.IsUniqueViolation(exception), Is.True);
        }

        [Test]
        public void TestIsUniqueViolationPrimaryKeyReturnsTrue()
        {
            var exception = SqlExceptionFactory.Create(2627);

            Assert.That(DbFaultClassifier.IsUniqueViolation(exception), Is.True);
        }

        [Test]
        public void TestIsUniqueViolationNeighbourNumber2600ReturnsFalse()
        {
            var exception = SqlExceptionFactory.Create(2600);

            Assert.That(DbFaultClassifier.IsUniqueViolation(exception), Is.False);
        }

        [Test]
        public void TestIsUniqueViolationNeighbourNumber2602ReturnsFalse()
        {
            var exception = SqlExceptionFactory.Create(2602);

            Assert.That(DbFaultClassifier.IsUniqueViolation(exception), Is.False);
        }

        [Test]
        public void TestIsUniqueViolationNeighbourNumber2626ReturnsFalse()
        {
            var exception = SqlExceptionFactory.Create(2626);

            Assert.That(DbFaultClassifier.IsUniqueViolation(exception), Is.False);
        }

        [Test]
        public void TestIsUniqueViolationNeighbourNumber2628ReturnsFalse()
        {
            var exception = SqlExceptionFactory.Create(2628);

            Assert.That(DbFaultClassifier.IsUniqueViolation(exception), Is.False);
        }

        [Test]
        public void TestIsUniqueViolationNeighbourNumberZeroReturnsFalse()
        {
            var exception = SqlExceptionFactory.Create(0);

            Assert.That(DbFaultClassifier.IsUniqueViolation(exception), Is.False);
        }

        [Test]
        public void TestIsUniqueViolationNullReturnsFalse()
        {
            Assert.That(DbFaultClassifier.IsUniqueViolation(null), Is.False);
        }

        [Test]
        public void TestIsUniqueViolationConnectionErrorReturnsFalse()
        {
            var exception = SqlExceptionFactory.Create(53);

            Assert.That(DbFaultClassifier.IsUniqueViolation(exception), Is.False);
        }

        [Test]
        public void TestIsUniqueViolationNestedReturnsTrue()
        {
            var exception = NestInThreeLevels(SqlExceptionFactory.Create(2627));

            Assert.That(DbFaultClassifier.IsUniqueViolation(exception), Is.True);
        }

        [Test]
        public void TestIsUniqueViolationAmongOtherErrorsReturnsTrue()
        {
            var exception = SqlExceptionFactory.Create(NonConnectionError, 2601, 53);

            Assert.That(DbFaultClassifier.IsUniqueViolation(exception), Is.True);
        }

        [Test]
        public void TestIsUniqueViolationRepeatedErrorReturnsTrue()
        {
            var exception = SqlExceptionFactory.Create(2601, 2601);

            Assert.That(DbFaultClassifier.IsUniqueViolation(exception), Is.True);
        }

        [Test]
        public void TestIsUniqueViolationLongInnerChainDoesNotThrow()
        {
            var exception = BuildLongChain();

            Assert.DoesNotThrow(() => DbFaultClassifier.IsUniqueViolation(exception));
        }

        private static Exception NestInThreeLevels(SqlException sqlException)
        {
            var update = new InvalidOperationException(Failure, sqlException);
            var wrapper = new InvalidOperationException(Failure, update);
            return new EntityException(Failure, wrapper);
        }

        private static Exception BuildLongChain()
        {
            Exception exception = SqlExceptionFactory.Create(NonConnectionError);
            for (int level = 0; level < ChainDepth; level++)
            {
                exception = new InvalidOperationException(Failure, exception);
            }

            return exception;
        }
    }
}
