using ACE.Common;
using ACE.Database.Models.World;
using ACE.Server.Factories.Tables.Wcids;
using ACE.Server.WorldObjects;

namespace ACE.Server.Factories;

public static partial class LootGenerationFactory
{
    /// <summary>
    /// The legacy loot system's animal parts. It has no creature, so it rolls hide, meat or bone like an unplaced creature.
    /// </summary>
    private static WorldObject CreateAnimalParts(TreasureDeath profile)
    {
        var amount = ThreadSafeRandom.Next(1, 2);

        var wo = WorldObjectFactory.CreateNewWorldObject((uint)AnimalPartsWcids.Roll(profile.Tier));
        wo?.SetStackSize(amount);

        return wo;
    }
}
