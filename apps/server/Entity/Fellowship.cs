using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ACE.Common;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Server.Entity.Actions;
using ACE.Server.Managers;
using ACE.Server.Network.GameEvent.Events;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;
using Serilog;

namespace ACE.Server.Entity;

public class Fellowship
{
    private readonly ILogger _log = Log.ForContext<Fellowship>();

    /// <summary>
    /// The maximum # of fellowship members
    /// </summary>
    public static int MaxFellows = 9;

    public string FellowshipName;
    public uint FellowshipLeaderGuid;

    public bool DesiredShareXP; // determined by the leader's 'ShareFellowshipExpAndLuminance' client option when fellowship is created
    public bool ShareLoot; // determined by the leader's 'ShareFellowshipLoot' client option when fellowship is created

    public bool ShareXP; // whether or not XP sharing is currently enabled, as determined by DesiredShareXP && level restrictions
    public bool EvenShare; // true if all fellows are >= level 50, or all fellows are within 5 levels of the leader

    public bool Open; // indicates if non-leaders can invite new fellowship members
    public bool IsLocked; // only set through emotes. if a fellowship is locked, new fellowship members cannot be added

    /// <summary>
    /// Set when the leader disbands the fellowship, so nobody who logged out of it is put back into it
    /// </summary>
    public bool IsDisbanded;

    /// <summary>
    /// How long someone who left a locked fellowship can be recruited back into it, and how long someone who logged out of
    /// one is put back into it when they log in again (fellow_locked_rejoin_seconds)
    /// </summary>
    public static long LockedRejoinSeconds => PropertyManager.GetLong("fellow_locked_rejoin_seconds").Item;

    /// <summary>
    /// The players who logged out while in a locked fellowship, by guid: the fellowship, and when they logged out.
    /// A locked fellowship can't recruit anyone new, so without this a disconnect would shut them out of it for good.
    /// </summary>
    private static readonly ConcurrentDictionary<uint, (Fellowship Fellowship, double LogoutTime)> LoggedOutLockedMembers = new();

    /// <summary>
    /// The town event this is the Town Defense fellowship of, or null for an ordinary fellowship. A Town Defense fellowship
    /// has no size cap, its members can only leave it (TownEventManager adds them), and it disbands when the event ends.
    /// </summary>
    public TownEvents.TownEvent TownDefense;

    public bool IsTownDefense => TownDefense != null;

    /// <summary>
    /// How many members this fellowship can have: MaxFellows, or no cap for a Town Defense fellowship
    /// </summary>
    public int MaxMembers => IsTownDefense ? int.MaxValue : MaxFellows;

    public Dictionary<uint, WeakReference<Player>> FellowshipMembers;

    public Dictionary<uint, int> DepartedMembers;

    public Dictionary<string, FellowshipLockData> FellowshipLocks;

    public QuestManager QuestManager;

    public LandblockId? CapstoneDungeon;

    /// <summary>
    /// The dungeon mods (Landblock.LandblockMods names) the leader chose for CapstoneDungeon. The leader's DungeonModders are used up
    /// when the fellowship first enters, so these are what the dungeon gets whenever it has to be set up again: when it's loaded again
    /// after being unloaded (everyone was out of it for a while, running back from a lifestone), and for the second part of a dungeon.
    /// </summary>
    public List<string> CapstoneDungeonMods;

    /// <summary>
    /// The clock on the capstone dungeon the fellowship is doing, for the capstone leaderboard: started when it was given the
    /// dungeon, null once the run is recorded. A field, not a property, because CapstoneRunTracker takes it with Interlocked.
    /// </summary>
    public CapstoneRunState CapstoneRun;

    public int TotalMembers
    {
        get
        {
            var members = GetFellowshipMembers();
            if (members == null)
            {
                return 0;
            }
            else
            {
                return members.Count;
            }
        }
    }

    /// <summary>
    /// Called when a player first creates a Fellowship
    /// </summary>
    public Fellowship(Player leader, string fellowshipName, bool shareXP)
    {
        DesiredShareXP = shareXP;
        ShareXP = shareXP;

        // get loot sharing from leader's character options
        ShareLoot = leader.GetCharacterOption(CharacterOption.ShareFellowshipLoot);

        FellowshipLeaderGuid = leader.Guid.Full;
        FellowshipName = fellowshipName;
        EvenShare = false;

        FellowshipMembers = new Dictionary<uint, WeakReference<Player>>()
        {
            { leader.Guid.Full, new WeakReference<Player>(leader) }
        };

        Open = false;

        QuestManager = new QuestManager(this);
        IsLocked = false;
        DepartedMembers = new Dictionary<uint, int>();
        FellowshipLocks = new Dictionary<string, FellowshipLockData>();
    }

    /// <summary>
    /// Called when a player clicks the 'add fellow' button
    /// </summary>
    public void AddFellowshipMember(Player inviter, Player newMember)
    {
        if (inviter == null || newMember == null)
        {
            return;
        }

        if (IsLocked)
        {
            if (!DepartedMembers.TryGetValue(newMember.Guid.Full, out var timeDeparted))
            {
                inviter.Session.Network.EnqueueSend(
                    new GameEventWeenieErrorWithString(
                        inviter.Session,
                        WeenieErrorWithString.LockedFellowshipCannotRecruit_,
                        newMember.Name
                    )
                );
                //newMember.SendWeenieError(WeenieError.LockedFellowshipCannotRecruitYou);
                return;
            }
            else
            {
                var timeLimit = Time.GetDateTimeFromTimestamp(timeDeparted).AddSeconds(LockedRejoinSeconds);
                if (DateTime.UtcNow > timeLimit)
                {
                    inviter.Session.Network.EnqueueSend(
                        new GameEventWeenieErrorWithString(
                            inviter.Session,
                            WeenieErrorWithString.LockedFellowshipCannotRecruit_,
                            newMember.Name
                        )
                    );
                    //newMember.SendWeenieError(WeenieError.LockedFellowshipCannotRecruitYou);
                    return;
                }
            }
        }

        if (FellowshipMembers.Count >= MaxMembers)
        {
            inviter.Session.Network.EnqueueSend(
                new GameEventWeenieError(inviter.Session, WeenieError.YourFellowshipIsFull)
            );
            return;
        }

        if (newMember.Fellowship != null || FellowshipMembers.ContainsKey(newMember.Guid.Full))
        {
            inviter.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"{newMember.Name} is already a member of a Fellowship.",
                    ChatMessageType.Broadcast
                )
            );
        }
        else
        {
            if (PropertyManager.GetBool("fellow_busy_no_recruit").Item && newMember.IsBusy)
            {
                inviter.Session.Network.EnqueueSend(
                    new GameMessageSystemChat($"{newMember.Name} is busy.", ChatMessageType.Broadcast)
                );
                return;
            }

            if (newMember.GetCharacterOption(CharacterOption.AutomaticallyAcceptFellowshipRequests))
            {
                AddConfirmedMember(inviter, newMember, true);
            }
            else
            {
                if (
                    !newMember.ConfirmationManager.EnqueueSend(
                        new Confirmation_Fellowship(inviter.Guid, newMember.Guid),
                        inviter.Name
                    )
                )
                {
                    inviter.Session.Network.EnqueueSend(
                        new GameMessageSystemChat($"{newMember.Name} is busy.", ChatMessageType.Broadcast)
                    );
                }
            }
        }
    }

    /// <summary>
    /// Finalizes the process of adding a player to the fellowship
    /// If the player doesn't have the 'automatically accept fellowship requests' option set,
    /// this would be after they responded to the popup window
    /// </summary>
    public void AddConfirmedMember(Player inviter, Player player, bool response)
    {
        if (inviter == null || inviter.Session == null || inviter.Session.Player == null || player == null)
        {
            return;
        }

        if (!response)
        {
            // player clicked 'no' on the fellowship popup
            inviter.Session.Network.EnqueueSend(
                new GameMessageSystemChat($"{player.Name} declines your invite", ChatMessageType.Fellowship)
            );
            inviter.Session.Network.EnqueueSend(
                new GameEventWeenieError(inviter.Session, WeenieError.FellowshipDeclined)
            );
            return;
        }

        if (FellowshipMembers.Count >= MaxMembers)
        {
            inviter.Session.Network.EnqueueSend(
                new GameEventWeenieError(inviter.Session, WeenieError.YourFellowshipIsFull)
            );
            return;
        }

        AddMember(player);

        if (inviter.CurrentMotionState.Stance == MotionStance.NonCombat) // only do this motion if inviter is at peace, other times motion is skipped.
        {
            inviter.SendMotionAsCommands(MotionCommand.BowDeep, MotionStance.NonCombat);
        }
    }

    /// <summary>
    /// Puts a player into the fellowship and tells everyone in it
    /// </summary>
    private void AddMember(Player player)
    {
        FellowshipMembers.TryAdd(player.Guid.Full, new WeakReference<Player>(player));
        player.Fellowship = this;

        CalculateXPSharing();

        var fellowshipMembers = GetFellowshipMembers();

        foreach (var member in fellowshipMembers.Values.Where(i => i.Guid != player.Guid))
        {
            member.Session.Network.EnqueueSend(new GameEventFellowshipUpdateFellow(member.Session, player, ShareXP));
        }

        if (ShareLoot)
        {
            foreach (var member in fellowshipMembers.Values.Where(i => i.Guid != player.Guid))
            {
                member.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"{player.Name} has given you permission to loot his or her kills.",
                        ChatMessageType.Broadcast
                    )
                );
                member.Session.Network.EnqueueSend(
                    new GameMessageSystemChat($"{player.Name} may now loot your kills.", ChatMessageType.Broadcast)
                );

                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"{member.Name} has given you permission to loot his or her kills.",
                        ChatMessageType.Broadcast
                    )
                );
                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat($"{member.Name} may now loot your kills.", ChatMessageType.Broadcast)
                );
            }
        }

        UpdateAllMembers();

        player.EnqueueAction(new ActionEventDelegate(() => Gadgets.ShareActiveBuffs(player, this)));

        var accountIds = new List<uint> { };
        foreach (var member in fellowshipMembers.Values)
        {
            accountIds.Add(member.Account.AccountId);
        }

        foreach (var memb in fellowshipMembers.Values)
        {
            if (memb.PatronAccountId != null)
            {
                if (accountIds.Contains((uint)memb.PatronAccountId))
                {
                    memb.FellowedWithPatron = true;
                }
            }
        }
    }

    /// <summary>
    /// Called when a player logs out of this fellowship (after they've left it). If it's locked, they're remembered, so
    /// logging back in within LockedRejoinSeconds puts them back into it (TryRejoinOnLogin).
    /// </summary>
    public void OnMemberLoggedOut(Player player)
    {
        if (player == null || !IsLocked || IsDisbanded || IsTownDefense)
        {
            return;
        }

        var now = Time.GetUnixTime();

        // forget whoever's time ran out, so the list doesn't keep fellowships that are long gone
        foreach (var entry in LoggedOutLockedMembers)
        {
            if (now - entry.Value.LogoutTime > LockedRejoinSeconds)
            {
                LoggedOutLockedMembers.TryRemove(entry.Key, out _);
            }
        }

        LoggedOutLockedMembers[player.Guid.Full] = (this, now);
    }

    /// <summary>
    /// Called when a player enters the world: if they logged out of a locked fellowship within LockedRejoinSeconds and it's
    /// still going, puts them back into it. Returns true if they rejoined.
    /// </summary>
    public static bool TryRejoinOnLogin(Player player)
    {
        if (player == null || !LoggedOutLockedMembers.TryRemove(player.Guid.Full, out var entry))
        {
            return false;
        }

        var fellowship = entry.Fellowship;

        if (Time.GetUnixTime() - entry.LogoutTime > LockedRejoinSeconds)
        {
            player.SendMessage(
                $"You were away too long to rejoin the locked fellowship {fellowship.FellowshipName}.",
                ChatMessageType.Fellowship
            );
            return false;
        }

        return fellowship.Rejoin(player);
    }

    /// <summary>
    /// Puts a player who logged out of this locked fellowship back into it, without an invite
    /// </summary>
    private bool Rejoin(Player player)
    {
        if (player.Fellowship != null || player.IsOlthoiPlayer || player.Session == null)
        {
            return false;
        }

        if (IsDisbanded || !IsLocked)
        {
            player.SendMessage(
                $"The locked fellowship {FellowshipName} you logged out of is no longer around.",
                ChatMessageType.Fellowship
            );
            return false;
        }

        var members = GetFellowshipMembers();

        if (members.ContainsKey(player.Guid.Full))
        {
            return false;
        }

        if (members.Count >= MaxMembers)
        {
            player.SendMessage(
                $"The locked fellowship {FellowshipName} is full, so you couldn't rejoin it.",
                ChatMessageType.Fellowship
            );
            return false;
        }

        // everyone else logged out too: whoever is back first leads it
        if (!members.ContainsKey(FellowshipLeaderGuid))
        {
            FellowshipLeaderGuid = player.Guid.Full;
        }

        DepartedMembers.Remove(player.Guid.Full);

        AddMember(player);

        player.Session.Network.EnqueueSend(new GameEventFellowshipFellowUpdateDone(player.Session));
        player.SendMessage($"You have rejoined the locked fellowship {FellowshipName}.", ChatMessageType.Fellowship);

        foreach (var member in members.Values)
        {
            member.SendMessage($"{player.Name} has logged back in and rejoined the fellowship.", ChatMessageType.Fellowship);
        }

        _log.Information(
            "[FELLOWSHIP] {Player} logged back in and rejoined the locked fellowship {Fellowship}",
            player.Name,
            FellowshipName
        );

        return true;
    }

    public void RemoveFellowshipMember(Player player, Player leader)
    {
        if (player == null)
        {
            return;
        }

        var fellowshipMembers = GetFellowshipMembers();

        if (!fellowshipMembers.ContainsKey(player.Guid.Full))
        {
            _log.Warning(
                "{Leader} tried to dismiss {Player} from the fellowship, but player was not found in the fellowship",
                leader.Name,
                player.Name
            );

            var done = true;

            if (player.Fellowship != null)
            {
                if (player.Fellowship == this)
                {
                    _log.Warning(
                        "{Player} still has a reference to this fellowship somehow. This shouldn't happen",
                        player.Name
                    );
                    done = false;
                }
                else
                {
                    _log.Warning(
                        "{Player} has a reference to a different fellowship. {Leader} is possibly sending crafted data!",
                        player.Name,
                        leader.Name
                    );
                }
            }

            if (done)
            {
                return;
            }
        }

        foreach (var member in fellowshipMembers.Values)
        {
            member.Session.Network.EnqueueSend(new GameEventFellowshipDismiss(member.Session, player));
            member.Session.Network.EnqueueSend(
                new GameMessageSystemChat($"{player.Name} dismissed from fellowship", ChatMessageType.Fellowship)
            );
        }

        FellowshipMembers.Remove(player.Guid.Full);
        player.Fellowship = null;
        player.FellowedWithPatron = false;

        EndGadgetBuffs(player);
        CheckForFellowRequiredLandblock(player);

        CalculateXPSharing();

        UpdateAllMembers();
    }

    /// <summary>
    /// Someone who leaves loses the buffs of their fellows' Horns and Medals. Not when logging out: they may be put back
    /// into a locked fellowship, so logging in checks for it (CheckGadgetBuffsOnLogin).
    /// </summary>
    private static void EndGadgetBuffs(Player player)
    {
        if (!player.IsLoggingOut)
        {
            player.EnqueueAction(new ActionEventDelegate(() => Gadgets.RemoveFellowshipBuffs(player)));
        }
    }

    /// <summary>
    /// Called when a player enters the world (after TryRejoinOnLogin): without a fellowship, they lose the buffs of their
    /// old fellows' Horns and Medals
    /// </summary>
    public static void CheckGadgetBuffsOnLogin(Player player)
    {
        if (player != null && player.Fellowship == null)
        {
            Gadgets.RemoveFellowshipBuffs(player);
        }
    }

    private void CheckForFellowRequiredLandblock(Player player)
    {
        // someone logging out is leaving the world anyway. If they come back without a fellowship,
        // logging in starts the countdown (CheckFellowshipRequiredOnLogin).
        if (player.IsLoggingOut)
        {
            return;
        }

        StartFellowshipRequiredCountdown(
            player,
            p => p.Fellowship != this,
            "This area requires being in a fellowship. You have 1 minute to rejoin the original fellowship or else you will be teleported away.",
            "rejoin the fellowship"
        );
    }

    /// <summary>
    /// Called when a player enters the world (after TryRejoinOnLogin): someone who logs in to an area that requires a
    /// fellowship without being in one gets the same 1 minute to join one as someone who leaves a fellowship there
    /// </summary>
    public static void CheckFellowshipRequiredOnLogin(Player player)
    {
        if (player == null || player.Fellowship != null || player.IsLoggingOut)
        {
            return;
        }

        StartFellowshipRequiredCountdown(
            player,
            p => p.Fellowship == null,
            "This area requires being in a fellowship. You have 1 minute to join one or else you will be teleported away.",
            "join a fellowship"
        );
    }

    /// <summary>
    /// If the player is in an area that requires a fellowship, warns them and teleports them to their lifestone a minute
    /// later, unless by then they're out of the area or outOfFellowship is no longer true for them
    /// </summary>
    private static void StartFellowshipRequiredCountdown(
        Player player,
        Func<Player, bool> outOfFellowship,
        string firstWarning,
        string joinWhat
    )
    {
        if (player.CurrentLandblock is null)
        {
            Log.ForContext<Fellowship>()
                .Error("StartFellowshipRequiredCountdown({Player}) - CurrentLandblock is null", player.Name);
            return;
        }

        if (!player.CurrentLandblock.IsFellowshipRequired())
        {
            return;
        }

        player.Session.Network.EnqueueSend(new GameMessageSystemChat(firstWarning, ChatMessageType.Broadcast));

        // logging out stops the countdown: logging back in starts it again if they still need a fellowship
        bool StillOut() =>
            !player.IsLoggingOut
            && player.CurrentLandblock is not null
            && player.CurrentLandblock.IsFellowshipRequired()
            && outOfFellowship(player);

        var actionChain = new ActionChain();

        actionChain.AddDelaySeconds(30);

        actionChain.AddAction(
            player, () =>
            {
                if (StillOut())
                {
                    player.Session.Network.EnqueueSend(
                        new GameMessageSystemChat($"You have 30 seconds to {joinWhat}.", ChatMessageType.Broadcast)
                    );
                }
            });

        actionChain.AddDelaySeconds(20);

        actionChain.AddAction(
            player, () =>
            {
                if (StillOut())
                {
                    player.Session.Network.EnqueueSend(
                        new GameMessageSystemChat($"You have 10 seconds to {joinWhat}.", ChatMessageType.Broadcast)
                    );
                }
            });

        actionChain.AddDelaySeconds(10);

        actionChain.AddAction(
            player, () =>
            {
                if (StillOut())
                {
                    player.Session.Network.EnqueueSend(
                        new GameMessageSystemChat("Teleporting away.", ChatMessageType.Broadcast)
                    );

                    WorldManager.ThreadSafeTeleport(player, player.Sanctuary);
                }
            });

        actionChain.EnqueueChain();
    }

    private void UpdateAllMembers()
    {
        var fellowshipMembers = GetFellowshipMembers();

        foreach (var member in fellowshipMembers.Values)
        {
            member.Session.Network.EnqueueSend(new GameEventFellowshipFullUpdate(member.Session));
        }
    }

    private void SendMessageAndUpdate(string message)
    {
        var fellowshipMembers = GetFellowshipMembers();

        foreach (var member in fellowshipMembers.Values)
        {
            member.Session.Network.EnqueueSend(new GameMessageSystemChat(message, ChatMessageType.Fellowship));

            member.Session.Network.EnqueueSend(new GameEventFellowshipFullUpdate(member.Session));
        }
    }

    private void SendBroadcastAndUpdate(string message)
    {
        var fellowshipMembers = GetFellowshipMembers();

        foreach (var member in fellowshipMembers.Values)
        {
            member.Session.Network.EnqueueSend(
                new GameEventChannelBroadcast(member.Session, Channel.FellowBroadcast, "", message)
            );

            member.Session.Network.EnqueueSend(new GameEventFellowshipFullUpdate(member.Session));
        }
    }

    public void BroadcastToFellow(string message)
    {
        var fellowshipMembers = GetFellowshipMembers();

        foreach (var member in fellowshipMembers.Values)
        {
            member.Session.Network.EnqueueSend(
                new GameEventChannelBroadcast(member.Session, Channel.FellowBroadcast, "", message)
            );
        }
    }

    public void TellFellow(WorldObject sender, string message)
    {
        var fellowshipMembers = GetFellowshipMembers();

        foreach (var member in fellowshipMembers.Values)
        {
            member.Session.Network.EnqueueSend(
                new GameEventChannelBroadcast(member.Session, Channel.Fellow, sender.Name, message)
            );
        }
    }

    private void SendWeenieErrorWithStringAndUpdate(WeenieErrorWithString error, string message)
    {
        var fellowshipMembers = GetFellowshipMembers();

        foreach (var member in fellowshipMembers.Values)
        {
            member.Session.Network.EnqueueSend(new GameEventWeenieErrorWithString(member.Session, error, message));

            member.Session.Network.EnqueueSend(new GameEventFellowshipFullUpdate(member.Session));
        }
    }

    public void QuitFellowship(Player player, bool disband)
    {
        if (player == null)
        {
            return;
        }

        if (player.Guid.Full == FellowshipLeaderGuid)
        {
            if (disband)
            {
                IsDisbanded = true;

                var fellowshipMembers = GetFellowshipMembers();

                foreach (var member in fellowshipMembers.Values)
                {
                    member.Session.Network.EnqueueSend(new GameEventFellowshipDisband(member.Session));

                    if (ShareLoot)
                    {
                        member.Session.Network.EnqueueSend(
                            new GameMessageSystemChat(
                                "You no longer have permission to loot anyone else's kills.",
                                ChatMessageType.Broadcast
                            )
                        );

                        // you would expect this occur, but it did not in retail pcaps
                        //foreach (var fellow in fellowshipMembers.Values)
                        //    member.Session.Network.EnqueueSend(new GameMessageSystemChat($"{fellow.Name} does not have permission to loot your kills.", ChatMessageType.Broadcast));
                    }

                    member.Fellowship = null;
                    member.FellowedWithPatron = false;
                    EndGadgetBuffs(member);
                }
            }
            else
            {
                FellowshipMembers.Remove(player.Guid.Full);

                if (IsLocked)
                {
                    var timestamp = (int)Time.GetUnixTime();
                    if (!DepartedMembers.TryAdd(player.Guid.Full, timestamp))
                    {
                        DepartedMembers[player.Guid.Full] = timestamp;
                    }
                }

                player.Fellowship = null;
                player.FellowedWithPatron = false;
                EndGadgetBuffs(player);

                player.Session.Network.EnqueueSend(new GameEventFellowshipQuit(player.Session, player.Guid.Full));
                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        "You no longer have permission to loot anyone else's kills.",
                        ChatMessageType.Broadcast
                    )
                );

                // someone logging out is leaving the world anyway: logging back in starts the countdown if they need one
                if (
                    !player.IsLoggingOut
                    && player.CurrentLandblock is not null
                    && player.CurrentLandblock.IsFellowshipRequired()
                )
                {
                    player.Session.Network.EnqueueSend(
                        new GameMessageSystemChat(
                            "This area requires a fellowship. Teleporting home.",
                            ChatMessageType.Broadcast
                        )
                    );

                    WorldManager.ThreadSafeTeleport(player, player.Sanctuary);
                }

                var fellowshipMembers = GetFellowshipMembers();

                foreach (var member in fellowshipMembers.Values)
                {
                    member.Session.Network.EnqueueSend(new GameEventFellowshipQuit(member.Session, player.Guid.Full));

                    if (ShareLoot)
                    {
                        member.Session.Network.EnqueueSend(
                            new GameMessageSystemChat(
                                $"You have lost permission to loot the kills of {player.Name}.",
                                ChatMessageType.Broadcast
                            )
                        );
                        player.Session.Network.EnqueueSend(
                            new GameMessageSystemChat(
                                $"{member.Name} does not have permission to loot your kills.",
                                ChatMessageType.Broadcast
                            )
                        );
                    }
                }
                AssignNewLeader(null, null);

                CalculateXPSharing();
                UpdateAllMembers();
            }
        }
        else if (!disband)
        {
            FellowshipMembers.Remove(player.Guid.Full);

            if (IsLocked)
            {
                var timestamp = (int)Time.GetUnixTime();

                if (!DepartedMembers.TryAdd(player.Guid.Full, timestamp))
                {
                    DepartedMembers[player.Guid.Full] = timestamp;
                }
            }

            player.Session.Network.EnqueueSend(new GameEventFellowshipQuit(player.Session, player.Guid.Full));

            var fellowshipMembers = GetFellowshipMembers();

            foreach (var member in fellowshipMembers.Values)
            {
                member.Session.Network.EnqueueSend(new GameEventFellowshipQuit(member.Session, player.Guid.Full));

                if (ShareLoot)
                {
                    member.Session.Network.EnqueueSend(
                        new GameMessageSystemChat(
                            $"You have lost permission to loot the kills of {player.Name}.",
                            ChatMessageType.Broadcast
                        )
                    );
                    player.Session.Network.EnqueueSend(
                        new GameMessageSystemChat(
                            $"{member.Name} does not have permission to loot your kills.",
                            ChatMessageType.Broadcast
                        )
                    );
                }
            }

            player.Fellowship = null;
            player.FellowedWithPatron = false;

            EndGadgetBuffs(player);
            CheckForFellowRequiredLandblock(player);

            CalculateXPSharing();
            UpdateAllMembers();
        }
    }

    public void AssignNewLeader(Player oldLeader, Player newLeader)
    {
        if (newLeader != null)
        {
            FellowshipLeaderGuid = newLeader.Guid.Full;

            if (oldLeader != null)
            {
                oldLeader.Session.Network.EnqueueSend(
                    new GameEventWeenieErrorWithString(
                        oldLeader.Session,
                        WeenieErrorWithString.YouHavePassedFellowshipLeadershipTo_,
                        newLeader.Name
                    )
                );
            }

            SendWeenieErrorWithStringAndUpdate(WeenieErrorWithString._IsNowLeaderOfFellowship, newLeader.Name);
        }
        else
        {
            // leader has dropped, assign new random leader
            var fellowshipMembers = GetFellowshipMembers();

            if (fellowshipMembers.Count == 0)
            {
                return;
            }

            var rng = ThreadSafeRandom.Next(0, fellowshipMembers.Count - 1);

            var fellowGuids = fellowshipMembers.Keys.ToList();

            FellowshipLeaderGuid = fellowGuids[rng];

            var newLeaderName = fellowshipMembers[FellowshipLeaderGuid].Name;

            if (oldLeader != null)
            {
                oldLeader.Session.Network.EnqueueSend(
                    new GameEventWeenieErrorWithString(
                        oldLeader.Session,
                        WeenieErrorWithString.YouHavePassedFellowshipLeadershipTo_,
                        newLeaderName
                    )
                );
            }

            SendWeenieErrorWithStringAndUpdate(WeenieErrorWithString._IsNowLeaderOfFellowship, newLeaderName);
        }
    }

    public void UpdateOpenness(bool isOpen)
    {
        Open = isOpen;
        var openness = Open ? WeenieErrorWithString._IsNowOpenFellowship : WeenieErrorWithString._IsNowClosedFellowship;
        SendWeenieErrorWithStringAndUpdate(openness, FellowshipName);
    }

    public void UpdateLock(bool isLocked, string lockName)
    {
        // Unlocking a fellowship is not possible without disbanding in retail worlds, so in all likelihood, this is only firing for fellowships being locked by emotemanager

        IsLocked = isLocked;

        if (string.IsNullOrWhiteSpace(lockName))
        {
            lockName = "Undefined";
        }

        if (isLocked)
        {
            Open = false;

            DepartedMembers.Clear();

            var timestamp = Time.GetUnixTime();
            if (!FellowshipLocks.TryAdd(lockName, new FellowshipLockData(timestamp)))
            {
                FellowshipLocks[lockName].UpdateTimestamp(timestamp);
            }

            var minutes = Math.Max(1, (int)Math.Round(LockedRejoinSeconds / 60.0));
            var minutesText = minutes == 1 ? "1 minute" : $"{minutes} minutes";

            SendBroadcastAndUpdate(
                $"Your fellowship is now locked.  You may not recruit new members.  If you leave the fellowship, you have {minutesText} to be recruited back into the fellowship.  If you log out, logging back in within {minutesText} puts you back into it."
            );
        }
        else
        {
            // Unlocking a fellowship is not possible without disbanding in retail worlds, so in all likelihood, this never occurs

            DepartedMembers.Clear();

            FellowshipLocks.Remove(lockName);

            SendBroadcastAndUpdate("Your fellowship is now unlocked.");
        }
    }

    /// <summary>
    /// A fellow Shrouded (or lost the Shroud) while in the fellowship, which changes who counts toward the level spread
    /// </summary>
    public void OnFellowShroudChanged()
    {
        CalculateXPSharing();
        UpdateAllMembers();
    }

    /// <summary>
    /// Calculates fellowship XP sharing (ShareXP, EvenShare) from fellow levels
    /// </summary>
    private void CalculateXPSharing()
    {
        // - If all members of the fellowship are level 50 or above, all members will share XP equally

        // - If all members of the fellowship are within 5 levels of the founder, XP will be shared equally

        // - If members are all within ten levels of the founder, XP will be shared proportionally.

        // Shrouded fellows never receive shared XP (SplitXp), so they're left out of the level spread too: one of
        // them can't switch sharing off for everyone else. With only Shrouded fellows, everyone counts.
        var members = GetFellowshipMembers().Values.ToList();
        var fellows = members.Where(f => !IsShrouded(f)).ToList();

        if (fellows.Count == 0)
        {
            fellows = members;
        }

        var allEvenShareLevel = PropertyManager.GetLong("fellowship_even_share_level").Item;
        var allOverEvenShareLevel = !fellows.Any(f => (f.Level ?? 1) < allEvenShareLevel);

        if (allOverEvenShareLevel)
        {
            ShareXP = DesiredShareXP;
            EvenShare = true;
            return;
        }

        var leader = PlayerManager.GetOnlinePlayer(FellowshipLeaderGuid);
        if (leader == null)
        {
            return;
        }

        // instead of comparing to leader level, we now find the lowest level in the fellowship and compare to it
        var lowestLevel = fellows.Min(f => f.Level ?? 1);

        var maxLevelDiff = fellows.Max(f => (f.Level ?? 1) - lowestLevel);

        if (maxLevelDiff <= 5)
        {
            ShareXP = DesiredShareXP;
            EvenShare = true;
        }
        else if (maxLevelDiff <= 10)
        {
            ShareXP = DesiredShareXP;
            EvenShare = false;
        }
        else
        {
            ShareXP = false;
            EvenShare = false;
        }
    }

    /// <summary>
    /// Splits XP amongst fellowship members, depending on XP type and fellow settings
    /// </summary>
    /// <param name="amount">The input amount of XP</param>
    /// <param name="xpType">The type of XP (quest XP is handled differently)</param>
    /// <param name="player">The fellowship member who originated the XP</param>
    public void SplitXp(
        ulong amount,
        XpType xpType,
        int? xpSourceLevel,
        ShareType shareType,
        Player player,
        string xpMessage = ""
    )
    {
        // https://asheron.fandom.com/wiki/Announcements_-_2002/02_-_Fever_Dreams#Letter_to_the_Players_1

        var fellowshipMembers = GetFellowshipMembers();

        shareType &= ~ShareType.Fellowship;

        // quest turn-ins: flat share (retail default)
        if (xpType == XpType.Quest && !PropertyManager.GetBool("fellow_quest_bonus").Item)
        {
            var perAmount = (long)amount / fellowshipMembers.Count;

            foreach (var member in fellowshipMembers.Values)
            {
                if (!ReceivesShare(member, player))
                {
                    continue;
                }

                var fellowXpType = player == member ? XpType.Quest : XpType.Fellowship;

                member.GrantXP(perAmount, fellowXpType, xpSourceLevel, shareType, player == member ? xpMessage : "");
            }
        }
        // divides XP evenly to all the sharable fellows within level range,
        // but with a significant boost to the amount of xp, based on # of fellowship members
        else if (EvenShare)
        {
            var totalAmount = (ulong)Math.Round(amount * GetMemberSharePercent());

            foreach (var member in fellowshipMembers.Values)
            {
                if (!ReceivesShare(member, player))
                {
                    continue;
                }

                var shareAmount = (ulong)Math.Round(totalAmount * GetDistanceScalar(player, member, xpType));

                var fellowXpType = player == member ? xpType : XpType.Fellowship;

                member.GrantXP(
                    (long)shareAmount,
                    fellowXpType,
                    xpSourceLevel,
                    shareType,
                    player == member ? xpMessage : "",
                    killShare: xpType == XpType.Kill
                );
            }

            return;
        }
        // divides XP to all sharable fellows within level range
        // based on each fellowship member's level
        else
        {
            // Shrouded fellows take no part in the proportional split. A Shrouded fellow's own kill still gives them an
            // even share of it, which GrantXP's overlevel penalty cuts to what their real level would earn.
            var levelXPSum = fellowshipMembers.Values.Where(p => !IsShrouded(p)).Select(p => p.GetXPToNextLevel(p.Level.Value)).Sum();

            foreach (var member in fellowshipMembers.Values)
            {
                if (!ReceivesShare(member, player))
                {
                    continue;
                }

                var levelXPScale =
                    IsShrouded(member) || levelXPSum == 0
                        ? GetMemberSharePercent()
                        : (double)member.GetXPToNextLevel(member.Level.Value) / levelXPSum;

                var playerTotal = (ulong)Math.Round(amount * levelXPScale * GetDistanceScalar(player, member, xpType));

                var fellowXpType = player == member ? xpType : XpType.Fellowship;

                member.GrantXP(
                    (long)playerTotal,
                    fellowXpType,
                    xpSourceLevel,
                    shareType,
                    player == member ? xpMessage : "",
                    killShare: xpType == XpType.Kill
                );
            }
        }
    }

    /// <summary>
    /// Splits luminance amongst fellowship members, depending on XP type and fellow settings
    /// </summary>
    /// <param name="amount">The input amount of luminance</param>
    /// <param name="xpType">The type of lumaniance (quest luminance is handled differently)</param>
    /// <param name="player">The fellowship member who originated the luminance</param>
    public void SplitLuminance(ulong amount, XpType xpType, ShareType shareType, Player player)
    {
        // https://asheron.fandom.com/wiki/Announcements_-_2002/02_-_Fever_Dreams#Letter_to_the_Players_1

        shareType &= ~ShareType.Fellowship;

        if (xpType == XpType.Quest)
        {
            // quest luminance is not shared
            player.GrantLuminance((long)amount, XpType.Quest, shareType);
        }
        else
        {
            // pre-filter: evenly divide between luminance-eligible fellows
            var shareableMembers = GetFellowshipMembers().Values.Where(f => f.MaximumLuminance != null).ToList();

            if (shareableMembers.Count == 0)
            {
                return;
            }

            var perAmount = (long)Math.Round((double)(amount / (ulong)shareableMembers.Count));

            // further filter to fellows in radar range
            var inRange = shareableMembers.Intersect(WithinRange(player, true)).ToList();

            foreach (var member in inRange)
            {
                var fellowXpType = player == member ? xpType : XpType.Fellowship;

                member.GrantLuminance(perAmount, fellowXpType, shareType);
            }
        }
    }

    internal double GetMemberSharePercent() => GetMemberSharePercent(GetFellowshipMembers().Count);

    /// <summary>
    /// The share of each kill's XP each fellow gets when XP is shared evenly, by the number of fellows
    /// </summary>
    internal static double GetMemberSharePercent(int memberCount)
    {
        switch (memberCount)
        {
            case 1:
                return 1.0;
            case 2:
                return .75;
            case 3:
                return .6;
            case 4:
                return .55;
            case 5:
                return .5;
            case 6:
                return .45;
            case 7:
                return .4;
            case 8:
                return .35;
            case 9:
            case 10:
                return .3;
        }

        // past 10 (Town Defense fellowships): 10 fellows share 300% between them, and so does any larger fellowship
        return memberCount > 10 ? 3.0 / memberCount : 1.0;
    }

    private static bool IsShrouded(Player player) => player.EnchantmentManager.HasSpell((int)SpellId.Shrouded);

    /// <summary>
    /// A Shrouded fellow gets no XP from the others' kills, only their own share of their own
    /// </summary>
    private static bool ReceivesShare(Player member, Player earner) => member == earner || !IsShrouded(member);

    public const int MaxDistance = 600;

    /// <summary>
    /// Returns the amount to scale the XP for a fellow
    /// based on distance from the earner
    /// </summary>
    public double GetDistanceScalar(Player earner, Player fellow, XpType xpType)
    {
        if (earner == null || fellow == null)
        {
            return 0.0f;
        }

        if (xpType == XpType.Quest)
        {
            return 1.0f;
        }

        // Whoever is in another instance is not there, however close their coordinates are
        if (earner.InstanceId != fellow.InstanceId)
        {
            return 0.0f;
        }

        // https://asheron.fandom.com/wiki/Announcements_-_2004/01_-_Mirror,_Mirror#Rollout_Article

        // If they are indoors while you are outdoors, or vice-versa.
        if (earner.Location.Indoors != fellow.Location.Indoors)
        {
            return 0.0f;
        }

        // If you are both indoors but in different landblocks.
        if (
            earner.Location.Indoors
            && fellow.Location.Indoors
            && earner.Location.Landblock != fellow.Location.Landblock
        )
        {
            return 0.0f;
        }

        var dist = earner.Location.Distance2D(fellow.Location);

        if (dist >= MaxDistance * 2.0f)
        {
            return 0.0f;
        }

        if (dist <= MaxDistance)
        {
            return 1.0f;
        }

        var scalar = 1.0f - (dist - MaxDistance) / MaxDistance;

        return Math.Max(0.0f, scalar);
    }

    /// <summary>
    /// Returns fellows within radar range (75 units outdoors, 25 units indoors)
    /// </summary>
    public List<Player> WithinRange(Player player, bool includeSelf = false)
    {
        var fellows = GetFellowshipMembers();

        var landblockRange = PropertyManager.GetBool("fellow_kt_landblock").Item;

        var results = new List<Player>();

        foreach (var fellow in fellows.Values)
        {
            if (player == fellow && !includeSelf)
            {
                continue;
            }

            // Whoever is in another instance is not near, however close their coordinates are
            if (player.InstanceId != fellow.InstanceId)
            {
                continue;
            }

            var shareable =
                player == fellow || landblockRange
                    ? player.CurrentLandblock == fellow.CurrentLandblock
                        || player.Location.DistanceTo(fellow.Location) <= 192.0f
                    : player.Location.Distance2D(fellow.Location) <= player.CurrentRadarRange
                        && player.ObjMaint.VisibleObjectsContainsKey(fellow.Guid.Full); // 2d visible distance / radar range?

            if (shareable)
            {
                results.Add(fellow);
            }
        }
        return results;
    }

    /// <summary>
    /// Called when someone in the fellowship levels up
    /// </summary>
    public void OnFellowLevelUp(Player player)
    {
        CalculateXPSharing();

        var fellowshipMembers = GetFellowshipMembers();

        foreach (var fellow in fellowshipMembers.Values)
        {
            if (fellow == player)
            {
                continue;
            }

            fellow.Session.Network.EnqueueSend(
                new GameMessageSystemChat($"{player.Name} is now level {player.Level}!", ChatMessageType.Broadcast)
            );
        }
    }

    public void OnVitalUpdate(Player player)
    {
        // cap max update interval?

        var fellowshipMembers = GetFellowshipMembers();

        foreach (var fellow in fellowshipMembers.Values)
        {
            if (fellow.FellowshipPanelOpen)
            {
                fellow.Session.Network.EnqueueSend(
                    new GameEventFellowshipUpdateFellow(fellow.Session, player, ShareLoot, FellowUpdateType.Vitals)
                );
            }
        }
    }

    public void OnDeath(Player player)
    {
        var fellowshipMembers = GetFellowshipMembers();

        foreach (var fellow in fellowshipMembers.Values)
        {
            if (fellow != player)
            {
                fellow.Session.Network.EnqueueSend(
                    new GameMessageSystemChat($"Your fellow {player.Name} has died!", ChatMessageType.Broadcast)
                );
            }
        }
    }

    public Dictionary<uint, Player> GetFellowshipMembers()
    {
        var results = new Dictionary<uint, Player>();
        var dropped = new HashSet<uint>();

        foreach (var kvp in FellowshipMembers)
        {
            var playerGuid = kvp.Key;
            var playerRef = kvp.Value;

            playerRef.TryGetTarget(out var player);

            if (player != null && player.Session != null && player.Session.Player != null && player.Fellowship != null)
            {
                results.Add(playerGuid, player);
            }
            else
            {
                dropped.Add(playerGuid);
            }
        }

        // TODO: process dropped list
        if (dropped.Count > 0)
        {
            ProcessDropList(FellowshipMembers, dropped);
        }

        return results;
    }

    public void ProcessDropList(Dictionary<uint, WeakReference<Player>> fellowshipMembers, HashSet<uint> fellowGuids)
    {
        foreach (var fellowGuid in fellowGuids)
        {
            var offlinePlayer = PlayerManager.FindByGuid(fellowGuid);
            var offlineName = offlinePlayer != null ? offlinePlayer.Name : "NULL";

            _log.Warning("Dropped fellow because player offline. {Player}", offlineName);
            fellowshipMembers.Remove(fellowGuid);
        }
        if (fellowGuids.Contains(FellowshipLeaderGuid))
        {
            AssignNewLeader(null, null);
        }

        CalculateXPSharing();
        UpdateAllMembers();
    }
}

public static class FellowshipExtensions
{
    private static readonly HashComparer hashComparer = new HashComparer(32);

    public static void Write(this BinaryWriter writer, Dictionary<uint, int> departedFellows)
    {
        PackableHashTable.WriteHeader(writer, departedFellows.Count, hashComparer.NumBuckets);

        var sorted = new SortedDictionary<uint, int>(departedFellows, hashComparer);

        foreach (var departed in sorted)
        {
            writer.Write(departed.Key);
            writer.Write(departed.Value);
        }
    }
}
