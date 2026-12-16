using MasterMind_Server.Data;
using MasterMind_Server.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace MasterMind_Server.Repositories
{
    internal class RecordsRepository : IRecordsRepository
    {
        private const int MaxRecordsPerPlayer = 3;

        public IReadOnlyCollection<string> SaveTriesRecords(IReadOnlyDictionary<string, int> bestTriesByUsername)
        {
            if (bestTriesByUsername == null || bestTriesByUsername.Count == 0)
            {
                return new List<string>();
            }

            var savedUsernames = new List<string>();
            using (var context = new MasterMindEntities(true))
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                foreach (var entry in bestTriesByUsername)
                {
                    if (SavePlayerTries(context, entry.Key, entry.Value))
                    {
                        savedUsernames.Add(entry.Key);
                    }
                }

                transaction.Commit();
            }

            return savedUsernames;
        }

        public IReadOnlyCollection<string> SaveTimeRecords(IReadOnlyDictionary<string, int> bestSecondsByUsername)
        {
            if (bestSecondsByUsername == null || bestSecondsByUsername.Count == 0)
            {
                return new List<string>();
            }

            var savedUsernames = new List<string>();
            using (var context = new MasterMindEntities(true))
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                foreach (var entry in bestSecondsByUsername)
                {
                    if (SavePlayerTime(context, entry.Key, entry.Value))
                    {
                        savedUsernames.Add(entry.Key);
                    }
                }

                transaction.Commit();
            }

            return savedUsernames;
        }

        private static bool SavePlayerTime(MasterMindEntities context, string username, int seconds)
        {
            var player = context.Player.FirstOrDefault(candidate => candidate.username == username);
            if (player == null || player.is_guest)
            {
                return false;
            }

            var existing = context.PlayerTimeTrialRecords
                .Where(record => record.player_id == player.player_id)
                .OrderBy(record => record.rank)
                .ToList();
            var values = BuildTopTimes(existing, seconds);
            ApplyTimeValues(context, player.player_id, existing, values);
            return values.Contains(seconds);
        }

        private static List<int> BuildTopTimes(List<PlayerTimeTrialRecords> existing, int seconds)
        {
            return existing
                .Where(record => record.time_record.HasValue)
                .Select(record => record.time_record.Value)
                .Concat(new[] { seconds })
                .OrderBy(value => value)
                .Take(MaxRecordsPerPlayer)
                .ToList();
        }

        private static void ApplyTimeValues(
            MasterMindEntities context,
            int playerId,
            List<PlayerTimeTrialRecords> existing,
            List<int> values)
        {
            context.PlayerTimeTrialRecords.RemoveRange(existing);
            context.SaveChanges();
            for (int index = 0; index < values.Count; index++)
            {
                context.PlayerTimeTrialRecords.Add(new PlayerTimeTrialRecords
                {
                    player_id = playerId,
                    time_record = values[index],
                    rank = index + 1
                });
            }

            context.SaveChanges();
        }

        private static bool SavePlayerTries(MasterMindEntities context, string username, int tries)
        {
            var player = context.Player.FirstOrDefault(candidate => candidate.username == username);
            if (player == null || player.is_guest)
            {
                return false;
            }

            var existing = context.PlayerTriesRecords
                .Where(record => record.player_id == player.player_id)
                .OrderBy(record => record.rank)
                .ToList();
            var values = BuildTopValues(existing, tries);

            ApplyValues(context, player.player_id, existing, values);
            return values.Contains(tries);
        }

        private static List<int> BuildTopValues(List<PlayerTriesRecords> existing, int tries)
        {
            var values = existing
                .Where(record => record.tries_record.HasValue)
                .Select(record => record.tries_record.Value)
                .ToList();
            values.Add(tries);

            return values.OrderBy(value => value).Take(MaxRecordsPerPlayer).ToList();
        }

        private static void ApplyValues(
            MasterMindEntities context, int playerId, List<PlayerTriesRecords> existing, List<int> values)
        {
            if (existing.Count > 0)
            {
                context.PlayerTriesRecords.RemoveRange(existing);
                context.SaveChanges();
            }

            for (int index = 0; index < values.Count; index++)
            {
                context.PlayerTriesRecords.Add(new PlayerTriesRecords
                {
                    player_id = playerId,
                    tries_record = values[index],
                    rank = index + 1
                });
            }

            context.SaveChanges();
        }
    }
}
