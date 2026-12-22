using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Factories;

namespace ACE.Server.WorldObjects;

partial class WorldObject
{
    /// <summary>
    /// Updates an item made before the skill rework, when it's loaded or created:
    /// <list type="bullet">
    /// <item>The Thievery gear mod was removed, so an item that has one gets it added to its Deception mod instead.</item>
    /// <item>A Sigil Puzzle Box of Treachery was a Thievery trinket, and is now a Deception one.</item>
    /// <item>Treachery moved from Puzzle Boxes to Goggles, so a box that has it becomes a pair of Goggles.</item>
    /// </list>
    /// </summary>
    private void MigrateSkillReworkItem()
    {
        MigrateThieveryArmorMod();
        MigrateThieveryTreacheryTrinket();
        MigrateTreacheryPuzzleBox();
    }

    private void MigrateThieveryArmorMod()
    {
        var thievery = GetProperty(PropertyFloat.ArmorThieveryMod);
        var baseThievery = GetProperty(PropertyFloat.BaseArmorThieveryMod);

        if (thievery == null && baseThievery == null)
        {
            return;
        }

        var deception = SkillRework.MergeThieveryIntoDeception(ArmorDeceptionMod, thievery);
        if (deception != ArmorDeceptionMod)
        {
            ArmorDeceptionMod = deception;
        }

        var baseDeception = SkillRework.MergeThieveryIntoDeception(BaseArmorDeceptionMod, baseThievery);
        if (baseDeception != BaseArmorDeceptionMod)
        {
            BaseArmorDeceptionMod = baseDeception;
        }

        RemoveProperty(PropertyFloat.ArmorThieveryMod);
        RemoveProperty(PropertyFloat.BaseArmorThieveryMod);
    }

    private void MigrateThieveryTreacheryTrinket()
    {
        if (
            GetProperty(PropertyString.SigilTrinketAllowedSpecializedSkills) != SkillRework.OldTreacheryAllowedSkills
            || GetProperty(PropertyInt.SigilTrinketEffectId) != SkillRework.OldTreacheryEffectId
        )
        {
            return;
        }

        SetProperty(PropertyString.SigilTrinketAllowedSpecializedSkills, ((int)Skill.Deception).ToString());
        SetProperty(PropertyInt.SigilTrinketEffectId, (int)SigilTrinketDeceptionEffect.Treachery);
    }

    /// <summary>
    /// The item keeps its Puzzle Box WCID; its name, icon, trinket type and reserved vitals become those of Goggles. Goggles
    /// reserve mana where a Puzzle Box reserves health, and twice as much of it (see MutateSigilTrinket).
    /// </summary>
    private void MigrateTreacheryPuzzleBox()
    {
        if (
            GetProperty(PropertyInt.SigilTrinketType) != (int)SigilTrinketType.PuzzleBox
            || GetProperty(PropertyString.SigilTrinketAllowedSpecializedSkills) != ((int)Skill.Deception).ToString()
            || GetProperty(PropertyInt.SigilTrinketEffectId) != (int)SigilTrinketDeceptionEffect.Treachery
        )
        {
            return;
        }

        SetProperty(PropertyInt.SigilTrinketType, (int)SigilTrinketType.Goggles);
        SetProperty(PropertyDataId.Icon, SigilTrinketConfig.IconColorIds[(int)SigilTrinketType.Goggles]["green"]);

        var name = GetProperty(PropertyString.Name);
        if (name != null)
        {
            SetProperty(PropertyString.Name, name.Replace("Puzzle Box", "Goggles"));
        }

        var healthReserved = GetProperty(PropertyFloat.SigilTrinketHealthReserved);
        if (healthReserved != null)
        {
            SetProperty(PropertyFloat.SigilTrinketManaReserved, healthReserved.Value * 2);
            RemoveProperty(PropertyFloat.SigilTrinketHealthReserved);
        }
    }
}
