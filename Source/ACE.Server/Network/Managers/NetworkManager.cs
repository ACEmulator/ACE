using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using ACE.Common;
using ACE.Common.Logging;
using ACE.Networking.Common.Packets;
using ACE.Networking.Server;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Network.Handlers;
using ACE.Server.Network.Enum;

namespace ACE.Server.Network.Managers
{
    public static class NetworkManager
    {
        private static readonly ILogger log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        // Hard coded server Id, this will need to change if we move to multi-process or multi-server model
        public const ushort ServerId = 0xB;

        /// <summary>
        /// Seconds until a session will timeout. 
        /// Raising this value allows connections to remain active for a longer period of time. 
        /// </summary>
        /// <remarks>
        /// If you're experiencing network dropouts or frequent disconnects, try increasing this value.
        /// </remarks>
        public static uint DefaultSessionTimeout = ConfigManager.Config.Server.Network.DefaultSessionTimeout;

        private static readonly ReaderWriterLockSlim sessionLock = new ReaderWriterLockSlim();
        private static readonly Session[] sessionMap = new Session[ConfigManager.Config.Server.Network.MaximumAllowedSessions];

        /// <summary>
        /// Handles ClientMessages in InboundMessageManager
        /// </summary>
        public static readonly ActionQueue InboundMessageQueue = new ActionQueue();

        /// <summary>
        /// One for each configured host
        /// </summary>
        private static NetworkServer[] servers = Array.Empty<NetworkServer>();

        /// <summary>
        /// Starts listening on each configured host, on the configured port and on the port after it.
        /// </summary>
        public static void Initialize()
        {
            var network = ConfigManager.Config.Server.Network;

            var hosts = new List<IPAddress>();

            try
            {
                foreach (var split in network.Host.Split(","))
                    hosts.Add(IPAddress.Parse(split));
            }
            catch (Exception ex)
            {
                log.LogError("Unable to use {Host} as host due to: {Ex}", network.Host, ex);
                log.LogError("Using IPAddress.Any as host instead.");
                hosts.Clear();
                hosts.Add(IPAddress.Any);
            }

            var refusedLoginHost = new RefusedLoginHost();

            servers = new NetworkServer[hosts.Count];

            for (var i = 0; i < hosts.Count; i++)
            {
                var options = new NetworkServerOptions
                {
                    Address = hosts[i],
                    Port = (int)network.Port,
                    ServerId = ServerId,
                    MaxConnections = sessionMap.Length
                };

                options.Connection.HandshakeTimeout = AuthenticationHandler.DefaultAuthTimeout;
                options.Connection.ReceiveTimeout = DefaultSessionTimeout;

                servers[i] = new NetworkServer(options, OnConnectionRequested, refusedLoginHost);

                log.LogInformation("Binding NetworkServer to {Host}:{Port} and {Host}:{Port1}", hosts[i], network.Port, hosts[i], network.Port + 1);

                servers[i].Start();
            }
        }

        /// <summary>
        /// The counters of the listening servers, for the netstats command.
        /// </summary>
        public static string GetStatistics()
        {
            long connections = 0, received = 0, dropped = 0, refused = 0, sendErrors = 0;

            foreach (var server in servers)
            {
                connections += server.ConnectionCount;
                received += server.DatagramsReceived;
                dropped += server.DatagramsDropped;
                refused += server.ConnectionsRefused;
                sendErrors += server.SendErrors;
            }

            return $"Connections: {connections:N0}, datagrams received: {received:N0}, dropped: {dropped:N0}, logins refused: {refused:N0}, send errors: {sendErrors:N0}";
        }

        /// <summary>
        /// A login request from an address that has no connection. The session is the connection's host. Null refuses the login.
        /// </summary>
        private static IServerConnectionHost OnConnectionRequested(IPEndPoint endPoint)
        {
            if (GetAuthenticatedSessionCount() >= ConfigManager.Config.Server.Network.MaximumAllowedSessions)
            {
                log.LogInformation("Login Request from {EndPoint} rejected. Server full.", endPoint);
                return null;
            }

            if (ServerManager.ShutdownInProgress)
            {
                log.LogInformation("Login Request from {EndPoint} rejected. Server is shutting down.", endPoint);
                return null;
            }

            if (ServerManager.ShutdownInitiated && (ServerManager.ShutdownTime - DateTime.UtcNow).TotalMinutes < 2)
            {
                log.LogInformation("Login Request from {EndPoint} rejected. Server shutting down in less than 2 minutes.", endPoint);
                return null;
            }

            var ipAllowsUnlimited = ConfigManager.Config.Server.Network.AllowUnlimitedSessionsFromIPAddresses.Contains(endPoint.Address.ToString());

            if (!ipAllowsUnlimited && ConfigManager.Config.Server.Network.MaximumAllowedSessionsPerIPAddress != -1 && GetSessionEndpointTotalByAddressCount(endPoint.Address) >= ConfigManager.Config.Server.Network.MaximumAllowedSessionsPerIPAddress)
            {
                log.LogInformation("Login Request from {EndPoint} rejected. Session would exceed MaximumAllowedSessionsPerIPAddress limit.", endPoint);
                return null;
            }

            log.LogDebug("Login Request from {EndPoint}", endPoint);

            return new Session(endPoint);
        }

        /// <summary>
        /// The host of a login that <see cref="OnConnectionRequested"/> refused: it tells the client why.
        /// </summary>
        private sealed class RefusedLoginHost : IServerConnectionHost
        {
            public double ServerTime => Timers.PortalYearTicks;

            public void OnLoginRequest(ServerConnection connection, in LoginRequestHeader loginRequest)
            {
                var shuttingDown = ServerManager.ShutdownInProgress || ServerManager.ShutdownInitiated && (ServerManager.ShutdownTime - DateTime.UtcNow).TotalMinutes < 2;

                RefuseLogin(connection, shuttingDown ? CharacterError.ServerCrash1 : CharacterError.LogonServerFull);
            }

            public void OnConnected(ServerConnection connection) { }

            public void OnMessage(ServerConnection connection, ReadOnlySpan<byte> message) { }

            public void OnEchoRequest(ServerConnection connection, float clientTime) { }

            public void OnClosed(ServerConnection connection, ConnectionCloseReason reason) { }
        }

        /// <summary>
        /// Turns a login down: the client gets the connect request, the error that says why, and nothing after.
        /// </summary>
        public static void RefuseLogin(ServerConnection connection, CharacterError error)
        {
            var message = new GameMessageCharacterError(error);

            connection.AcceptLogin();
            connection.Send((ACE.Networking.Common.GameMessageGroup)message.Group, new ReadOnlySpan<byte>(message.DataBuffer, 0, message.DataLength));
            connection.Close();
        }

        public static int GetSessionCount()
        {
            sessionLock.EnterReadLock();
            try
            {
                return sessionMap.Count(s => s != null);
            }
            finally
            {
                sessionLock.ExitReadLock();
            }
        }

        public static int GetAuthenticatedSessionCount()
        {
            sessionLock.EnterReadLock();
            try
            {
                return sessionMap.Count(s => s != null && s.AccountId != 0);
            }
            finally
            {
                sessionLock.ExitReadLock();
            }
        }

        public static int GetUniqueSessionEndpointCount()
        {
            sessionLock.EnterReadLock();
            try
            {
                var ipAddresses = new HashSet<IPAddress>();

                foreach (var s in sessionMap)
                {
                    if (s != null)
                        ipAddresses.Add(s.EndPointC2S.Address);
                }

                return ipAddresses.Count;
            }
            finally
            {
                sessionLock.ExitReadLock();
            }
        }

        public static int GetSessionEndpointTotalByAddressCount(IPAddress address)
        {
            sessionLock.EnterReadLock();
            try
            {
                int result = 0;

                foreach (var s in sessionMap)
                {
                    if (s != null && s.EndPointC2S.Address.Equals(address))
                        result++;
                }

                return result;
            }
            finally
            {
                sessionLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Gives a session its place among the sessions. False when every place is taken.
        /// </summary>
        public static bool AddSession(Session session)
        {
            sessionLock.EnterWriteLock();
            try
            {
                for (var i = 0; i < sessionMap.Length; i++)
                {
                    if (sessionMap[i] == null)
                    {
                        log.LogDebug("Creating new session for {EndPoint} with id {I}", session.EndPointC2S, i);
                        sessionMap[i] = session;
                        session.MapIndex = i;
                        return true;
                    }
                }
            }
            finally
            {
                sessionLock.ExitWriteLock();
            }

            return false;
        }

        public static Session Find(uint accountId)
        {
            sessionLock.EnterReadLock();
            try
            {
                return sessionMap.SingleOrDefault(s => s != null && s.AccountId == accountId);
            }
            finally
            {
                sessionLock.ExitReadLock();
            }
        }

        public static Session Find(string account)
        {
            sessionLock.EnterReadLock();
            try
            {
                return sessionMap.SingleOrDefault(s => s != null && s.Account == account);
            }
            finally
            {
                sessionLock.ExitReadLock();
            }
        }

        /// <summary>
        /// Removes a session, network client and network endpoint from the various tracker objects.
        /// </summary>
        public static void RemoveSession(Session session)
        {
            sessionLock.EnterWriteLock();
            try
            {
                log.LogDebug("Removing session for {EndPointC2S} with id {ClientId}", session.EndPointC2S, session.MapIndex);
                if (session.MapIndex >= 0 && sessionMap[session.MapIndex] == session)
                    sessionMap[session.MapIndex] = null;
            }
            finally
            {
                sessionLock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Processes all inbound GameAction messages.<para />
        /// Dispatches all outgoing messages.<para />
        /// Removes dead sessions.
        /// </summary>
        public static int DoSessionWork()
        {
            int sessionCount = 0;

            sessionLock.EnterUpgradeableReadLock();
            try
            {
                // The session tick outbound processes pending actions and handles outgoing messages
                ServerPerformanceMonitor.RestartEvent(ServerPerformanceMonitor.MonitorType.DoSessionWork_TickOutbound);
                Parallel.ForEach(sessionMap, ConfigManager.Config.Server.Threading.NetworkManagerParallelOptions, s => s?.TickOutbound());
                ServerPerformanceMonitor.RegisterEventEnd(ServerPerformanceMonitor.MonitorType.DoSessionWork_TickOutbound);

                // Removes sessions in the NetworkTimeout state, including sessions that have reached a timeout limit.
                ServerPerformanceMonitor.RestartEvent(ServerPerformanceMonitor.MonitorType.DoSessionWork_RemoveSessions);
                foreach (var session in sessionMap.Where(k => !Equals(null, k)))
                {
                    if (session.PendingTermination != null && session.PendingTermination.TerminationStatus == SessionTerminationPhase.SessionWorkCompleted)
                    {
                        session.DropSession();
                        session.PendingTermination.TerminationStatus = SessionTerminationPhase.WorldManagerWorkCompleted;
                    }

                    sessionCount++;
                }
                ServerPerformanceMonitor.RegisterEventEnd(ServerPerformanceMonitor.MonitorType.DoSessionWork_RemoveSessions);
            }
            finally
            {
                sessionLock.ExitUpgradeableReadLock();
            }
            return sessionCount;
        }

        public static void DisconnectAllSessionsForShutdown()
        {
            foreach (var session in sessionMap)
            {
                session?.Terminate(SessionTerminationReason.ServerShuttingDown, new GameMessages.Messages.GameMessageCharacterError(CharacterError.ServerCrash1));
            }
        }
    }
}
