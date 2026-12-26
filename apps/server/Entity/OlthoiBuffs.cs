using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Server.Managers;
using ACE.Server.WorldObjects;

namespace ACE.Server.Entity;

/// <summary>
/// The buffs of the Olthoi North captains and the Assault. They are ordinary spells, so they work wherever the player goes.
/// What a spell can't do by itself comes from two server properties: death_persistent_spells keeps them through death, and
/// olthoi_damage_spells makes them add damage to olthoi.
/// </summary>
public static class OlthoiBuffs
{
    private static (string Text, HashSet<int> Spells) _persistent = ("", []);
    private static (string Text, Dictionary<uint, float> Spells) _damage = ("", []);

    /// <summary>
    /// Spell ids separated by commas. What isn't a number is left out.
    /// </summary>
    public static HashSet<int> ParseSpells(string text) =>
        Split(text).Where(part => int.TryParse(part, out _)).Select(int.Parse).ToHashSet();

    /// <summary>
    /// Spell ids with their damage bonus: "6900:0.05, 6901:0.075". What can't be read is left out.
    /// </summary>
    public static Dictionary<uint, float> ParseDamageSpells(string text)
    {
        var spells = new Dictionary<uint, float>();

        foreach (var part in Split(text))
        {
            var fields = part.Split(':');

            if (
                fields.Length == 2
                && uint.TryParse(fields[0], out var spell)
                && float.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var bonus)
            )
            {
                spells[spell] = bonus;
            }
        }

        return spells;
    }

    private static string[] Split(string text) =>
        (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public static bool IsDeathPersistent(int spellId)
    {
        var text = PropertyManager.GetString("death_persistent_spells").Item ?? "";

        if (_persistent.Text != text)
        {
            _persistent = (text, ParseSpells(text));
        }

        return _persistent.Spells.Contains(spellId);
    }

    /// <summary>
    /// The damage an attacker's buffs add against an olthoi. The best one counts: the Assault's replaces the captain's.
    /// </summary>
    public static float GetDamageMod(Creature attacker, Creature defender)
    {
        if (attacker is not Player player || defender?.CreatureType is not (CreatureType.Olthoi or CreatureType.OlthoiLarvae))
        {
            return 1.0f;
        }

        var text = PropertyManager.GetString("olthoi_damage_spells").Item ?? "";

        if (_damage.Text != text)
        {
            _damage = (text, ParseDamageSpells(text));
        }

        var best = 0.0f;

        foreach (var (spell, bonus) in _damage.Spells)
        {
            if (bonus > best && player.EnchantmentManager.HasSpell(spell))
            {
                best = bonus;
            }
        }

        return 1.0f + best;
    }
}
