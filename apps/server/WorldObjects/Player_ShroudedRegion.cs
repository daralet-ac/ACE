using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Server.Entity;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

partial class Player
{
    private const double ShroudedRegionWarningSeconds = 30;

    /// <summary>
    /// How long after the first warning a player may be sent back, so nobody who arrives deep inside leaves without a word
    /// </summary>
    private const double ShroudedRegionGraceSeconds = 10;

    /// <summary>
    /// The last place outside the Shrouded regions the player stood on
    /// </summary>
    private Position _lastOutsideShroudedRegion;

    private double? _shroudedRegionEnteredAt;
    private double _shroudedRegionNextWarningAt;

    /// <summary>
    /// The player is above the level that may enter without it, and doesn't have the Shroud
    /// </summary>
    public bool NeedsShroudInRegions() =>
        (Level ?? 1) > PropertyManager.GetLong("shrouded_region_free_level").Item && !IsShrouded();

    /// <summary>
    /// Warns a player who needs the Shroud at the edge of a Shrouded region, and sends them back from further in.
    /// Call on the player's heartbeat.
    /// </summary>
    private void ShroudedRegionTick(double currentUnixTime)
    {
        if (InstanceId != Landblock.PersistentInstance || Teleporting || Location == null)
        {
            return;
        }

        var region = ShroudedRegions.FindActive(Location);

        if (region == null)
        {
            _shroudedRegionEnteredAt = null;

            if (!Location.Indoors && PhysicsObj != null && PhysicsObj.TransientState.HasFlag(Physics.TransientStateFlags.OnWalkable))
            {
                _lastOutsideShroudedRegion = new Position(Location);
            }

            return;
        }

        if (!Attackable || !NeedsShroudInRegions())
        {
            _shroudedRegionEnteredAt = null;
            return;
        }

        if (_shroudedRegionEnteredAt == null)
        {
            _shroudedRegionEnteredAt = currentUnixTime;
            _shroudedRegionNextWarningAt = 0;
        }

        var sendBack =
            !region.IsEdge(Location.LandblockId.Landblock)
            && currentUnixTime - _shroudedRegionEnteredAt.Value >= ShroudedRegionGraceSeconds;

        if (sendBack)
        {
            var exit = GetShroudedRegionExit(region);

            if (exit != null)
            {
                Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"{region.Name} will not have you as you are. Without a Shroud, you are cast back the way you came.",
                        ChatMessageType.System
                    )
                );
                PlayParticleEffect(PlayScript.PortalStorm, Guid);
                WorldManager.ThreadSafeTeleport(this, exit);

                _shroudedRegionEnteredAt = null;
                return;
            }
        }

        if (currentUnixTime >= _shroudedRegionNextWarningAt)
        {
            _shroudedRegionNextWarningAt = currentUnixTime + ShroudedRegionWarningSeconds;

            Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"{region.Name} presses back against you. You are too strong to go further without a Shroud.",
                    ChatMessageType.System
                )
            );
            PlayParticleEffect(PlayScript.PortalStorm, Guid);
        }
    }

    private Position GetShroudedRegionExit(ShroudedRegion region)
    {
        if (_lastOutsideShroudedRegion != null && ShroudedRegions.FindActive(_lastOutsideShroudedRegion) == null)
        {
            return new Position(_lastOutsideShroudedRegion);
        }

        var (worldX, worldY) = EsperMountainsZone.NsEwToWorld(region.Exit.NorthSouth, region.Exit.EastWest);

        return WorldManager.TryBuildGroundedPosition(worldX, worldY, 0.5f, out var position, out _) ? position : null;
    }
}
