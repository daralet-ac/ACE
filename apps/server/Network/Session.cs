using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using ACE.Common;
using ACE.Common.Performance;
using ACE.Database;
using ACE.Database.Models.Shard;
using ACE.DatLoader;
using ACE.Entity.Enum;
using ACE.Server.Network.Enum;
using ACE.Server.Network.GameEvent.Events;
using ACE.Server.Network.GameMessages;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Network.Managers;
using ACE.Server.WorldObjects;
using ACE.Server.Managers;
using Serilog;

namespace ACE.Server.Network;

public class Session
{
    private readonly ILogger _log = Log.ForContext<Session>();

    public IPEndPoint EndPointC2S { get; }

    public IPEndPoint EndPointS2C { get; private set; }

    public NetworkSession Network { get; set; }

    public uint GameEventSequence { get; set; }

    public SessionState State { get; set; }

    public uint AccountId { get; private set; }

    public string Account { get; private set; }

    public string LoggingIdentifier { get; private set; } = "Unverified";

    public AccessLevel AccessLevel { get; private set; }

    public List<Character> Characters { get; } = new List<Character>();

    public Player Player { get; private set; }

    public DateTime logOffRequestTime;

    public DateTime lastCharacterSelectPingReply;

    public SessionTerminationDetails PendingTermination { get; set; } = null;

    public string BootSessionReason { get; private set; }

    public bool DatWarnCell;
    public bool DatWarnPortal;
    public bool DatWarnLanguage;
    public bool DatWarnHighRes;

    /// <summary>
    /// This boolean is set to true if GameMessageDDDBeginDDD is sent to the client. Used to determine when response is needed for DDD_EndDDD
    /// </summary>
    public bool BeginDDDSent;

    /// <summary>
    /// The time at which the BeginDDD message was sent to the client. Used to determine when to start processing dddDataQueue initially.
    /// </summary>
    public DateTime BeginDDDSentTime;

    /// <summary>
    /// Progress of the DAT patch started by the last BeginDDD sent to this client, used for diagnostic logging. Null if no patch was sent.
    /// </summary>
    public DDDPatchProgress DDDPatch;

    /// <summary>
    /// Queue for data files missing at time of connection (Portal/Cell/Language DAT), and data files requested by client (Cell DAT)
    /// </summary>
    private Queue<(uint DatFileId, DatDatabaseType DatDatabaseType)> dddDataQueue;

    /// <summary>
    /// Files currently waiting in dddDataQueue. The client counts every DDD data byte it receives toward the BeginDDD total,
    /// so sending a file twice makes it think patching finished before the queue is actually drained.
    /// </summary>
    private readonly HashSet<(uint DatFileId, DatDatabaseType DatDatabaseType)> dddDataQueued = new();

    private readonly object dddDataQueueLock = new();

    /// <summary>
    /// The number of DAT files still waiting to be sent to the client
    /// </summary>
    public int DDDQueueCount
    {
        get
        {
            lock (dddDataQueueLock)
            {
                return dddDataQueue?.Count ?? 0;
            }
        }
    }

    /// <summary>
    /// The rate at which ProcessDDDQueue executes (and sends DDD patch data out to client)
    /// </summary>
    private static readonly RateLimiter dddDataQueueRateLimiter = new RateLimiter(1000, TimeSpan.FromSeconds(1));

    /// <summary>
    /// Rate limiter for /passwd command
    /// </summary>
    public DateTime LastPassTime { get; set; }

    public Session(ConnectionListener connectionListener, IPEndPoint endPoint, ushort clientId, ushort serverId)
    {
        EndPointC2S = endPoint;
        Network = new NetworkSession(this, connectionListener, clientId, serverId);
    }

    /// <summary>
    /// A session with no client behind it, for a fake player (FakePlayerManager). It isn't one of NetworkManager's
    /// sessions, so it never times out, and everything sent to it is dropped.
    /// </summary>
    public Session(uint accountId, string account)
    {
        EndPointC2S = new IPEndPoint(IPAddress.Loopback, 0);
        Network = new NetworkSession(this);
        State = SessionState.WorldConnected;
        LoggingIdentifier = $"Fake player ({account})";
        SetAccount(accountId, account, AccessLevel.Player);
        IsHeadless = true;
    }

    /// <summary>
    /// A fake player's session, with no client behind it
    /// </summary>
    public bool IsHeadless { get; }

    private bool CheckState(ClientPacket packet)
    {
        if (packet.Header.HasFlag(PacketHeaderFlags.LoginRequest) && State != SessionState.AuthLoginRequest)
        {
            return false;
        }

        if (packet.Header.HasFlag(PacketHeaderFlags.ConnectResponse) && State != SessionState.AuthConnectResponse)
        {
            return false;
        }

        if (
            packet.Header.HasFlag(
                PacketHeaderFlags.AckSequence
                    | PacketHeaderFlags.TimeSync
                    | PacketHeaderFlags.EchoRequest
                    | PacketHeaderFlags.Flow
            )
            && State == SessionState.AuthLoginRequest
        )
        {
            return false;
        }

        return true;
    }

    public void ProcessPacket(ClientPacket packet)
    {
        if (!CheckState(packet))
        {
            return;
        }

        Network.ProcessPacket(packet);
    }

    /// <summary>
    /// This will send outgoing packets as well as the final logoff message.
    /// </summary>
    public void TickOutbound()
    {
        try
        {
            // Check if the player has been booted
            if (PendingTermination != null)
            {
                if (PendingTermination.TerminationStatus == SessionTerminationPhase.Initialized)
                {
                    State = SessionState.TerminationStarted;
                    Network.Update(); // boot messages may need sending
                    if (DateTime.UtcNow.Ticks > PendingTermination.TerminationEndTicks)
                    {
                        PendingTermination.TerminationStatus = SessionTerminationPhase.SessionWorkCompleted;
                    }
                }
                return;
            }

            if (State == SessionState.TerminationStarted)
            {
                return;
            }

            // Checks if the session has stopped responding.
            if (DateTime.UtcNow.Ticks >= Network.TimeoutTick)
            {
                // The Session has reached a timeout.  Send the client the error disconnect signal, and then drop the session
                Terminate(SessionTerminationReason.NetworkTimeout);
                return;
            }

            Network.Update();

            // Live server seemed to take about 6 seconds. 4 seconds is nice because it has smooth animation, and saves the user 2 seconds every logoff
            // This could be made 0 for instant logoffs.
            if (logOffRequestTime != DateTime.MinValue && logOffRequestTime.AddSeconds(6) <= DateTime.UtcNow)
            {
                SendFinalLogOffMessages();
            }

            // This section deviates from known retail pcaps/behavior, but appears to be the least harmful way to work around something that seemingly didn't occur to players using ThwargLauncher connecting to retail servers.
            // In order to prevent the launcher from thinking the session is dead, we will send a Ping Response every 100 seconds, this will in effect make the client appear active to the launcher and allow players to create characters in peace.
            if (State == SessionState.AuthConnected) // TODO: why is this needed? Why didn't retail have this problem? Is this fuzzy memory?
            {
                if (lastCharacterSelectPingReply == DateTime.MinValue)
                {
                    lastCharacterSelectPingReply = DateTime.UtcNow.AddSeconds(100);
                }
                else if (DateTime.UtcNow > lastCharacterSelectPingReply)
                {
                    Network.EnqueueSend(new GameEventPingResponse(this));
                    lastCharacterSelectPingReply = DateTime.UtcNow.AddSeconds(100);
                }
            }
            else if (lastCharacterSelectPingReply != DateTime.MinValue)
            {
                lastCharacterSelectPingReply = DateTime.MinValue;
            }

            ProcessDDDQueue();
        }
        catch (Exception ex)
        {
            _log.Error(ex, "TickOutbound threw an exception");
        }
    }

    public void SetAccount(uint accountId, string account, AccessLevel accountAccesslevel)
    {
        AccountId = accountId;
        Account = account;
        AccessLevel = accountAccesslevel;
    }

    public void UpdateCharacters(IEnumerable<Character> characters)
    {
        Characters.Clear();

        Characters.AddRange(characters);

        CheckCharactersForDeletion();
    }

    public void CheckCharactersForDeletion()
    {
        for (var i = Characters.Count - 1; i >= 0; i--)
        {
            if (Characters[i].DeleteTime > 0 && Time.GetUnixTime() > Characters[i].DeleteTime)
            {
                Characters[i].IsDeleted = true;

                DatabaseManager.Shard.SaveCharacter(Characters[i], new ReaderWriterLockSlim(), null);

                PlayerManager.ProcessDeletedPlayer(Characters[i].Id);

                Characters.RemoveAt(i);
            }
        }
    }

    public void InitSessionForWorldLogin()
    {
        GameEventSequence = 1;
    }

    public void SetAccessLevel(AccessLevel accountAccesslevel)
    {
        AccessLevel = accountAccesslevel;
    }

    public void SetPlayer(Player player)
    {
        Player = player;
    }

    /// <summary>
    /// Log off the player normally
    /// </summary>
    public void LogOffPlayer(bool forceImmediate = false)
    {
        if (Player == null)
        {
            return;
        }

        // a fake player is never saved: it's simply taken out of the world
        if (Player.IsFakePlayer)
        {
            FakePlayerManager.Remove(Player);
            return;
        }

        // Character database objects are not cached. Each session gets a new character entity and dbContext from ShardDatabase.
        // To ensure the latest version of the character is saved before any new logins pull these records again, we queue a save here if necessary, at the instant logoff is requested.
        if (Player.CharacterChangesDetected)
        {
            Player.SaveCharacterToDatabase();
        }

        AccountWealthTracker.Update(Player);

        if (logOffRequestTime == DateTime.MinValue)
        {
            var result = Player.LogOut(false, forceImmediate);

            if (result)
            {
                logOffRequestTime = DateTime.UtcNow;
            }
        }
    }

    private void SendFinalLogOffMessages()
    {
        // If we still exist on a landblock, we can't exit yet.
        if (Player?.CurrentLandblock != null)
        {
            return;
        }

        logOffRequestTime = DateTime.MinValue;

        // It's possible for a character change to happen from a GameActionSetCharacterOptions message.
        // This message can be received/processed by the server AFTER LogOfPlayer has been called.
        // What that means is, we could end up with Character changes after the Character has been saved from the initial LogOff request.
        // To make sure we commit these additional changes (if any), we check again here
        if (Player?.CharacterChangesDetected ?? false)
        {
            Player?.SaveCharacterToDatabase();
        }

        Player = null;

        if (!ServerManager.ShutdownInProgress)
        {
            Network.EnqueueSend(new GameMessageCharacterLogOff());

            CheckCharactersForDeletion();

            Network.EnqueueSend(new GameMessageCharacterList(Characters, this));

            var serverNameMessage = new GameMessageServerName(
                ConfigManager.Config.Server.WorldName,
                PlayerManager.GetOnlineCount(),
                (int)ConfigManager.Config.Server.Network.MaximumAllowedSessions
            );
            Network.EnqueueSend(serverNameMessage);
        }

        State = SessionState.AuthConnected;
    }

    public void Terminate(
        SessionTerminationReason reason,
        GameMessage message = null,
        ServerPacket packet = null,
        string extraReason = ""
    )
    {
        // TODO: graceful SessionTerminationReason.AccountBooted handling

        if (packet != null)
        {
            Network.EnqueueSend(packet);
        }
        if (message != null)
        {
            Network.EnqueueSend(message);
        }
        PendingTermination = new SessionTerminationDetails() { ExtraReason = extraReason, Reason = reason };
    }

    public void DropSession()
    {
        if (
            PendingTermination == null
            || PendingTermination.TerminationStatus != SessionTerminationPhase.SessionWorkCompleted
        )
        {
            return;
        }

        if (PendingTermination.Reason != SessionTerminationReason.PongSentClosingConnection)
        {
            var reason = PendingTermination.Reason;
            var reas = (reason != SessionTerminationReason.None) ? $", Reason: {reason.GetDescription()}" : "";
            if (!string.IsNullOrWhiteSpace(PendingTermination.ExtraReason))
            {
                reas = reas + ", " + PendingTermination.ExtraReason;
            }
            if (WorldManager.WorldStatus == WorldManager.WorldStatusState.Open)
            {
                _log.Information(
                    $"Session {Network?.ClientId}\\{EndPointC2S} dropped. Account: {Account}, Player: {Player?.Name}{reas}"
                );
            }
            else
            {
                _log.Debug(
                    "Session {ClientId}\\{EndPointC2S} dropped. Account: {Account}, Player: {PlayerName}{Reason}",
                    Network?.ClientId,
                    EndPointC2S,
                    Account,
                    Player?.Name,
                    reas
                );
            }
        }

        LogDDDPatchOnDrop(
            PendingTermination.Reason != SessionTerminationReason.None
                ? $" ({PendingTermination.Reason.GetDescription()})"
                : ""
        );

        if (Player != null)
        {
            LogOffPlayer();

            // We don't want to set the player to null here. Because the player is still on the network, it may still enqueue work onto it's session.
            // Some network message objects will reference session.Player in their construction. If we set Player to null here, we'll throw exceptions in those cases.

            // At this point, if the player was on a landblock, they'll still exist on that landblock until the logout animation completes (~6s).
        }

        NetworkManager.RemoveSession(this);

        // This is a temp fix to mark the Session.Network portion of the Session as released
        // What this means is that we will release any network related resources, as well as avoid taking on additional resources
        // In the future, we should set Network to null and funnel Network communication through Session, instead of accessing Session.Network directly.
        Network.ReleaseResources();
    }

    public void SendCharacterError(CharacterError error)
    {
        Network.EnqueueSend(new GameMessageCharacterError(error));
    }

    /// <summary>
    /// Sends a broadcast message to the player
    /// </summary>
    public void WorldBroadcast(string broadcastMessage)
    {
        var worldBroadcastMessage = new GameMessageSystemChat(broadcastMessage, ChatMessageType.WorldBroadcast);
        Network.EnqueueSend(worldBroadcastMessage);
    }

    public void SetS2CEndpoint(IPEndPoint endPoint)
    {
        EndPointS2C = endPoint;
    }

    /// <summary>
    /// This will enqueue a file to be sent by ProcessDDDQueue.
    /// </summary>
    public bool AddToDDDQueue(uint datFileId, DatDatabaseType datDatabaseType)
    {
        lock (dddDataQueueLock)
        {
            if (dddDataQueue == null)
            {
                dddDataQueue = new();
            }

            // already waiting to be sent, don't send it twice
            if (!dddDataQueued.Add((datFileId, datDatabaseType)))
            {
                return false;
            }

            //Network.EnqueueSend(new GameMessageDDDDataMessage(datFileId, datDatabaseType);
            dddDataQueue.Enqueue((datFileId, datDatabaseType));

            return true;
        }
    }

    /// <summary>
    /// This will Network.EnqueueSend queued data files from DDDManager/DDDHandler.
    /// </summary>
    private void ProcessDDDQueue()
    {
        if (dddDataQueue == null)
        {
            return;
        }

        if (dddDataQueueRateLimiter.GetSecondsToWaitBeforeNextEvent() > 0)
        {
            return;
        }

        // give a few seconds breathing room for BeginDDD pack to be sent and arrive before starting transmission from queue
        if (BeginDDDSentTime != DateTime.MinValue && DateTime.UtcNow < BeginDDDSentTime.AddSeconds(5))
        {
            return;
        }

        if (BeginDDDSentTime != DateTime.MinValue)
        {
            BeginDDDSentTime = DateTime.MinValue;
        }

        // Pace by what the client has acknowledged. Sending as fast as the queue drains floods the client with UDP packets it can't keep up with,
        // and anything it hasn't recovered by retransmit before the packet cache is pruned is lost for good, stalling the patch partway through.
        if (Network.UnacknowledgedPacketCount >= PropertyManager.GetLong("ddd_max_unacked_packets").Item)
        {
            return;
        }

        bool success;
        (uint DatFileId, DatDatabaseType DatDatabaseType) dataFile;
        lock (dddDataQueueLock)
        {
            success = dddDataQueue.TryDequeue(out dataFile);
            if (success)
            {
                dddDataQueued.Remove(dataFile);
            }
        }

        if (success)
        {
            //Console.WriteLine($"{Account}.ProcessDDDQueue: 0x{dataFile.DatFileId:X8}, {dataFile.DatDatabaseType}; Remaining in Queue: {dddDataQueue.Count}");
            var dataMessage = new GameMessageDDDDataMessage(dataFile.DatFileId, dataFile.DatDatabaseType);

            // tracks the launch patch only, not cell files requested on demand once patching has ended
            var patch = DDDPatch is { IsComplete: false } ? DDDPatch : null;

            if (!dataMessage.HasData)
            {
                // a data message without a file would be malformed, and the client would never receive the bytes it was promised
                _log.Error(
                    "[DDD] client {Account} could not be sent 0x{FileId:X8} ({DatType}): file could not be read from the server's DAT",
                    Account,
                    dataFile.DatFileId,
                    dataFile.DatDatabaseType
                );

                if (patch != null)
                {
                    patch.FailedFiles++;
                }
            }
            else
            {
                Network.EnqueueSend(dataMessage);

                if (patch != null)
                {
                    patch.RecordSent(dataFile.DatFileId, dataFile.DatDatabaseType, dataMessage.ContentLength);
                    LogDDDPatchProgress(patch);
                }
            }

            if (patch is { IsCellOnly: true } && !BeginDDDSent && DDDQueueCount == 0)
            {
                EndCellOnlyPatch(patch);
            }

            dddDataQueueRateLimiter.RegisterEvent();
        }
    }

    /// <summary>
    /// The client ends a cell only patch before its files are sent, so it is only done once the last of them has gone out
    /// </summary>
    private void EndCellOnlyPatch(DDDPatchProgress patch)
    {
        patch.EndTime = DateTime.UtcNow;

        var summary = patch.Summary();

        if (patch.FailedFiles > 0)
        {
            _log.Warning("[DDD] client {Account} was sent an incomplete cell only patch: {Summary}", Account, summary);
        }
        else
        {
            _log.Information("[DDD] client {Account} was sent all files of a cell only patch: {Summary}", Account, summary);
        }

        DDDManager.RecordPatchOutcome(Account, $"cell only patch sent: {summary}");
    }

    private void LogDDDPatchProgress(DDDPatchProgress patch)
    {
        var remainingFiles = DDDQueueCount;

        if (patch.TryGetNewProgressMilestone() is { } milestone)
        {
            _log.Information(
                "[DDD] client {Account} patch {Percent}% sent: {Summary} | {RemainingFiles:N0} files still queued",
                Account,
                milestone,
                patch.Summary(),
                remainingFiles
            );
        }

        // the client ends patching once it has received the advertised byte total, anything still queued will not be applied
        if (patch.SentBytes >= patch.ExpectedBytes && remainingFiles > 0 && !patch.ExpectedBytesReachedEarlyLogged)
        {
            patch.ExpectedBytesReachedEarlyLogged = true;

            _log.Warning(
                "[DDD] client {Account} has been sent the full BeginDDD byte total but {RemainingFiles:N0} files are still queued, the client will likely end patching before they arrive: {Summary}",
                Account,
                remainingFiles,
                patch.Summary()
            );
        }
    }

    /// <summary>
    /// Logs DAT patch state when a session ends, so patches that never finished, or clients that crash right after patching, show up in the logs.
    /// </summary>
    private void LogDDDPatchOnDrop(string reason)
    {
        var patch = DDDPatch;

        if (patch == null)
        {
            return;
        }

        if (!patch.IsComplete)
        {
            var summary = patch.Summary();

            _log.Warning(
                "[DDD] client {Account} disconnected before it finished patching{Reason}: {Summary} | {RemainingFiles:N0} files still queued",
                Account,
                reason,
                summary,
                DDDQueueCount
            );

            DDDManager.RecordPatchOutcome(Account, $"disconnected mid-patch{reason}: {summary}");
        }
        else if (Player?.FirstEnterWorldDone != true)
        {
            var sinceEnd = DateTime.UtcNow - patch.EndTime.Value;

            _log.Warning(
                "[DDD] client {Account} disconnected {Seconds:N0}s after patching ended without completing a login{Reason} (player: {Player}). Possible client crash from an incomplete patch: {Summary}",
                Account,
                sinceEnd.TotalSeconds,
                reason,
                Player?.Name ?? "none",
                patch.Summary()
            );

            DDDManager.RecordPatchOutcome(
                Account,
                $"disconnected {sinceEnd.TotalSeconds:N0}s after patching ended without completing a login{reason}",
                append: true
            );
        }
    }
}
