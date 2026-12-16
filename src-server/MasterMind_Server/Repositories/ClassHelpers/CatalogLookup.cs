using log4net;
using MasterMind_Server.Exceptions;
using MasterMind_Server.Services.MatchHelpers;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MasterMind_Server.Repositories.ClassHelpers
{
    internal static class CatalogLookup
    {
        internal static readonly string[] GameModes = { TimeTrialRules.TimeTrialGameMode, "Tries" };
        internal static readonly string[] Difficulties = { "Easy", "Normal", "Hard", "Enigma" };

        private static readonly ILog logger = LogManager.GetLogger(typeof(CatalogLookup));

        internal static TEntry Require<TEntry>(TEntry entry, string catalog, string value) where TEntry : class
        {
            if (entry == null)
            {
                Fail(catalog, value);
            }

            return entry;
        }

        internal static void RequireKnownName(string catalog, string name, IEnumerable<string> knownNames)
        {
            if (!knownNames.Contains(name))
            {
                Fail(catalog, name);
            }
        }

        internal static bool IsKnownValue(string value, IEnumerable<string> knownValues)
        {
            return !string.IsNullOrWhiteSpace(value) && knownValues.Contains(value.Trim());
        }

        private static void Fail(string catalog, string value)
        {
            logger.ErrorFormat("Catalog {0} has no valid entry for value '{1}'.", catalog, value);
            throw new InvalidOperationException(ErrorMessages.CatalogError.ToString());
        }
    }
}
