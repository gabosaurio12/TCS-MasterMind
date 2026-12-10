using System;
using System.Collections.Concurrent;
using System.Threading;

namespace MasterMind_Server.Services.ConnectionHelpers
{
    internal sealed class ConnectionGrace
    {
        private readonly TimeSpan period;
        private readonly ConcurrentDictionary<string, Timer> timersByUser =
            new ConcurrentDictionary<string, Timer>(StringComparer.OrdinalIgnoreCase);

        public ConnectionGrace(TimeSpan period)
        {
            this.period = period;
        }

        public void Start(string username, Action expired)
        {
            Cancel(username);
            var timer = new Timer(state => Expire(username, expired), null, period, Timeout.InfiniteTimeSpan);
            timersByUser[username] = timer;
        }

        public void Cancel(string username)
        {
            Timer timer;
            if (timersByUser.TryRemove(username, out timer))
            {
                timer.Dispose();
            }
        }

        private void Expire(string username, Action expired)
        {
            Cancel(username);
            expired();
        }
    }
}
