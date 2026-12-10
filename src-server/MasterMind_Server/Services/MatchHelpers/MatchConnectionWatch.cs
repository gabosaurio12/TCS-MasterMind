using log4net;
using MasterMind_Server.Services.ConnectionHelpers;
using MasterMind_Server.Services.PlayerHelpers;
using System;
using System.Data.Entity.Core;
using System.Data.SqlClient;

namespace MasterMind_Server.Services.MatchHelpers
{
    internal static class MatchConnectionWatch
    {
        private static readonly ILog logger = LogManager.GetLogger(typeof(MatchConnectionWatch));
        private static readonly ConnectionGrace grace = new ConnectionGrace(TimeSpan.FromSeconds(10));

        public static void Start(string username)
        {
            grace.Start(username, () => Expire(username));
        }

        public static void Cancel(string username)
        {
            grace.Cancel(username);
        }

        private static void Expire(string username)
        {
            if (!MatchCallbackRegistry.IsSubscribed(username))
            {
                try
                {
                    new PlayerExitHandler().LeaveAfterConnectionLost(username);
                }
                catch (EntityException ex)
                {
                    logger.Error(ex);
                }
                catch (SqlException ex)
                {
                    logger.Error(ex);
                }
            }
        }
    }
}
