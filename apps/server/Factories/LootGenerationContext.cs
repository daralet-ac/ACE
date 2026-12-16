using ACE.Entity.Enum;

namespace ACE.Server.Factories;

    public class LootGenerationContext
    {
        public bool UnstableLoot { get; set; }

        /// <summary>
        /// The dying creature's type, which picks the creature part family an Animal Parts roll drops.
        /// </summary>
        public CreatureType? CreatureType { get; set; }
    }
