using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;

namespace ACE.Server.WorldObjects;

partial class WorldObject
{
    /// <summary>
    /// Updates an item made before the skill rework, when it's loaded or created:
    /// <list type="bullet">
    /// <item>The Thievery gear mod was removed, so an item that has one gets it added to its Deception mod instead.</item>
    /// <item>A Sigil Puzzle Box of Treachery was a Thievery trinket, and is now a Deception one.</item>
    /// </list>
    /// </summary>
    private void MigrateSkillReworkItem()
    {
        MigrateThieveryArmorMod();
        MigrateThieveryTreacheryTrinket();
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
}
