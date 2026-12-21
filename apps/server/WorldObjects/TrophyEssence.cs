using System;
using System.Collections.Generic;
using ACE.Common;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Factories;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;
using Serilog;
using MotionCommand = ACE.Entity.Enum.MotionCommand;

namespace ACE.Server.WorldObjects;

public class TrophyEssence : WorldObject
{
    private static readonly ILogger _log = Log.ForContext(typeof(TrophyEssence));

    // Seven grades. The four older bundles are grades 1, 3, 5 and 7; grades 2, 4 and 6 are 1064000-1064023.
    // Each bundle is followed by its three consumables: cooking Steak (health), Pepper Steak (stamina),
    // Brined Steak (mana); alchemy Mana, Health and Stamina potions.
    public const int GradeCount = 7;

    private static readonly uint[] CookBundleByGrade = [1053936, 1064000, 1053940, 1064004, 1053944, 1064008, 1053948];
    private static readonly uint[] AlchBundleByGrade = [1053956, 1064012, 1053960, 1064016, 1053964, 1064020, 1053968];

    private static readonly PropertyAttribute2nd[] CookVitals = [PropertyAttribute2nd.Health, PropertyAttribute2nd.Stamina, PropertyAttribute2nd.Mana];
    private static readonly PropertyAttribute2nd[] AlchVitals = [PropertyAttribute2nd.Mana, PropertyAttribute2nd.Health, PropertyAttribute2nd.Stamina];

    // the grade spells, I to VII, per vital (Health, Stamina, Mana)
    private static readonly uint[][] FoodGradeSpells =
    [
        [6511, 6870, 6512, 6871, 6513, 6872, 6514],
        [6515, 6873, 6516, 6874, 6517, 6875, 6518],
        [6519, 6876, 6520, 6877, 6521, 6878, 6522],
    ];

    private static readonly uint[][] PotionGradeSpells =
    [
        [6673, 6879, 6674, 6880, 6675, 6881, 6676],
        [6677, 6882, 6678, 6883, 6679, 6884, 6680],
        [6681, 6885, 6682, 6886, 6683, 6887, 6684],
    ];

    private static readonly HashSet<uint> ValidCookTargets = BuildTargets(CookBundleByGrade);

    private static readonly HashSet<uint> ValidAlchTargets = BuildTargets(AlchBundleByGrade);

    private static HashSet<uint> BuildTargets(uint[] bundles)
    {
        var targets = new HashSet<uint>();

        foreach (var bundle in bundles)
        {
            targets.UnionWith(new[] { bundle + 1, bundle + 2, bundle + 3 });
        }

        return targets;
    }

    public static bool IsCookConsumable(uint wcid)
    {
        return ValidCookTargets.Contains(wcid)
            || (wcid >= FoodSpellOutputBase && wcid < PotionSpellOutputBase)
            || (wcid >= NewFoodSpellOutputBase && wcid < NewFoodSpellOutputBase + NewGrades * 3 * CookSpellCount * TierCount);
    }

    public static bool IsAlchConsumable(uint wcid)
    {
        return ValidAlchTargets.Contains(wcid)
            || (wcid >= PotionSpellOutputBase && wcid < FoodSuddenOutputBase)
            || (wcid >= NewPotionSpellOutputBase && wcid < NewPotionSpellOutputBase + NewGrades * 3 * AlchSpellCount * TierCount);
    }

    private static readonly int[] DifficultyByQuality =
    [
    //  Q1  Q2  Q3  Q4  Q5   Q6   Q7   Q8   Q9  Q10
        0, 20, 40, 60, 80, 100, 130, 160, 190, 220
    ];

    // Output WCID ranges, one distinct WCID per quality tier (1-10) so that different-quality crafted
    // items never share a WCID and can never be conflated/merged by the client:
    // spell foods 1060000-1061319 (12 bases × 11 spells × 10 tiers),
    // spell potions 1061320-1063599 (12 bases × 19 spells × 10 tiers),
    // Sudden foods 1063600-1063959 (12 bases × 3 vitals × 10 tiers).
    private const uint FoodSpellOutputBase   = 1060000u;
    private const uint PotionSpellOutputBase = 1061320u;
    private const uint FoodSuddenOutputBase  = 1063600u;

    // grades 2, 4 and 6 (base indexes 12-20) have their own blocks, laid out the same way
    private const uint NewFoodSpellOutputBase   = 1064100u;
    private const uint NewPotionSpellOutputBase = 1065100u;
    private const uint NewFoodSuddenOutputBase  = 1066900u;
    private const int OldBaseCount = 12;
    private const int NewGrades = 3;

    private const int CookSpellCount = 11;
    private const int AlchSpellCount = 19;
    private const int VitalCount     = 3;
    private const int TierCount      = 10;

    /// <summary>
    /// Maps each cooking target WCID to its row index in the food variant WCID table: 0-11 for grades 1, 3, 5
    /// and 7 (Steak, Pepper, Brined per grade), 12-20 for grades 2, 4 and 6.
    /// </summary>
    private static readonly Dictionary<uint, int> TargetFoodBaseIndex = BuildBaseIndex(CookBundleByGrade, [1, 2, 3]);

    /// <summary>
    /// Maps each alchemy target WCID to its row index in the potion variant WCID table, ordered
    /// Health/Stamina/Mana per grade, with the same split as the food table.
    /// </summary>
    private static readonly Dictionary<uint, int> TargetPotionBaseIndex = BuildBaseIndex(AlchBundleByGrade, [2, 3, 1]);

    private static Dictionary<uint, int> BuildBaseIndex(uint[] bundles, uint[] offsets)
    {
        var index = new Dictionary<uint, int>();

        for (var grade = 1; grade <= GradeCount; grade++)
        {
            var row = grade % 2 == 1 ? (grade - 1) / 2 * 3 : OldBaseCount + (grade / 2 - 1) * 3;

            for (var i = 0; i < 3; i++)
            {
                index[bundles[grade - 1] + offsets[i]] = row + i;
            }
        }

        return index;
    }

    /// <summary>
    /// Maps the Q1 base spell ID for each cooking buff to its column index (0-10).
    /// </summary>
    private static readonly Dictionary<uint, int> CookBaseSpellIndex = new()
    {
        { (uint)SpellId.CookFoodStrength1,     0  },
        { (uint)SpellId.CookFoodEndurance1,    1  },
        { (uint)SpellId.CookFoodCoordination1, 2  },
        { (uint)SpellId.CookFoodQuickness1,    3  },
        { (uint)SpellId.CookFoodFocus1,        4  },
        { (uint)SpellId.CookFoodSelf1,         5  },
        { (uint)SpellId.CookFoodWarMagic1,     6  },
        { (uint)SpellId.CookFoodLifeMagic1,    7  },
        { (uint)SpellId.CookFoodRun1,          8  },
        { (uint)SpellId.CookFoodJump1,         9  },
        { (uint)SpellId.CookFoodThievery1,     10 },
    };

    private static readonly Dictionary<uint, int> CookLongSpellIndex = new()
    {
        { (uint)SpellId.CookFoodStrength1,     0  },
        { (uint)SpellId.CookFoodEndurance1,    1  },
        { (uint)SpellId.CookFoodCoordination1, 2  },
        { (uint)SpellId.CookFoodQuickness1,    3  },
        { (uint)SpellId.CookFoodFocus1,        4  },
        { (uint)SpellId.CookFoodSelf1,         5  },
    };

    /// <summary>
    /// Maps the Q1 base spell ID for each alchemy buff to its column index (0-18).
    /// </summary>
    private static readonly Dictionary<uint, int> AlchBaseSpellIndex = new()
    {
        { (uint)SpellId.AlchPotionArmorProtection1,       0  },
        { (uint)SpellId.AlchPotionWardProtection1,        1  },
        { (uint)SpellId.AlchPotionHealOverTime1,          2  },
        { (uint)SpellId.AlchPotionStaminaOverTime1,       3  },
        { (uint)SpellId.AlchPotionManaOverTime1,          4  },
        { (uint)SpellId.AlchPotionBloodDrinker1,          5  },
        { (uint)SpellId.AlchPotionSpiritDrinker1,         6  },
        { (uint)SpellId.AlchPotionHeartSeeker1,           7  },
        { (uint)SpellId.AlchPotionSwiftKiller1,           8  },
        { (uint)SpellId.AlchPotionDefender1,              9  },
        { (uint)SpellId.AlchPotionCriticalChance1,        10 },
        { (uint)SpellId.AlchPotionCriticalDamage1,        11 },
        { (uint)SpellId.AlchPotionSlashingProtection1,    12 },
        { (uint)SpellId.AlchPotionPiercingProtection1,    13 },
        { (uint)SpellId.AlchPotionBludgeoningProtection1, 14 },
        { (uint)SpellId.AlchPotionAcidProtection1,        15 },
        { (uint)SpellId.AlchPotionFireProtection1,        16 },
        { (uint)SpellId.AlchPotionColdProtection1,        17 },
        { (uint)SpellId.AlchPotionLightningProtection1,   18 },
    };

    private static readonly Dictionary<uint, int> AlchLongSpellIndex = new()
    {
        { (uint)SpellId.AlchPotionArmorProtection1,       0  },
        { (uint)SpellId.AlchPotionWardProtection1,        1  },
        { (uint)SpellId.AlchPotionSlashingProtection1,    2 },
        { (uint)SpellId.AlchPotionPiercingProtection1,    3 },
        { (uint)SpellId.AlchPotionBludgeoningProtection1, 4 },
        { (uint)SpellId.AlchPotionAcidProtection1,        5 },
        { (uint)SpellId.AlchPotionFireProtection1,        6 },
        { (uint)SpellId.AlchPotionColdProtection1,        7 },
        { (uint)SpellId.AlchPotionLightningProtection1,   8 },
    };

    private static readonly Dictionary<PropertyAttribute2nd, int> VitalToIndex = new()
    {
        { PropertyAttribute2nd.Health,  0 },
        { PropertyAttribute2nd.Stamina, 1 },
        { PropertyAttribute2nd.Mana,    2 },
    };

    private const uint TrophyEssenceWcid = 1053982u;

    /// <summary>
    /// Returns true if the WorldObject is a Trophy Essence item (WCID 1053982).
    /// Used to route use-on-target actions without going through RecipeManager.
    /// </summary>
    public static bool IsTrophyEssence(WorldObject wo) => wo.WeenieClassId == TrophyEssenceWcid;

    /// <summary>
    /// All SpellIds (qualities 1-10) produced by CookFood essences, plus base food spells (qualities 1-4).
    /// Used to identify and dispel previously active Long food buffs.
    /// </summary>
    public static readonly HashSet<uint> AllCookFoodSpellIds = BuildCookFoodLongSpellIds();

    /// <summary>
    /// All SpellIds (qualities 1-10) produced by AlchPotion essences, plus base regeneration spells (qualities 1-4).
    /// Used to identify and dispel previously active Long potion buffs.
    /// </summary>
    public static readonly HashSet<uint> AllAlchPotionSpellIds = BuildAlchPotionLongSpellIds();

    private static HashSet<uint> BuildSpellIdSet(IEnumerable<uint> baseSpellIds)
    {
        var set = new HashSet<uint>();
        foreach (var baseId in baseSpellIds)
        {
            for (var q = 0u; q < 10u; q++)
            {
                set.Add(baseId + q);
            }
        }

        return set;
    }

    private static HashSet<uint> BuildCookFoodLongSpellIds()
    {
        var set = BuildSpellIdSet(CookLongSpellIndex.Keys);
        foreach (var spells in FoodGradeSpells)
        {
            set.UnionWith(spells);
        }
        return set;
    }

    private static HashSet<uint> BuildAlchPotionLongSpellIds()
    {
        var set = BuildSpellIdSet(AlchLongSpellIndex.Keys);
        foreach (var spells in PotionGradeSpells)
        {
            set.UnionWith(spells);
        }
        return set;
    }

    /// <summary>
    /// Maps target WCID to the vital it restores for Chug essences.
    /// </summary>
    private static readonly Dictionary<uint, PropertyAttribute2nd> ChugBoosterEnum = BuildChugVitals();

    private static Dictionary<uint, PropertyAttribute2nd> BuildChugVitals()
    {
        var vitals = new Dictionary<uint, PropertyAttribute2nd>();

        for (var grade = 0; grade < GradeCount; grade++)
        {
            for (var i = 0; i < 3; i++)
            {
                vitals[CookBundleByGrade[grade] + 1 + (uint)i] = CookVitals[i];
                vitals[AlchBundleByGrade[grade] + 1 + (uint)i] = AlchVitals[i];
            }
        }

        return vitals;
    }

    /// <summary>
    /// Returns the boost value for a Chug essence based on the vital type and quality.
    /// Health: quality * 20, Stamina/Mana: quality * 30.
    /// Doubled for essences without a spell effect.
    /// </summary>
    private static int GetChugBoostValue(PropertyAttribute2nd vital, int trophyQuality) => vital switch
    {
        PropertyAttribute2nd.Health => trophyQuality * 20,
        _ => trophyQuality * 30,
    };

    private const int CookingShortSharedCooldown = 10076;
    private const int AlchemyShortSharedCooldown = 10077;
    private const double ShortCooldownDuration = 300;

    // EssenceEffect values matching TrophySolvent.EssenceEffect enum
    private const int EffectLong = 1;
    private const int EffectShort = 2;

    /// <summary>
    /// Maps target WCID to its consumable grade (1-7).
    /// </summary>
    private static readonly Dictionary<uint, int> TargetTier = BuildTargetGrades();

    private static Dictionary<uint, int> BuildTargetGrades()
    {
        var grades = new Dictionary<uint, int>();

        for (var grade = 1; grade <= GradeCount; grade++)
        {
            for (var i = 1u; i <= 3; i++)
            {
                grades[CookBundleByGrade[grade - 1] + i] = grade;
                grades[AlchBundleByGrade[grade - 1] + i] = grade;
            }
        }

        return grades;
    }

    /// <summary>
    /// Returns the lowest consumable grade an essence of this quality can go on. Grades 1, 3, 5 and 7 keep
    /// the old four-grade rule (Q1-2 any, Q3-4 grade 3+, Q5-6 grade 5+, Q7+ grade 7); the new grades sit between.
    /// </summary>
    private static int GetMinimumTier(int trophyQuality) => trophyQuality switch
    {
        <= 1 => 1,
        2    => 2,
        <= 4 => 3,
        5    => 4,
        6    => 5,
        7    => 6,
        _    => 7,
    };

    private static uint? GetOutputFoodWcid(uint targetWcid, uint baseSpellId, int trophyQuality)
    {
        if (!TargetFoodBaseIndex.TryGetValue(targetWcid, out var baseIndex))
        {
            return null;
        }

        if (!CookBaseSpellIndex.TryGetValue(baseSpellId, out var spellIndex))
        {
            return null;
        }

        if (trophyQuality < 1 || trophyQuality > TierCount)
        {
            return null;
        }

        return OutputWcid(FoodSpellOutputBase, NewFoodSpellOutputBase, baseIndex, CookSpellCount, spellIndex, trophyQuality);
    }

    private static uint? GetOutputPotionWcid(uint targetWcid, uint baseSpellId, int trophyQuality)
    {
        if (!TargetPotionBaseIndex.TryGetValue(targetWcid, out var baseIndex))
        {
            return null;
        }

        if (!AlchBaseSpellIndex.TryGetValue(baseSpellId, out var spellIndex))
        {
            return null;
        }

        if (trophyQuality < 1 || trophyQuality > TierCount)
        {
            return null;
        }

        return OutputWcid(PotionSpellOutputBase, NewPotionSpellOutputBase, baseIndex, AlchSpellCount, spellIndex, trophyQuality);
    }

    private static readonly uint[] CookSpellIndexToBaseSpellId = BuildInverseSpellIndex(CookBaseSpellIndex, CookSpellCount);
    private static readonly uint[] AlchSpellIndexToBaseSpellId = BuildInverseSpellIndex(AlchBaseSpellIndex, AlchSpellCount);

    private static uint[] BuildInverseSpellIndex(Dictionary<uint, int> spellIndex, int count)
    {
        var inverse = new uint[count];
        foreach (var kvp in spellIndex)
        {
            inverse[kvp.Value] = kvp.Key;
        }

        return inverse;
    }

    /// <summary>
    /// Reverses GetOutputFoodWcid/GetOutputPotionWcid to recover the SpellId a crafted essence
    /// output item should cast on use, purely from its WCID. Every output WCID encodes exactly
    /// one base/spell/tier combination, so this lets items spawned outside the live crafting flow
    /// (e.g. GM /ci) still carry the correct Spell property. Returns null for WCIDs outside the
    /// two spell-bearing output ranges (this excludes the boost-only "Sudden" chug range, which
    /// has no associated spell).
    /// </summary>
    public static uint? GetSpellIdForOutputWcid(uint wcid)
    {
        if (wcid >= FoodSpellOutputBase && wcid < PotionSpellOutputBase)
        {
            return SpellFromOffset(wcid - FoodSpellOutputBase, CookSpellCount, CookSpellIndexToBaseSpellId);
        }

        if (wcid >= PotionSpellOutputBase && wcid < FoodSuddenOutputBase)
        {
            return SpellFromOffset(wcid - PotionSpellOutputBase, AlchSpellCount, AlchSpellIndexToBaseSpellId);
        }

        if (wcid >= NewFoodSpellOutputBase && wcid < NewFoodSpellOutputBase + NewGrades * 3 * CookSpellCount * TierCount)
        {
            return SpellFromOffset(wcid - NewFoodSpellOutputBase, CookSpellCount, CookSpellIndexToBaseSpellId);
        }

        if (wcid >= NewPotionSpellOutputBase && wcid < NewPotionSpellOutputBase + NewGrades * 3 * AlchSpellCount * TierCount)
        {
            return SpellFromOffset(wcid - NewPotionSpellOutputBase, AlchSpellCount, AlchSpellIndexToBaseSpellId);
        }

        return null;
    }

    private static uint SpellFromOffset(uint offset, int spellCount, uint[] baseSpells)
    {
        var quality = offset % TierCount + 1;
        var spellIndex = (int)(offset / TierCount) % spellCount;
        return baseSpells[spellIndex] + quality - 1;
    }

    /// <summary>
    /// The output WCID for a base row, effect and quality: rows 0-11 in the older block, 12-20 in the new one.
    /// </summary>
    private static uint OutputWcid(uint oldBase, uint newBase, int baseIndex, int perBase, int index, int trophyQuality)
    {
        var (start, row) = baseIndex < OldBaseCount ? (oldBase, baseIndex) : (newBase, baseIndex - OldBaseCount);
        return start + (uint)((row * perBase + index) * TierCount + (trophyQuality - 1));
    }

    private static uint? GetSuddenFoodWcid(uint targetWcid, PropertyAttribute2nd vital, int trophyQuality)
    {
        if (!TargetFoodBaseIndex.TryGetValue(targetWcid, out var baseIndex))
        {
            return null;
        }

        if (!VitalToIndex.TryGetValue(vital, out var vitalIndex))
        {
            return null;
        }

        if (trophyQuality < 1 || trophyQuality > TierCount)
        {
            return null;
        }

        return OutputWcid(FoodSuddenOutputBase, NewFoodSuddenOutputBase, baseIndex, VitalCount, vitalIndex, trophyQuality);
    }

    private static int GetDifficulty(int trophyQuality)
    {
        var index = Math.Clamp(trophyQuality, 1, DifficultyByQuality.Length) - 1;
        return DifficultyByQuality[index];
    }



    /// <summary>
    /// A new biota be created taking all of its values from weenie.
    /// </summary>
    public TrophyEssence(Weenie weenie, ObjectGuid guid)
        : base(weenie, guid)
    {
        SetEphemeralValues();
    }

    /// <summary>
    /// Restore a WorldObject from the database.
    /// </summary>
    public TrophyEssence(Biota biota)
        : base(biota)
    {
        SetEphemeralValues();
    }

    private void SetEphemeralValues() { }

    public override void HandleActionUseOnTarget(Player player, WorldObject target)
    {
        HandleTrophyEssenceCrafting(player, this, target);
    }

    public static void HandleTrophyEssenceCrafting(Player player, WorldObject source, WorldObject target, bool confirmed = false)
    {
        if (player.IsBusy)
        {
            player.SendUseDoneEvent(WeenieError.YoureTooBusy);
            return;
        }

        var isCookTarget = ValidCookTargets.Contains(target.WeenieClassId);
        var isAlchTarget = ValidAlchTargets.Contains(target.WeenieClassId);

        if (!isCookTarget && !isAlchTarget)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"The {target.NameWithMaterial} is not a valid target for this essence.",
                    ChatMessageType.Craft
                )
            );
            player.SendUseDoneEvent();
            return;
        }

        // Check if the target already has an added spell from a TrophyEssence
        if (target.SpellDID != null && target.SpellDID != 0)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"The {target.NameWithMaterial} has already been enhanced with an essence.",
                    ChatMessageType.Craft
                )
            );
            player.SendUseDoneEvent();
            return;
        }

        // Validate essence quality vs target tier
        var trophyQuality = source.TrophyQuality ?? 1;
        var minimumTier = GetMinimumTier(trophyQuality);
        var targetTier = TargetTier.GetValueOrDefault(target.WeenieClassId, 1);

        if (targetTier < minimumTier)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"The {source.NameWithMaterial} is too powerful for the {target.NameWithMaterial}. It requires a stronger consumable.",
                    ChatMessageType.Craft
                )
            );
            player.SendUseDoneEvent();
            return;
        }

        var effectType = source.TrophyEssenceEffectType ?? 0;
        var isLong = effectType == EffectLong;
        var isShort = effectType == EffectShort;

        // Get the spell ID from the essence (may be null for booster-only essences)
        var spellId = source.TrophyEssenceSpellId;

        // Validate the essence's skill matches the target type
        var essenceSkill = (Skill)(source.TrophyEssenceSkill ?? 0);
        if ((isCookTarget && essenceSkill != Skill.Cooking) || (isAlchTarget && essenceSkill != Skill.Alchemy))
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"The {source.NameWithMaterial} cannot be applied to the {target.NameWithMaterial}.",
                    ChatMessageType.Craft
                )
            );
            player.SendUseDoneEvent();
            return;
        }

        if (!isLong && !isShort)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"The {source.NameWithMaterial} cannot be applied to the {target.NameWithMaterial}.",
                    ChatMessageType.Craft
                )
            );
            player.SendUseDoneEvent();
            return;
        }

        var hasSpell = spellId != null && spellId != 0;

        // Determine output WCID before rolling so we can fail early on missing data.
        uint? outputWcid = null;
        var chugVital = PropertyAttribute2nd.Undef;

        if (isShort)
        {
            ChugBoosterEnum.TryGetValue(target.WeenieClassId, out chugVital);
        }

        if (hasSpell)
        {
            var baseSpellId = (uint)(spellId.Value - (trophyQuality - 1));
            outputWcid = isCookTarget
                ? GetOutputFoodWcid(target.WeenieClassId, baseSpellId, trophyQuality)
                : GetOutputPotionWcid(target.WeenieClassId, baseSpellId, trophyQuality);
        }
        else if (isShort && isCookTarget && chugVital != PropertyAttribute2nd.Undef)
        {
            outputWcid = GetSuddenFoodWcid(target.WeenieClassId, chugVital, trophyQuality);
        }

        if (outputWcid == null)
        {
            player.SendTransientError($"No output item found for {source.NameWithMaterial} on {target.NameWithMaterial}.");
            player.SendUseDoneEvent();
            return;
        }

        // Skill check
        var difficulty = GetDifficulty(trophyQuality);
        var craftSkill = isCookTarget ? Skill.Cooking : Skill.Alchemy;
        var skill = player.GetCreatureSkill(craftSkill);
        var playerSkill = (int)skill.Current;
        var successChance = SkillCheck.GetSkillChance(playerSkill, difficulty);

        if (PropertyManager.GetBool("bypass_crafting_checks").Item)
        {
            successChance = 1.0;
        }

        if (!confirmed)
        {
            var showDialog = player.GetCharacterOption(CharacterOption.UseCraftingChanceOfSuccessDialog);

            var confirmationMessage = showDialog
                ? $"You determine that you have a {Math.Round(successChance * 100)} percent chance to succeed.\n\nApplying {source.NameWithMaterial} to {target.NameWithMaterial} will consume both items on failure.\n\n"
                : $"Apply {source.NameWithMaterial} to {target.NameWithMaterial}?\n\nBoth items will be destroyed on failure.\n\n";

            if (!player.ConfirmationManager.EnqueueSend(new Confirmation_CraftInteration(player.Guid, source.Guid, target.Guid), confirmationMessage))
            {
                player.SendUseDoneEvent(WeenieError.ConfirmationInProgress);
                return;
            }

            if (PropertyManager.GetBool("craft_exact_msg").Item)
            {
                var exactMsg = $"You have a {successChance * 100}% chance of applying {source.NameWithMaterial} to {target.NameWithMaterial}.";
                player.Session.Network.EnqueueSend(new GameMessageSystemChat(exactMsg, ChatMessageType.Craft));
            }

            player.SendUseDoneEvent();
            return;
        }

        var actionChain = new ActionChain();
        var animTime = 0.0f;

        player.IsBusy = true;

        if (player.CombatMode != CombatMode.NonCombat)
        {
            var stanceTime = player.SetCombatMode(CombatMode.NonCombat);
            actionChain.AddDelaySeconds(stanceTime);
            animTime += stanceTime;
        }

        animTime += player.EnqueueMotion(actionChain, MotionCommand.ClapHands);

        actionChain.AddAction(
            player,
            () =>
            {
                var success = ThreadSafeRandom.Next(0.0f, 1.0f) < successChance;

                if (!success)
                {
                    player.TryConsumeFromInventoryWithNetworking(source, 1);
                    player.TryConsumeFromInventoryWithNetworking(target, 1);

                    player.Session.Network.EnqueueSend(
                        new GameMessageSystemChat(
                            $"You fail to apply the {source.NameWithMaterial} to the {target.NameWithMaterial}. Both items are destroyed.",
                            ChatMessageType.Craft
                        )
                    );

                    _log.Debug(
                        "[TROPHY_ESSENCE] {PlayerName} failed to apply {SourceName} to {TargetName} | Chance: {Chance}",
                        player.Name,
                        source.NameWithMaterial,
                        target.NameWithMaterial,
                        successChance
                    );

                    Player.TryAwardCraftingXp(player, player.GetCreatureSkill(craftSkill), craftSkill, difficulty, bonusMod: CraftingXp.TrophyEssenceMod, fail: true);
                    return;
                }

                // Create the output item from its pre-built WCID; icons and name are already set,
                // and Spell2 is initialized here but may be cleared or overridden by ApplyShortEffect() for short outputs.
                var mutatedItem = WorldObjectFactory.CreateNewWorldObject(outputWcid.Value);
                if (mutatedItem == null)
                {
                    player.SendTransientError($"Failed to create {target.NameWithMaterial}.");
                    return;
                }

                mutatedItem.SetStackSize(1);

                if (hasSpell)
                {
                    ApplySpellEffect(mutatedItem, spellId.Value);
                }

                if (isShort)
                {
                    ApplyShortEffect(mutatedItem, trophyQuality, isCookTarget, hasSpell, chugVital);
                }

                player.TryConsumeFromInventoryWithNetworking(target, 1);
                player.TryConsumeFromInventoryWithNetworking(source, 1);

                if (!player.TryCreateInInventoryWithNetworking(mutatedItem))
                {
                    player.SendTransientError($"Failed to add {mutatedItem.NameWithMaterial} to inventory.");
                    mutatedItem.Destroy();
                    return;
                }

                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"You successfully apply the {source.NameWithMaterial} to the {mutatedItem.NameWithMaterial}.",
                        ChatMessageType.Craft
                    )
                );

                _log.Debug(
                    "[TROPHY_ESSENCE] {PlayerName} applied {SourceName} to {TargetName} | Effect: {Effect} | Chance: {Chance}",
                    player.Name,
                    source.NameWithMaterial,
                    mutatedItem.NameWithMaterial,
                    isLong ? "Long" : "Short",
                    successChance
                );

                Player.TryAwardCraftingXp(player, player.GetCreatureSkill(craftSkill), craftSkill, difficulty, bonusMod: CraftingXp.TrophyEssenceMod);
            }
        );

        actionChain.AddAction(
            player,
            () =>
            {
                player.IsBusy = false;
            }
        );

        player.EnqueueMotion(actionChain, MotionCommand.Ready);

        actionChain.EnqueueChain();

        player.NextUseTime = DateTime.UtcNow.AddSeconds(animTime);
    }

    private static void ApplySpellEffect(WorldObject target, int spellId)
    {
        target.SetProperty(PropertyDataId.Spell, (uint)spellId);
        target.UiEffects = ACE.Entity.Enum.UiEffects.Magical;
    }

    private static void ApplyShortEffect(WorldObject target, int trophyQuality, bool isCookTarget, bool hasSpell, PropertyAttribute2nd chugVital)
    {
        target.CooldownDuration = ShortCooldownDuration;
        target.CooldownId = isCookTarget ? CookingShortSharedCooldown : AlchemyShortSharedCooldown;

        if (chugVital != PropertyAttribute2nd.Undef)
        {
            target.BoosterEnum = chugVital;
            target.BoostValue = GetChugBoostValue(chugVital, trophyQuality) * (hasSpell ? 1 : 2);

            var verb = target.ItemType == ItemType.Food ? "Eat" : "Drink";
            var vitalName = chugVital switch
            {
                PropertyAttribute2nd.Health  => "Health",
                PropertyAttribute2nd.Stamina => "Stamina",
                PropertyAttribute2nd.Mana    => "Mana",
                _                            => chugVital.ToString(),
            };

            var newFirstSentence = $"{verb} this to restore {vitalName}.";
            var existingUse = target.Use;
            if (string.IsNullOrEmpty(existingUse))
            {
                target.Use = newFirstSentence;
            }
            else
            {
                var dotIndex = existingUse.IndexOf('.');
                target.Use = dotIndex >= 0
                    ? newFirstSentence + existingUse[(dotIndex + 1)..]
                    : newFirstSentence;
            }
        }

        target.Spell2 = null;
    }
}
