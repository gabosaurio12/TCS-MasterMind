using System;
using System.Data.SqlClient;
using System.Linq;
using System.Reflection;

namespace MasterMind_Server.Tests.TestSupport
{
    internal static class SqlExceptionFactory
    {
        private const BindingFlags NonPublicInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags NonPublicStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private const string ServerVersion = "11.0.0";
        private const string ErrorText = "servertest sql error";

        public static SqlException Create(params int[] errorNumbers)
        {
            var collection = (SqlErrorCollection)Activator.CreateInstance(typeof(SqlErrorCollection), true);
            var addMethod = typeof(SqlErrorCollection).GetMethod("Add", NonPublicInstance);
            foreach (int number in errorNumbers)
            {
                addMethod.Invoke(collection, new object[] { CreateError(number) });
            }

            var factory = typeof(SqlException).GetMethods(NonPublicStatic)
                .First(method => method.Name == "CreateException"
                    && method.GetParameters()[0].ParameterType == typeof(SqlErrorCollection));
            return (SqlException)factory.Invoke(null, BuildArguments(factory.GetParameters(), collection));
        }

        private static SqlError CreateError(int number)
        {
            var constructor = typeof(SqlError).GetConstructors(NonPublicInstance)
                .Where(candidate => candidate.GetParameters().All(
                    parameter => parameter.ParameterType != typeof(Exception)))
                .OrderBy(candidate => candidate.GetParameters().Length)
                .First();
            var arguments = constructor.GetParameters().Select(
                (parameter, index) => index == 0 ? number : DefaultFor(parameter.ParameterType, null)).ToArray();
            return (SqlError)constructor.Invoke(arguments);
        }

        private static object[] BuildArguments(ParameterInfo[] parameters, SqlErrorCollection collection)
        {
            return parameters.Select(
                (parameter, index) => index == 0 ? collection : DefaultFor(parameter.ParameterType, ServerVersion))
                .ToArray();
        }

        private static object DefaultFor(Type type, string stringValue)
        {
            if (type == typeof(string))
            {
                return stringValue ?? ErrorText;
            }

            if (type == typeof(Guid))
            {
                return Guid.NewGuid();
            }

            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }
    }
}
