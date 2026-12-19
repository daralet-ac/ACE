using System;
using System.Linq;
using System.Text;
using ACE.Common;
using ACE.Entity.Enum;
using ACE.Server.Entity;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.WorldObjects.Entity;

namespace ACE.Server.WorldObjects;

partial class Creature
{
    /// <summary>
    /// Returns the mana cost of a spell. Any health/stamina the cost earns back is returned in <paramref name="refund"/>,
    /// to be granted with <see cref="ApplyManaCastRefund"/> once the mana is actually spent.
    /// </summary>
    public uint CalculateManaUsage(Spell spell, WorldObject target, out ManaCastRefund refund)
    {
        refund = ManaCastRefund.None;

        var debugTrace = (this as Player)?.DebugSpellcasting == true ? new ManaUsageTrace() : null;

        var baseCost = GetBaseManaCost(spell, debugTrace);

        baseCost += GetPerTargetManaCost(spell, target);

        if (debugTrace != null)
        {
            debugTrace.CostAfterSpecialAdds = baseCost;
            debugTrace.StanceInfo = "none";
        }

        baseCost = ApplyStanceManaModifier(baseCost, debugTrace);

        if (debugTrace != null)
        {
            debugTrace.CostAfterStance = baseCost;
        }

        var abilityPenaltyMod = GetCombatAbilityManaPenalty();

        var manaCostMultiplierProp = PropertyManager.GetDouble("mana_cost_multiplier").Item;
        var manaCostMultiplier = manaCostMultiplierProp + abilityPenaltyMod;

        // Mana Conversion
        var manaConversion = GetCreatureSkill(Skill.ManaConversion);

        // Casting difficulty for the mana conversion check comes from the spell's actual Power
        // (portal.dat casting difficulty), not the bucketed 1-7 spell tier.
        var difficulty = spell.Power;

        if (debugTrace != null)
        {
            debugTrace.AbilityPenaltyMod = abilityPenaltyMod;
            debugTrace.ManaCostMultiplierProp = manaCostMultiplierProp;
            debugTrace.ManaCostMultiplier = manaCostMultiplier;
            debugTrace.Difficulty = difficulty;
            debugTrace.ManaConversionCurrent = manaConversion.Current;
        }

        if (
            manaConversion.AdvancementClass < SkillAdvancementClass.Trained
            || spell.Flags.HasFlag(SpellFlags.IgnoresManaConversion)
        )
        {
            var untrainedManaCost = Convert.ToUInt32(baseCost * manaCostMultiplier);

            if (debugTrace != null)
            {
                debugTrace.ManaConversionApplied = false;
                debugTrace.ManaConversionSkipReason =
                    manaConversion.AdvancementClass < SkillAdvancementClass.Trained
                        ? $"Mana Conversion not trained (AdvancementClass {manaConversion.AdvancementClass})"
                        : "spell has SpellFlags.IgnoresManaConversion";
                debugTrace.CostAfterConversion = baseCost;
                debugTrace.FinalManaCost = untrainedManaCost;
                LogManaUsageTrace((Player)this, spell, target, debugTrace);
            }

            return untrainedManaCost;
        }

        var mana_conversion_skill = GetEffectiveManaConversionSkill(manaConversion, debugTrace);

        // Final Calculation
        var manaCost = GetManaCost(this, difficulty, baseCost, mana_conversion_skill, out refund, debugTrace);

        var finalManaCost = Convert.ToUInt32(manaCost * manaCostMultiplier);

        if (debugTrace != null)
        {
            debugTrace.FinalManaCost = finalManaCost;
            LogManaUsageTrace((Player)this, spell, target, debugTrace);
        }

        return finalManaCost;
    }

    /// <summary>
    /// The spell's base mana cost with the armor resource penalty (except portal magic).
    /// A spell built into the equipped casting implement costs the implement's ItemManaCost instead.
    /// </summary>
    private uint GetBaseManaCost(Spell spell, ManaUsageTrace debugTrace)
    {
        var baseCost = spell.BaseMana;
        if (debugTrace != null)
        {
            debugTrace.SpellBaseMana = baseCost;
        }

        var manaResourcePen = 1.0f;
        if (spell.School != MagicSchool.PortalMagic)
        {
            manaResourcePen = (float)(1 + GetArmorResourcePenalty());
        }

        baseCost = (uint)(baseCost * manaResourcePen);

        // for casting spells built into a casting implement, use the ItemManaCost
        var castItem = GetEquippedWand();
        if (castItem != null && (castItem.SpellDID ?? 0) == spell.Id)
        {
            baseCost = (uint)(castItem.ItemManaCost ?? 0);
            if (debugTrace != null)
            {
                debugTrace.CastItemManaSubstitution = $"{castItem.Name} ItemManaCost={castItem.ItemManaCost ?? 0}";
            }
        }

        // Lacquer (Woodworking) on the caster
        if (castItem != null && spell.School != MagicSchool.PortalMagic)
        {
            baseCost = (uint)Math.Round(baseCost * WeaponTreatment.GetManaCostMod(castItem));
        }

        // Spellweave (Weaving) on worn armor
        if (spell.School != MagicSchool.PortalMagic)
        {
            baseCost = (uint)Math.Round(baseCost * ArmorPatch.GetSpellweaveManaCostMod(this));
        }

        if (debugTrace != null)
        {
            debugTrace.CostAfterResourceAndItem = baseCost;
        }

        return baseCost;
    }

    /// <summary>
    /// The extra cost for each thing the spell affects: each enchantable armor piece and shield of the target player
    /// for portal magic armor and resistance spells, and each fellow in range for fellowship spells
    /// </summary>
    private uint GetPerTargetManaCost(Spell spell, WorldObject target)
    {
        if (
            (spell.School == MagicSchool.PortalMagic)
            && (spell.MetaSpellType == SpellType.Enchantment)
            && (spell.Category >= SpellCategory.ArmorValueRaising)
            && (spell.Category <= SpellCategory.AcidicResistanceLowering)
            && target is Player targetPlayer
        )
        {
            var numTargetItems = targetPlayer.EquippedObjects.Values.Count(i =>
                (i is Clothing || i.IsShield) && i.IsEnchantable
            );

            return spell.ManaMod * (uint)numTargetItems;
        }

        if (spell.IsFellowshipSpell)
        {
            var numFellows = 0;
            if (this is Player { Fellowship: not null } player)
            {
                var magicSkill = GetCreatureSkill(spell.School).Current;
                var maxRange = spell.GetMaxCastRange(magicSkill);

                foreach (var fellowshipMember in player.Fellowship.GetFellowshipMembers().Values)
                {
                    if (fellowshipMember == this)
                    {
                        continue;
                    }

                    if (GetDistance(fellowshipMember) < maxRange)
                    {
                        numFellows++;
                    }
                }
            }

            return spell.ManaMod * (uint)numFellows;
        }

        return 0;
    }

    /// <summary>
    /// COMBAT ABILITY - Overload: increased cost up to 100% with Overload Charged stacks.
    /// COMBAT ABILITY - Battery: reduced cost up to 50% with Battery Charged stacks, up to 100% if Discharging.
    /// </summary>
    private uint ApplyStanceManaModifier(uint baseCost, ManaUsageTrace debugTrace)
    {
        var playerCaster = this as Player;

        if (playerCaster is { OverloadStanceIsActive: true })
        {
            var manaCostPenalty = (1.0f + playerCaster.ManaChargeMeter);
            baseCost = (uint)(baseCost * manaCostPenalty);
            if (debugTrace != null)
            {
                debugTrace.StanceInfo =
                    $"Overload stance, ManaChargeMeter={playerCaster.ManaChargeMeter:F3}, x{manaCostPenalty:F3}";
            }
        }
        else if (playerCaster is { BatteryStanceIsActive: true })
        {
            var manaCostReduction = (1.0f - playerCaster.ManaChargeMeter * 0.5f);
            baseCost = (uint)(baseCost * manaCostReduction);
            if (debugTrace != null)
            {
                debugTrace.StanceInfo =
                    $"Battery stance, ManaChargeMeter={playerCaster.ManaChargeMeter:F3}, x{manaCostReduction:F3}";
            }
        }
        else if (playerCaster is { BatteryDischargeIsActive: true })
        {
            var manaCostReduction = (1.0f - playerCaster.DischargeLevel);
            baseCost = (uint)(baseCost * manaCostReduction);
            if (debugTrace != null)
            {
                debugTrace.StanceInfo =
                    $"Battery DISCHARGE, DischargeLevel={playerCaster.DischargeLevel:F3}, x{manaCostReduction:F3}";
            }
        }

        return baseCost;
    }

    /// <summary>
    /// Each active non-magic combat ability adds 25% to the mana cost multiplier
    /// </summary>
    private float GetCombatAbilityManaPenalty()
    {
        if (this is not Player playerCaster)
        {
            return 0.0f;
        }

        var phalanxPenaltyMod = playerCaster.PhalanxIsEffective ? 0.25f : 0.0f;
        var provokePenaltyMod = playerCaster.ProvokeIsActive ? 0.25f : 0.0f;
        var ripostePenaltyMod = playerCaster.RiposteIsActive ? 0.25f : 0.0f;
        var furyPenaltyMod = playerCaster.FuryEnrageIsActive ? 0.25f : 0.0f;
        var multiShotPenaltyMod = playerCaster.MultiShotIsActive ? 0.25f : 0.0f;
        var steadyStrikePenaltyMod = playerCaster.SteadyStrikeIsActive ? 0.25f : 0.0f;
        var smokescreenPenaltyMod = playerCaster.SmokescreenIsActive ? 0.25f : 0.0f;
        var backstabPenaltyMod = playerCaster.BackstabIsActive ? 0.25f : 0.0f;
        var shadowFlurryPenaltyMod = playerCaster.ShadowFlurryIsActive ? 0.25f : 0.0f;

        return phalanxPenaltyMod
            + provokePenaltyMod
            + ripostePenaltyMod
            + furyPenaltyMod
            + multiShotPenaltyMod
            + steadyStrikePenaltyMod
            + smokescreenPenaltyMod
            + backstabPenaltyMod
            + shadowFlurryPenaltyMod;
    }

    /// <summary>
    /// Mana Conversion skill, scaled by the caster's weapon and robe Mana Conversion mods
    /// </summary>
    private uint GetEffectiveManaConversionSkill(CreatureSkill manaConversion, ManaUsageTrace debugTrace)
    {
        var robeManaConversionMod = 0.0;
        var robe = EquippedObjects.Values.FirstOrDefault(e => e.CurrentWieldedLocation == EquipMask.Armor);
        if (robe != null)
        {
            robeManaConversionMod = robe.ManaConversionMod ?? 0;
        }

        var weaponManaConversionMod = GetWeaponManaConversionModifier(this);

        var mana_conversion_skill = (uint)
            Math.Round(manaConversion.Current * (weaponManaConversionMod + robeManaConversionMod));

        if (debugTrace != null)
        {
            debugTrace.WeaponManaConversionMod = weaponManaConversionMod;
            debugTrace.RobeManaConversionMod = robeManaConversionMod;
            debugTrace.EffectiveManaConversionSkill = mana_conversion_skill;
        }

        return mana_conversion_skill;
    }

    /// <summary>
    /// Full per-cast breakdown of every factor that changes a spell's mana cost, populated only when
    /// the casting player has toggled <see cref="Player.DebugSpellcasting"/> (admin command "debug-spellcasting").
    /// </summary>
    private class ManaUsageTrace
    {
        public uint SpellBaseMana;
        public string CastItemManaSubstitution;
        public uint CostAfterResourceAndItem;
        public uint CostAfterSpecialAdds;
        public string StanceInfo;
        public uint CostAfterStance;
        public float AbilityPenaltyMod;
        public double ManaCostMultiplierProp;
        public double ManaCostMultiplier;
        public uint Difficulty;
        public uint ManaConversionCurrent;
        public bool ManaConversionApplied = true;
        public string ManaConversionSkipReason;
        public float WeaponManaConversionMod;
        public double RobeManaConversionMod;
        public uint EffectiveManaConversionSkill;
        public double SkillChanceCeiling;
        public double RollFloor;
        public double RawRoll;
        public double ReductionFraction;
        public uint CostBeforeConversion;
        public uint SavedMana;
        public uint CostAfterConversion;
        public bool SpecConversionApplied;
        public int SpecConversionAmount;
        public bool EvasiveStaminaRefundApplied;
        public uint EvasiveStaminaRefundAmount;
        public uint FinalManaCost;
    }

    private void LogManaUsageTrace(Player player, Spell spell, WorldObject target, ManaUsageTrace t)
    {
        var totalSaved = (long)t.SpellBaseMana - t.FinalManaCost;
        var totalPct = t.SpellBaseMana > 0 ? (double)totalSaved / t.SpellBaseMana * 100 : 0;

        var lines = new System.Collections.Generic.List<string>();

        if (!t.ManaConversionApplied)
        {
            lines.Add(
                $"[ManaDbg] {spell.Name} L{spell.Level} pow{t.Difficulty}: base {t.SpellBaseMana}"
                    + $" -> stance {t.CostAfterStance} -> MC SKIPPED ({t.ManaConversionSkipReason})"
                    + $" -> x{t.ManaCostMultiplier:F3} = {t.FinalManaCost}  (saved {totalSaved}, {totalPct:F0}%)"
            );
        }
        else
        {
            lines.Add(
                $"[ManaDbg] {spell.Name} L{spell.Level} pow{t.Difficulty}: base {t.SpellBaseMana}"
                    + $" -> res/item {t.CostAfterResourceAndItem} -> +adds {t.CostAfterSpecialAdds}"
                    + $" -> stance {t.CostAfterStance} -> conv {t.CostAfterConversion}"
                    + $" -> x{t.ManaCostMultiplier:F3} = {t.FinalManaCost}  (saved {totalSaved}, {totalPct:F0}%)"
            );

            var gap = (long)t.EffectiveManaConversionSkill - t.Difficulty;
            lines.Add(
                $"[ManaDbg]  MC {t.ManaConversionCurrent} x(wpn {t.WeaponManaConversionMod:F3} + robe {t.RobeManaConversionMod:F3})"
                    + $" = eff {t.EffectiveManaConversionSkill} vs {t.Difficulty}  gap {gap}"
                    + $"  c {t.SkillChanceCeiling:F3} roll {t.RawRoll:F3} in[{t.RollFloor:F3},{t.SkillChanceCeiling:F3}]"
                    + $" frac {t.ReductionFraction:F3}  saved {t.SavedMana}/{t.CostBeforeConversion}"
            );
        }

        var extras = new StringBuilder();
        if (t.StanceInfo != null && t.StanceInfo != "none")
        {
            extras.Append("stance[").Append(t.StanceInfo).Append("] ");
        }

        if (t.AbilityPenaltyMod != 0f || t.ManaCostMultiplierProp != 1.0)
        {
            extras.Append($"mult=prop {t.ManaCostMultiplierProp:F3}+abilPen {t.AbilityPenaltyMod:F3} ");
        }

        if (t.CastItemManaSubstitution != null)
        {
            extras.Append("itemManaCost[").Append(t.CastItemManaSubstitution).Append("] ");
        }

        if (t.SpecConversionApplied)
        {
            extras.Append($"spec+{t.SpecConversionAmount}hp/sp ");
        }

        if (t.EvasiveStaminaRefundApplied)
        {
            extras.Append($"evasive+{t.EvasiveStaminaRefundAmount}sp ");
        }

        if (extras.Length > 0)
        {
            lines.Add("[ManaDbg]  " + extras.ToString().TrimEnd());
        }

        _log.Information(string.Join("\n", lines));

        foreach (var line in lines)
        {
            player.Session?.Network.EnqueueSend(new GameMessageSystemChat(line, ChatMessageType.Magic));
        }
    }

    /// <summary>
    /// Grants the health/stamina earned by a spell's mana cost. Call only when that mana has actually been spent.
    /// </summary>
    public void ApplyManaCastRefund(ManaCastRefund refund)
    {
        if (refund.Health != 0)
        {
            UpdateVitalDelta(Health, refund.Health);
        }

        if (refund.Stamina != 0)
        {
            UpdateVitalDelta(Stamina, refund.Stamina);
        }
    }

    private static uint GetManaCost(
        Creature caster,
        uint difficulty,
        uint manaCost,
        uint manaConv,
        out ManaCastRefund refund,
        ManaUsageTrace trace = null
    )
    {
        refund = ManaCastRefund.None;

        if (trace != null)
        {
            trace.CostBeforeConversion = manaCost;
        }

        if (manaConv == 0 || manaCost <= 1)
        {
            if (trace != null)
            {
                trace.ManaConversionApplied = false;
                trace.ManaConversionSkipReason =
                    manaConv == 0 ? "effective mana conversion skill rounded to 0" : "cost <= 1";
                trace.CostAfterConversion = manaCost;
            }

            return manaCost;
        }

        var manaConModCeiling = SkillCheck.GetSkillChance(manaConv, difficulty);
        var manaConModFloor = manaConModCeiling * 0.5;
        var rawRoll = ThreadSafeRandom.Next((float)manaConModFloor, (float)manaConModCeiling);
        var savedMana = MagicFormulas.GetManaConversionSavings(manaCost, rawRoll, out var reductionRoll);

        manaCost -= savedMana;

        if (trace != null)
        {
            trace.SkillChanceCeiling = manaConModCeiling;
            trace.RollFloor = manaConModFloor;
            trace.RawRoll = rawRoll;
            trace.ReductionFraction = reductionRoll;
            trace.SavedMana = savedMana;
        }

        // SPEC BONUS - Mana Conversion: half of the saved mana is returned as health and stamina
        if (
            caster.GetCreatureSkill(Skill.ManaConversion).AdvancementClass == SkillAdvancementClass.Specialized
            && manaCost <= caster.Mana.Current
        )
        {
            var conversionAmount = MagicFormulas.GetSpecManaConversionRefund(savedMana);
            refund = new ManaCastRefund(refund.Health + conversionAmount, refund.Stamina + conversionAmount);
            if (trace != null)
            {
                trace.SpecConversionApplied = true;
                trace.SpecConversionAmount = conversionAmount;
            }
        }

        // COMBAT ABILITY - Evasive Stance: the mana cost is also returned as stamina
        if (caster is Player { EvasiveStanceIsActive: true })
        {
            refund = refund with { Stamina = refund.Stamina + (int)manaCost };
            if (trace != null)
            {
                trace.EvasiveStaminaRefundApplied = true;
                trace.EvasiveStaminaRefundAmount = manaCost;
            }
        }

        var clamped = Math.Max(manaCost, 1);
        if (trace != null)
        {
            trace.CostAfterConversion = clamped;
        }

        return clamped;
    }
}
