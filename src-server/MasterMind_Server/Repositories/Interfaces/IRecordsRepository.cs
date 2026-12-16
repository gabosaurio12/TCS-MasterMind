using System.Collections.Generic;

namespace MasterMind_Server.Repositories.Interfaces
{
    interface IRecordsRepository
    {
        IReadOnlyCollection<string> SaveTriesRecords(IReadOnlyDictionary<string, int> bestTriesByUsername);

        IReadOnlyCollection<string> SaveTimeRecords(IReadOnlyDictionary<string, int> bestSecondsByUsername);
    }
}
