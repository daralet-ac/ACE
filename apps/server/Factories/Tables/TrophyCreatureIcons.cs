using System.Collections.Generic;

namespace ACE.Server.Factories.Tables;

/// <summary>
/// Icons for trophies whose creature gives them a look of their own. Any other trophy has its weenie's icon.
/// The 0x060D7xxx icons are in client_portal.dat from iteration 30130. The rest are retail's.
/// </summary>
public static class TrophyCreatureIcons
{
    private static readonly Dictionary<(string TrophyName, string CreatureName), uint> IconIds = new();

    /// <summary>
    /// Returns null if this creature's trophy has the usual icon
    /// </summary>
    /// <param name="trophyName">Its plain name, such as Armoredillo Spine</param>
    public static uint? GetIconId(string trophyName, string creatureName)
    {
        if (trophyName == null || creatureName == null)
        {
            return null;
        }

        return IconIds.TryGetValue((trophyName, creatureName.Trim()), out var iconId) ? iconId : null;
    }

    private static void Add(string trophyName, uint iconId, params string[] creatureNames)
    {
        foreach (var creatureName in creatureNames)
        {
            IconIds.Add((trophyName, creatureName), iconId);
        }
    }

    static TrophyCreatureIcons()
    {
        Add("Armoredillo Hide", 0x060D710F, "Shore Leatherback");
        Add("Armoredillo Hide", 0x060D7110, "Bronze Armoredillo");
        Add("Armoredillo Hide", 0x060D7111, "Desert Armoredillo");
        Add("Armoredillo Hide", 0x060D7112, "Freshwater Armoredillo Pup");
        Add("Armoredillo Hide", 0x06001A5D, "Sand Armoredillo", "Sandy Armoredillo");
        Add("Armoredillo Hide", 0x060D7113, "Shore Armoredillo");
        Add("Armoredillo Hide", 0x06002BBA, "Spined Armoredillo", "Spined Armoredillo Sire", "Spiny Armoredillo");
        Add("Armoredillo Hide", 0x060D7114, "Stony Armoredillo");
        Add("Armoredillo Hide", 0x060D7115, "Dusky Armoredillo");
        Add("Armoredillo Hide", 0x060D7116, "Island Armoredillo");
        Add("Armoredillo Hide", 0x060D7117, "Swarthy Armoredillo");
        Add("Armoredillo Hide", 0x060D7118, "Hoary Armoredillo");
        Add("Armoredillo Hide", 0x060D7119, "Tarn Armoredillo");
        Add("Armoredillo Hide", 0x060D711A, "Whitespine");

        Add("Armoredillo Spine", 0x060D711B, "Shore Leatherback");
        Add("Armoredillo Spine", 0x06001A75, "Bronze Armoredillo");
        Add("Armoredillo Spine", 0x060D711C, "Brown Armoredillo");
        Add("Armoredillo Spine", 0x060D711D, "Desert Armoredillo");
        Add("Armoredillo Spine", 0x060D711E, "Freshwater Armoredillo Pup");
        Add("Armoredillo Spine", 0x06001A77, "Sand Armoredillo", "Sandy Armoredillo");
        Add("Armoredillo Spine", 0x06001A78, "Shore Armoredillo");
        Add("Armoredillo Spine", 0x06002B15, "Spined Armoredillo", "Spined Armoredillo Sire", "Spiny Armoredillo");
        Add("Armoredillo Spine", 0x060D711F, "Dusky Armoredillo");
        Add("Armoredillo Spine", 0x060D7120, "Island Armoredillo");
        Add("Armoredillo Spine", 0x060D7121, "Swarthy Armoredillo");
        Add("Armoredillo Spine", 0x06002B16, "Hoary Armoredillo");
        Add("Armoredillo Spine", 0x060D7122, "Tarn Armoredillo");
        Add("Armoredillo Spine", 0x060D7123, "Whitespine");

        Add("Auroch Meat", 0x06001048, "Auroch Fire Bull", "Auroch Fire Cow", "Auroch Fire Yearling");
        Add("Auroch Meat", 0x060D7124, "Red Auroch Bull", "Red Auroch Cow", "Red Auroch Yearling");
        Add("Auroch Meat", 0x060D7125, "Wild Auroch Bull", "Wild Auroch Cow", "Wild Auroch Yearling");
        Add("Auroch Meat", 0x060D7126, "Master of the Herd");

        Add("Auroch Horn", 0x060D7127, "Auroch Fire Bull", "Auroch Fire Cow", "Auroch Fire Yearling");
        Add("Auroch Horn", 0x060D7128, "Red Auroch Bull", "Red Auroch Cow", "Red Auroch Yearling");
        Add("Auroch Horn", 0x060D7129, "Wild Auroch Bull", "Wild Auroch Cow", "Wild Auroch Yearling");
        Add("Auroch Horn", 0x060D712A, "Master of the Herd");

        Add(
            "Banderling Scalp",
            0x06002BAD,
            "Banderling Bandit",
            "Banderling Ogre",
            "Banderling Raver",
            "Banderling Skull-Smasher",
            "Frenzied Banderling"
        );
        Add(
            "Banderling Scalp",
            0x06002BAE,
            "Banderling Seeker",
            "Banderling Shaman",
            "Banderling Thaumaturge",
            "Banderling Youth",
            "Young Banderling"
        );
        Add(
            "Banderling Scalp",
            0x06002BAC,
            "Banderling Captain",
            "Banderling Chief",
            "Banderling Chieftan",
            "Banderling Raid Leader"
        );
        Add(
            "Banderling Scalp",
            0x06002BAB,
            "Banderling Beater",
            "Banderling Bruiser",
            "Banderling Guard",
            "Banderling Vanguard"
        );

        Add(
            "Banderling Blood",
            0x060D712B,
            "Banderling Bandit",
            "Banderling Ogre",
            "Banderling Raver",
            "Banderling Skull-Smasher",
            "Frenzied Banderling"
        );
        Add(
            "Banderling Blood",
            0x060D712C,
            "Banderling Collector",
            "Banderling Seeker",
            "Banderling Shaman",
            "Banderling Thaumaturge",
            "Banderling Youth",
            "Young Banderling"
        );
        Add(
            "Banderling Blood",
            0x060D712D,
            "Banderling Captain",
            "Banderling Chief",
            "Banderling Chieftan",
            "Banderling Raid Leader"
        );
        Add(
            "Banderling Blood",
            0x060D712E,
            "Banderling Beater",
            "Banderling Bruiser",
            "Banderling Guard",
            "Banderling Vanguard"
        );

        Add("Drudge Guts", 0x060D712F, "Amplified Drudge", "Drudge Seneschal");
        Add("Drudge Guts", 0x060D7130, "Augmented Drudge", "Drudge Slavemaster");
        Add("Drudge Guts", 0x060D7131, "Drudge Gatekeeper", "Drudge Pilferer", "Drudge Vagabond");
        Add("Drudge Guts", 0x060D7132, "Drudge Ravener", "Sacrificial Drudge", "Southern Black Claw Raider");
        Add("Drudge Guts", 0x060D7133, "Drudge Lurker", "Drudge Servant");
        Add("Drudge Guts", 0x060D7134, "Drudge Stalker");
        Add("Drudge Guts", 0x060D7135, "Altered Drudge", "Northern Black Claw Raider");

        Add("Drudge Charm", 0x06002BB6, "Amplified Drudge", "Drudge Seneschal");
        Add("Drudge Charm", 0x06002BB0, "Augmented Drudge", "Drudge Slavemaster");
        Add("Drudge Charm", 0x06002BB5, "Drudge Gatekeeper", "Drudge Pilferer", "Drudge Vagabond");
        Add("Drudge Charm", 0x06002BAF, "Drudge Ravener", "Sacrificial Drudge", "Southern Black Claw Raider");
        Add("Drudge Charm", 0x06002BB1, "Drudge Lurker", "Drudge Servant");
        Add("Drudge Charm", 0x06002BB2, "Drudge Stalker");
        Add("Drudge Charm", 0x06002BB3, "Altered Drudge", "Northern Black Claw Raider");

        Add("Ectoplasm", 0x060D7136, "Specter");
        Add("Ectoplasm", 0x060D7137, "Frigid Spirit");
        Add("Ectoplasm", 0x060D7138, "Ice Maiden");
        Add("Ectoplasm", 0x060D7139, "White Shade");

        Add("Doll Mask", 0x060D713A, "Beaten Doll");
        Add("Doll Mask", 0x060D713B, "Broken Doll");
        Add("Doll Mask", 0x060D713C, "Pure One");

        Add("Violet Energy", 0x060D713D, "Beaten Doll");
        Add("Violet Energy", 0x060D713E, "Broken Doll");
        Add("Violet Energy", 0x060D713F, "Pure One");

        Add("Grievver Silk", 0x060D7140, "Scrawed Grievver", "Scrawed Grievver Tunneler");
        Add(
            "Grievver Silk",
            0x060D7141,
            "Virulent Grievver",
            "Virulent Tunneler",
            "Virulent Web-Spinner",
            "Virulent Web-Tender"
        );
        Add("Grievver Silk", 0x060D7142, "venomous Grievver");
        Add("Grievver Silk", 0x060D7143, "Grievver Matriarch");
        Add("Grievver Silk", 0x060D7144, "Rufous Grievver");
        Add("Grievver Silk", 0x060D7145, "Pallid Grievver");
        Add("Grievver Silk", 0x060D7146, "The Bloodless");

        Add("Grievver Tibia", 0x060D7147, "Scrawed Grievver", "Scrawed Grievver Tunneler");
        Add(
            "Grievver Tibia",
            0x060D7148,
            "Virulent Grievver",
            "Virulent Tunneler",
            "Virulent Web-Spinner",
            "Virulent Web-Tender"
        );
        Add("Grievver Tibia", 0x060D7149, "venomous Grievver");
        Add("Grievver Tibia", 0x060D714A, "Grievver Matriarch");
        Add("Grievver Tibia", 0x060D714B, "Rufous Grievver");
        Add("Grievver Tibia", 0x060D714C, "Pallid Grievver");
        Add("Grievver Tibia", 0x060D714D, "The Bloodless");

        Add("Gromnie Tooth", 0x06003493, "Azure Gromnie");
        Add("Gromnie Tooth", 0x06003497, "Ivory Gromnie");
        Add("Gromnie Tooth", 0x06003498, "Jade Gromnie", "Jade Gromnus");
        Add("Gromnie Tooth", 0x06003499, "Rust Gromnie", "Rust Gromnus");
        Add("Gromnie Tooth", 0x0600349B, "Swamp Gromnie", "Swamp Gromnus");
        Add("Gromnie Tooth", 0x06003496, "Ebon Gromnie", "Ebon Gromnus");
        Add("Gromnie Tooth", 0x0600349A, "Sable Gromnie", "Sable Gromnus");

        Add("Gromnie Wing", 0x0600349D, "Azure Gromnie");
        Add("Gromnie Wing", 0x0600349E, "Ivory Gromnie");
        Add("Gromnie Wing", 0x060D714E, "Jade Gromnie", "Jade Gromnus");
        Add("Gromnie Wing", 0x0600349F, "Rust Gromnie", "Rust Gromnus");
        Add("Gromnie Wing", 0x060D714F, "Swamp Gromnie", "Swamp Gromnus");
        Add("Gromnie Wing", 0x060D7150, "Ebon Gromnie", "Ebon Gromnus");
        Add("Gromnie Wing", 0x060D7151, "Sable Gromnie", "Sable Gromnus");

        Add("Brown Lump", 0x060D7152, "K'nath A'rleagh");
        Add("Brown Lump", 0x060D7153, "K'nath D'ebol");
        Add("Brown Lump", 0x060D7154, "K'nath L'elsh");
        Add("Brown Lump", 0x060D7155, "K'nath N'gell");
        Add("Brown Lump", 0x060D7156, "K'nath N'osaj");
        Add("Brown Lump", 0x060D7157, "K'nath S'tath");
        Add("Brown Lump", 0x060D7158, "K'nath Sire");
        Add("Brown Lump", 0x060D7159, "K'nath V'anad");
        Add("Brown Lump", 0x060D715A, "K'nath Y'nelph");
        Add("Brown Lump", 0x060D715B, "K'nath Z'bog");
        Add("Brown Lump", 0x060D715C, "K'nath L'garhe");
        Add("Brown Lump", 0x060D715D, "K'nath N'eb");
        Add("Brown Lump", 0x060D715E, "K'nath T'seev");
        Add("Brown Lump", 0x060D715F, "K'nath F'stor");
        Add("Brown Lump", 0x060D7160, "K'nath K'lat");
        Add("Brown Lump", 0x060D7161, "K'nath R'brur");

        Add("K'nath Egg", 0x060D7162, "K'nath A'rleagh");
        Add("K'nath Egg", 0x060D7163, "K'nath D'ebol");
        Add("K'nath Egg", 0x060D7164, "K'nath L'elsh");
        Add("K'nath Egg", 0x060D7165, "K'nath N'gell");
        Add("K'nath Egg", 0x060D7166, "K'nath N'osaj");
        Add("K'nath Egg", 0x060D7167, "K'nath S'tath");
        Add("K'nath Egg", 0x060D7168, "K'nath Sire");
        Add("K'nath Egg", 0x060D7169, "K'nath V'anad");
        Add("K'nath Egg", 0x060D716A, "K'nath Y'nelph");
        Add("K'nath Egg", 0x060D716B, "K'nath Z'bog");
        Add("K'nath Egg", 0x060D716C, "K'nath L'garhe");
        Add("K'nath Egg", 0x060D716D, "K'nath N'eb");
        Add("K'nath Egg", 0x060D716E, "K'nath T'seev");
        Add("K'nath Egg", 0x060D716F, "K'nath F'stor");
        Add("K'nath Egg", 0x060D7170, "K'nath K'lat");
        Add("K'nath Egg", 0x060D7171, "K'nath R'brur");

        Add("Lugian Blood", 0x060D7172, "Amploth Lugian", "Amploth Raider");
        Add("Lugian Blood", 0x060D7173, "Laigus Lugian");
        Add("Lugian Blood", 0x060D7174, "Obeloth Enforcer", "Obeloth Lugian");
        Add("Lugian Blood", 0x060D7175, "Lugian Herdsman", "Lugian Slaver");
        Add("Lugian Blood", 0x060D7176, "Gigas Enforcer", "Gigas Lugian", "Gigas Raider");
        Add("Lugian Blood", 0x060D7177, "Extas Enforcer", "Extas Lugian", "Extas Raider");
        Add("Lugian Blood", 0x060D7178, "Tiatus Lugian", "Tiatus Raider");

        Add("Lugian Sinew", 0x06001CDD, "Amploth Lugian", "Amploth Raider");
        Add("Lugian Sinew", 0x060D7179, "Laigus Lugian");
        Add("Lugian Sinew", 0x060D717A, "Lugian Herdsman", "Lugian Slaver");
        Add("Lugian Sinew", 0x06001CDA, "Gigas Enforcer", "Gigas Lugian", "Gigas Raider");
        Add("Lugian Sinew", 0x06001CDC, "Extas Enforcer", "Extas Lugian", "Extas Raider");
        Add("Lugian Sinew", 0x060D717B, "Tiatus Lugian", "Tiatus Raider");

        Add("Mattekar Hide", 0x060D717C, "Snowy Mattekar");
        Add("Mattekar Hide", 0x060D717D, "Greater Bull Mattekar");
        Add("Mattekar Hide", 0x060D717E, "Great Mattekar", "Greater Mattekar");
        Add("Mattekar Hide", 0x060D717F, "Lesser Mattekar");
        Add("Mattekar Hide", 0x060D7180, "Lowland Mattekar");
        Add("Mattekar Hide", 0x060D7181, "Upland Mattekar");
        Add("Mattekar Hide", 0x0600240F, "Ebon Mattekar", "Ebon Mattie");
        Add("Mattekar Hide", 0x060D7182, "Dire Mattekar");
        Add("Mattekar Hide", 0x060D7183, "Dread Mattekar");
        Add("Mattekar Hide", 0x06002266, "Tundra Mattekar");
        Add("Mattekar Hide", 0x060D7184, "Crimson Mattekar");
        Add("Mattekar Hide", 0x0600240E, "Dusky Mattekar");
        Add("Mattekar Hide", 0x060D7185, "Hoary Mattekar");

        Add("Mattekar Horn", 0x060D7186, "White Mattekar");
        Add("Mattekar Horn", 0x060D7187, "Snowy Mattekar");
        Add("Mattekar Horn", 0x060D7188, "Greater Bull Mattekar");
        Add("Mattekar Horn", 0x060D7189, "Great Mattekar", "Greater Mattekar");
        Add("Mattekar Horn", 0x060D718A, "Lesser Mattekar");
        Add("Mattekar Horn", 0x060D718B, "Lowland Mattekar");
        Add("Mattekar Horn", 0x060D718C, "Upland Mattekar");
        Add("Mattekar Horn", 0x060D718D, "Ebon Mattekar", "Ebon Mattie");
        Add("Mattekar Horn", 0x060D718E, "Dire Mattekar");
        Add("Mattekar Horn", 0x060D718F, "Dread Mattekar");
        Add("Mattekar Horn", 0x060D7190, "Tundra Mattekar");
        Add("Mattekar Horn", 0x060D7191, "Crimson Mattekar");
        Add("Mattekar Horn", 0x060D7192, "Dusky Mattekar");
        Add("Mattekar Horn", 0x060D7193, "Hoary Mattekar");

        Add("Mite Fur", 0x060D7194, "Mite Squire");
        Add("Mite Fur", 0x060D7195, "Fragmented Mite");
        Add("Mite Fur", 0x060D7196, "Mite Sentry");
        Add("Mite Fur", 0x060D7197, "Mite Smidge");
        Add("Mite Fur", 0x060D7198, "Mite Warden");
        Add("Mite Fur", 0x060D7199, "Resonant Mite");
        Add("Mite Fur", 0x060D719A, "Shardbound Mite");
        Add("Mite Fur", 0x060D719B, "Mite Digger");
        Add("Mite Fur", 0x060D719C, "Mite Matron");
        Add("Mite Fur", 0x060D719D, "Mischievous Mite");
        Add("Mite Fur", 0x060D719E, "Mite Snippet");
        Add("Mite Fur", 0x060D719F, "Malicious Mite");

        Add("Mite Heart", 0x060D71A0, "Mite Squire");
        Add("Mite Heart", 0x060D71A1, "Fragmented Mite");
        Add("Mite Heart", 0x060D71A2, "Mite Sentry");
        Add("Mite Heart", 0x060D71A3, "Mite Smidge");
        Add("Mite Heart", 0x060D71A4, "Mite Warden");
        Add("Mite Heart", 0x060D71A5, "Resonant Mite");
        Add("Mite Heart", 0x060D71A6, "Shardbound Mite");
        Add("Mite Heart", 0x060D71A7, "Mite Digger");
        Add("Mite Heart", 0x060D71A8, "Mite Matron");
        Add("Mite Heart", 0x060D71A9, "Mischievous Mite");
        Add("Mite Heart", 0x060D71AA, "Mite Snippet");
        Add("Mite Heart", 0x060D71AB, "Malicious Mite");

        Add("Monougat", 0x060D71AC, "Rough Monouga");
        Add("Monougat", 0x060D71AD, "Wild Chieftan", "Wild Monouga");
        Add("Monougat", 0x060D71AE, "Brutish Chieftan", "Brutish Monouga");
        Add("Monougat", 0x060D71AF, "Crude Chieftan", "Crude Monouga");
        Add("Monougat", 0x060D71B0, "Monouga Raider");
        Add("Monougat", 0x060D71B1, "Ferocious Chieftan", "Ferocious Monouga");
        Add("Monougat", 0x060D71B2, "Wily Chieftan", "Wily Monouga");
        Add("Monougat", 0x060D71B3, "Cruel Monouga");
        Add("Monougat", 0x060D71B4, "Cunning Chieftan", "Cunning Monouga");

        Add("Monouga Skull", 0x060D71B5, "Rough Monouga");
        Add("Monouga Skull", 0x060D71B6, "Wild Chieftan", "Wild Monouga");
        Add("Monouga Skull", 0x060D71B7, "Brutish Chieftan", "Brutish Monouga");
        Add("Monouga Skull", 0x060D71B8, "Crude Chieftan", "Crude Monouga");
        Add("Monouga Skull", 0x060D71B9, "Monouga Raider");
        Add("Monouga Skull", 0x060D71BA, "Ferocious Chieftan", "Ferocious Monouga");
        Add("Monouga Skull", 0x060D71BB, "Wily Chieftan", "Wily Monouga");
        Add("Monouga Skull", 0x060D71BC, "Cruel Monouga");
        Add("Monouga Skull", 0x060D71BD, "Cunning Chieftan", "Cunning Monouga");

        Add("Mosswart Eggs", 0x060D71BE, "Barker Mosswart");
        Add("Mosswart Eggs", 0x060D71BF, "Mosswart Mucker");
        Add("Mosswart Eggs", 0x060D71C0, "Mosswart Shaman", "Mosswart Witch");
        Add("Mosswart Eggs", 0x060D71C1, "Mudlurk Mosswart Chief");
        Add("Mosswart Eggs", 0x060D71C2, "Mudlurk Mosswart Brave");
        Add("Mosswart Eggs", 0x060D71C3, "Mosswart Fanatic");

        Add("Swamp Stone", 0x060D71C4, "Barker Mosswart");
        Add("Swamp Stone", 0x060D71C5, "Mosswart Shaman", "Mosswart Witch");
        Add("Swamp Stone", 0x060D71C6, "Mudlurk Mosswart Chief");
        Add("Swamp Stone", 0x060D71C7, "Mudlurk Mosswart Brave");
        Add("Swamp Stone", 0x060D71C8, "Mosswart Fanatic");

        Add("Mu-miyah Arm", 0x060D71C9, "Greater Mu-miyah");
        Add("Mu-miyah Arm", 0x060D71CA, "Accursed Mu-miyah");
        Add("Mu-miyah Arm", 0x060D71CB, "Horrible Mu-miyah");
        Add("Mu-miyah Arm", 0x060D71CC, "Vile Mu-miyah");

        Add("Tomb Dust", 0x060D71CD, "Greater Mu-miyah");
        Add("Tomb Dust", 0x060D71CE, "Accursed Mu-miyah");
        Add("Tomb Dust", 0x060D71CF, "Horrible Mu-miyah");
        Add("Tomb Dust", 0x060D71D0, "Vile Mu-miyah");

        Add("Niffis Shell", 0x060020A2, "Listral Niffis");
        Add("Niffis Shell", 0x060D71D1, "Glissnal Nefane");
        Add("Niffis Shell", 0x060D71D2, "Glissnal Niffis");
        Add("Niffis Shell", 0x060D71D3, "Sephal Niffis");
        Add("Niffis Shell", 0x060D71D4, "Hasfel Niffis");
        Add("Niffis Shell", 0x060D71D5, "Opor Niffis");

        Add("Niffis Pearl", 0x060D71D6, "Listral Niffis");
        Add("Niffis Pearl", 0x060D71D7, "Listris Niffis");
        Add("Niffis Pearl", 0x060D71D8, "Glissnal Nefane");
        Add("Niffis Pearl", 0x060D71D9, "Glissnal Niffis");
        Add("Niffis Pearl", 0x060D71DA, "Sephal Niffis");
        Add("Niffis Pearl", 0x060D71DB, "Hasfel Niffis");
        Add("Niffis Pearl", 0x060D71DC, "Opor Niffis");

        Add("Olthoi Claw", 0x060D71DD, "Olthoi Nymph");
        Add("Olthoi Claw", 0x060D71DE, "Olthoi Noble");
        Add("Olthoi Claw", 0x060D71DF, "Olthoi Scout");
        Add("Olthoi Claw", 0x060D71E0, "Olthoi Stalker");

        Add("Olthoi Ichor", 0x060D71E1, "Olthoi Nymph");
        Add("Olthoi Ichor", 0x060D71E2, "Olthoi Noble");
        Add("Olthoi Ichor", 0x060D71E3, "Olthoi Scout");
        Add("Olthoi Ichor", 0x060D71E4, "Olthoi Stalker");

        Add(
            "Wasp Venom",
            0x060D71E5,
            "Blue Phyntos Drone",
            "Blue Phyntos Hive Guard",
            "Blue Phyntos Hive Sentry",
            "Blue Phyntos Wasp"
        );
        Add(
            "Wasp Venom",
            0x060D71E6,
            "Woodland Phyntos Hive Guardian",
            "Woodland Phyntos Hive Queen",
            "Woodland Phyntos Wasp"
        );
        Add("Wasp Venom", 0x060D71E7, "Forest Phyntos Drone", "Forest Phyntos Hive Guard", "Forest Phyntos Wasp");
        Add("Wasp Venom", 0x060D71E8, "Sand Wasp", "Sand Wasp Hive Guardian", "Sand Wasp Queen");
        Add("Wasp Venom", 0x060D71E9, "Swamp Hive Guardian", "Swamp Phyntos Wasp");
        Add("Wasp Venom", 0x060D71EA, "Venemous Phyntos Wasp");
        Add("Wasp Venom", 0x060D71EB, "Desert Phyntos Hive Guard", "Desert Phyntos Queen", "Desert Phyntos Wasp");
        Add("Wasp Venom", 0x060D71EC, "Gold Phyntos Wasp");
        Add("Wasp Venom", 0x060D71ED, "Mire Phyntos Wasp");
        Add(
            "Wasp Venom",
            0x060D71EE,
            "Tiofor Hive Guardian",
            "Tiofor Phyntos Drone",
            "Tiofor Phyntos Queen",
            "Tiofor Phyntos Wasp"
        );
        Add("Wasp Venom", 0x060D71EF, "White Phyntos Wasp");
        Add("Wasp Venom", 0x060D71F0, "Hive Sentry", "Phyntos Drone", "Phyntos Queen");

        Add(
            "Wasp Wing",
            0x06001A6A,
            "Blue Phyntos Drone",
            "Blue Phyntos Hive Guard",
            "Blue Phyntos Hive Sentry",
            "Blue Phyntos Wasp"
        );
        Add(
            "Wasp Wing",
            0x060D71F1,
            "Woodland Phyntos Hive Guardian",
            "Woodland Phyntos Hive Queen",
            "Woodland Phyntos Wasp"
        );
        Add("Wasp Wing", 0x06001A6C, "Forest Phyntos Drone", "Forest Phyntos Hive Guard", "Forest Phyntos Wasp");
        Add("Wasp Wing", 0x060D71F2, "Sand Wasp", "Sand Wasp Hive Guardian", "Sand Wasp Queen");
        Add("Wasp Wing", 0x060D71F3, "Swamp Hive Guardian", "Swamp Phyntos Wasp");
        Add("Wasp Wing", 0x06001A6E, "Venemous Phyntos Wasp");
        Add("Wasp Wing", 0x060D71F4, "Desert Phyntos Hive Guard", "Desert Phyntos Queen", "Desert Phyntos Wasp");
        Add("Wasp Wing", 0x06001A6D, "Mire Phyntos Wasp");
        Add(
            "Wasp Wing",
            0x060D71F5,
            "Tiofor Hive Guardian",
            "Tiofor Phyntos Drone",
            "Tiofor Phyntos Queen",
            "Tiofor Phyntos Wasp"
        );
        Add("Wasp Wing", 0x06001D23, "White Phyntos Wasp");
        Add("Wasp Wing", 0x060D71F6, "Hive Sentry", "Phyntos Drone", "Phyntos Queen");

        Add("Rat Tail", 0x060D71F7, "Vicious Black Rat");
        Add("Rat Tail", 0x06001A6F, "Black Rat", "Black Rat Matron", "Black Rat Sire");
        Add("Rat Tail", 0x060D71F8, "Desert Rat");
        Add("Rat Tail", 0x06001A71, "Grey Rat");
        Add("Rat Tail", 0x06001A72, "Russet Rat");
        Add("Rat Tail", 0x06001E8E, "Swamp Rat");
        Add("Rat Tail", 0x060D71F9, "Plains Rat", "Plains Rat King");
        Add("Rat Tail", 0x060D71FA, "Sand Rat", "Sand Rat King");
        Add("Rat Tail", 0x060D71FB, "Silver Rat", "Silver Rat King");
        Add("Rat Tail", 0x060D71FC, "Mountain Rat", "Mountain Rat Matron");
        Add("Rat Tail", 0x060D71FD, "Prairie Rat", "Prairie Rat Guardian", "Prairie Rat Matron");
        Add("Rat Tail", 0x060D71FE, "Wasteland Rat");
        Add("Rat Tail", 0x06001A73, "Albino Rat");

        Add("Rat Saliva", 0x060D71FF, "Vicious Black Rat");
        Add("Rat Saliva", 0x060D7200, "Black Rat", "Black Rat Matron", "Black Rat Sire");
        Add("Rat Saliva", 0x060D7201, "Desert Rat");
        Add("Rat Saliva", 0x060D7202, "Grey Rat");
        Add("Rat Saliva", 0x060D7203, "Russet Rat");
        Add("Rat Saliva", 0x060D7204, "Swamp Rat");
        Add("Rat Saliva", 0x060D7205, "Plains Rat", "Plains Rat King");
        Add("Rat Saliva", 0x060D7206, "Sand Rat", "Sand Rat King");
        Add("Rat Saliva", 0x060D7207, "Silver Rat", "Silver Rat King");
        Add("Rat Saliva", 0x060D7208, "Mountain Rat", "Mountain Rat Matron");
        Add("Rat Saliva", 0x060D7209, "Pestilence Rat");
        Add("Rat Saliva", 0x060D720A, "Prairie Rat", "Prairie Rat Guardian", "Prairie Rat Matron");
        Add("Rat Saliva", 0x060D720B, "Wasteland Rat");
        Add("Rat Saliva", 0x060D720C, "Albino Rat");

        Add("Reedshark Fang", 0x060D720D, "Reedshark Reaper");
        Add("Reedshark Fang", 0x060D720E, "Reedshark Thresher");
        Add("Reedshark Fang", 0x060D720F, "Dune Fiend", "Dune Reaver", "Dune Stalker");
        Add("Reedshark Fang", 0x060D7210, "Sand Reaver", "Sand Stalker");
        Add("Reedshark Fang", 0x060D7211, "Field Fiend", "Field Reaver", "Field Stalker");
        Add(
            "Reedshark Fang",
            0x060D7212,
            "Shallows Destroyer",
            "Shallows Fiend",
            "Shallows Lurker",
            "Shallows Reaver",
            "Shallows Shark",
            "Shallows Stalker",
            "Veteran Shallows Stalker"
        );
        Add(
            "Reedshark Fang",
            0x060D7213,
            "Plains Prowler",
            "Plainsreaver",
            "Plainstalker",
            "Plainstalker Den Mother",
            "Plainstalker Man-Eater",
            "Vicious Plainstalker",
            "Young Plainstalker"
        );

        Add("Reedshark Hide", 0x06002BBB, "Reedshark Reaper");
        Add("Reedshark Hide", 0x06002BBC, "Reedshark Thresher");
        Add("Reedshark Hide", 0x060D7214, "Dune Fiend", "Dune Reaver", "Dune Stalker");
        Add("Reedshark Hide", 0x060D7215, "Sand Reaver", "Sand Stalker");
        Add("Reedshark Hide", 0x060D7216, "Field Fiend", "Field Reaver", "Field Stalker");
        Add(
            "Reedshark Hide",
            0x060D7217,
            "Shallows Destroyer",
            "Shallows Fiend",
            "Shallows Lurker",
            "Shallows Reaver",
            "Shallows Shark",
            "Shallows Stalker",
            "Veteran Shallows Stalker"
        );
        Add(
            "Reedshark Hide",
            0x060D7218,
            "Plains Prowler",
            "Plainsreaver",
            "Plainstalker",
            "Plainstalker Den Mother",
            "Plainstalker Man-Eater",
            "Vicious Plainstalker",
            "Young Plainstalker"
        );

        Add("Sclavus Hide", 0x060D7219, "Blackmire Sclavus Leader");
        Add("Sclavus Hide", 0x060D721A, "Se Sclavus");
        Add("Sclavus Hide", 0x060D721B, "Essa Sclavus", "Essa Sclavus Lord");
        Add("Sclavus Hide", 0x060D721C, "Sata Sclavus");

        Add("Sclavus Tongue", 0x060D721D, "Blackmire Sclavus Leader");
        Add("Sclavus Tongue", 0x060D721E, "Se Sclavus");
        Add("Sclavus Tongue", 0x060D721F, "Essa Sclavus", "Essa Sclavus Lord");
        Add("Sclavus Tongue", 0x060D7220, "Sata Sclavus");

        Add("Shreth Tooth", 0x060D7221, "Blood Shreth");
        Add("Shreth Tooth", 0x060D7222, "Carrion Shreth");
        Add("Shreth Tooth", 0x060D7223, "Hunter Shreth");
        Add("Shreth Tooth", 0x060D7224, "Rabid Shreth");
        Add("Shreth Tooth", 0x060D7225, "Vorous Maneater", "Vorous Shreth");
        Add("Shreth Tooth", 0x060D7226, "Wasteland Shreth");
        Add("Shreth Tooth", 0x060D7227, "Grular Man-Eater", "Grular Shreth");
        Add("Shreth Tooth", 0x060D7228, "Manteath Shreth");
        Add("Shreth Tooth", 0x060D7229, "Fire Shreth");
        Add("Shreth Tooth", 0x060D722A, "Malus Shreth");

        Add("Shreth Hide", 0x06002BBE, "Blood Shreth");
        Add("Shreth Hide", 0x060D722B, "Carrion Shreth");
        Add("Shreth Hide", 0x060D722C, "Hunter Shreth");
        Add("Shreth Hide", 0x060D722D, "Rabid Shreth");
        Add("Shreth Hide", 0x060D722E, "Vorous Maneater", "Vorous Shreth");
        Add("Shreth Hide", 0x060D722F, "Wasteland Shreth");
        Add("Shreth Hide", 0x060D7230, "Grular Man-Eater", "Grular Shreth");
        Add("Shreth Hide", 0x06002BBD, "Manteath Shreth");
        Add("Shreth Hide", 0x060D7231, "Fire Shreth");
        Add("Shreth Hide", 0x060D7232, "Malus Shreth");

        Add("Old Bone", 0x060D7233, "Skeletal Sorcerer");
        Add("Old Bone", 0x06002BC3, "Fleshless Archer", "Fleshless Captain", "Fleshless Warrior");
        Add("Old Bone", 0x060D7234, "Skeleton Warrior");
        Add("Old Bone", 0x060D7235, "Beslimed Skeleton");
        Add("Old Bone", 0x060D7236, "Skeleton Captain");
        Add("Old Bone", 0x060D7237, "Skeleton Lord");
        Add("Old Bone", 0x060D7238, "Bleached Bones");
        Add("Old Bone", 0x060D7239, "Cursed Bones");
        Add("Old Bone", 0x060D723A, "Salty Bones");
        Add("Old Bone", 0x060D723B, "Ashen Bones");
        Add("Old Bone", 0x060D723C, "Mossy Bones");
        Add("Old Bone", 0x060D723D, "Icy Bones");
        Add("Old Bone", 0x060D723E, "White Death");

        Add("Skull", 0x060D723F, "Skeletal Sorcerer");
        Add("Skull", 0x060D7240, "Fleshless Archer", "Fleshless Captain", "Fleshless Warrior");
        Add("Skull", 0x060D7241, "Skeleton Warrior");
        Add("Skull", 0x060D7242, "Beslimed Skeleton");
        Add("Skull", 0x060D7243, "Skeleton Captain");
        Add("Skull", 0x060D7244, "Skeleton Lord");
        Add("Skull", 0x060D7245, "Bleached Bones");
        Add("Skull", 0x060D7246, "Cursed Bones");
        Add("Skull", 0x060D7247, "Salty Bones");
        Add("Skull", 0x060D7248, "Ashen Bones");
        Add("Skull", 0x060D7249, "Mossy Bones");
        Add("Skull", 0x060D724A, "Icy Bones");
        Add("Skull", 0x060D724B, "White Death");

        Add(
            "Tusker Pelt",
            0x060D724C,
            "Crimsonback Alpha Male",
            "Female Tusker Crimsonback",
            "Male Tusker Crimsonback"
        );
        Add("Tusker Pelt", 0x060D724D, "Female Goldenback Tusker", "Goldenback Alpha Male", "Male Goldenback Tusker");
        Add("Tusker Pelt", 0x060D724E, "Female Silver Tusker", "Male Silver Tusker", "Tusker Silverback");
        Add("Tusker Pelt", 0x060D724F, "Male Tusker", "Male Tusker Alpha");

        Add(
            "Tusker Tusk",
            0x060D7250,
            "Crimsonback Alpha Male",
            "Female Tusker Crimsonback",
            "Male Tusker Crimsonback"
        );
        Add("Tusker Tusk", 0x060D7251, "Female Goldenback Tusker", "Goldenback Alpha Male", "Male Goldenback Tusker");
        Add("Tusker Tusk", 0x060D7252, "Female Silver Tusker", "Male Silver Tusker", "Tusker Silverback");
        Add("Tusker Tusk", 0x060D7253, "Male Tusker", "Male Tusker Alpha");

        Add("Undead Leg", 0x060D7254, "Lesser Lich");
        Add("Undead Leg", 0x060D7255, "Lesser Mu-miyah");
        Add("Undead Leg", 0x060D7256, "Risen Knight");
        Add("Undead Leg", 0x060D7257, "Shambling Corpse");
        Add("Undead Leg", 0x060D7258, "Risen Sorcerer");
        Add("Undead Leg", 0x060D7259, "Risen Soldier");
        Add("Undead Leg", 0x060D725A, "Lich Lord");
        Add("Undead Leg", 0x060D725B, "Reverend Lich");
        Add("Undead Leg", 0x060D725C, "Lich");
        Add("Undead Leg", 0x060D725D, "Zombie");
        Add("Undead Leg", 0x060D725E, "Frozen Remains");
        Add("Undead Leg", 0x060D725F, "Dark Revenant");
        Add("Undead Leg", 0x060D7260, "Frozen Dead");
        Add("Undead Leg", 0x060D7261, "Revenant");

        Add("Mnemosyne", 0x060D7262, "Lesser Lich");
        Add("Mnemosyne", 0x060D7263, "Lesser Mu-miyah");
        Add("Mnemosyne", 0x060D7264, "Risen Knight");
        Add("Mnemosyne", 0x060D7265, "Shambling Corpse");
        Add("Mnemosyne", 0x060D7266, "Risen Sorcerer");
        Add("Mnemosyne", 0x060D7267, "Risen Soldier");
        Add("Mnemosyne", 0x060D7268, "Lich Lord");
        Add("Mnemosyne", 0x060D7269, "Reverend Lich");
        Add("Mnemosyne", 0x060D726A, "Lich");
        Add("Mnemosyne", 0x060D726B, "Zombie");
        Add("Mnemosyne", 0x060D726C, "Frozen Remains");
        Add("Mnemosyne", 0x060D726D, "Dark Revenant");
        Add("Mnemosyne", 0x060D726E, "Frozen Dead");
        Add("Mnemosyne", 0x060D726F, "Revenant");

        Add("Ursuin Fang", 0x060D7270, "Brindled Ursuin");
        Add("Ursuin Fang", 0x060D7271, "Field Ursuin");
        Add("Ursuin Fang", 0x060D7272, "Sylvan Ursuin");
        Add("Ursuin Fang", 0x060D7273, "Woodland Ursuin");
        Add("Ursuin Fang", 0x060D7274, "Grizzled Linvak Ursuin");
        Add("Ursuin Fang", 0x060D7275, "Linvak Den Mother", "Linvak Ursuin", "Linvak Ursuin Sire");
        Add("Ursuin Fang", 0x060D7276, "Esper Slasher", "Esper Ursuin");
        Add("Ursuin Fang", 0x060D7277, "Dire Ursuin");

        Add("Ursuin Hide", 0x060D7278, "Brindled Ursuin");
        Add("Ursuin Hide", 0x060D7279, "Field Ursuin");
        Add("Ursuin Hide", 0x060D727A, "Sylvan Ursuin");
        Add("Ursuin Hide", 0x060D727B, "Woodland Ursuin");
        Add("Ursuin Hide", 0x060D727C, "Grizzled Linvak Ursuin");
        Add("Ursuin Hide", 0x06001F35, "Linvak Den Mother", "Linvak Ursuin", "Linvak Ursuin Sire");
        Add("Ursuin Hide", 0x060D727D, "Esper Slasher", "Esper Ursuin");
        Add("Ursuin Hide", 0x060D727E, "Dire Ursuin");

        Add("Zefir Gossamer", 0x060D727F, "Kilif Zefir");
        Add("Zefir Gossamer", 0x060D7280, "Kalek Zefir");
        Add("Zefir Gossamer", 0x060D7281, "Azael Princeling", "Azael Zefir");
        Add("Zefir Gossamer", 0x060D7282, "Sufut Princeling", "Sufut Zefir");
        Add("Zefir Gossamer", 0x060D7283, "Dark Zefir");
        Add("Zefir Gossamer", 0x060D7284, "Mountain Prince");
        Add("Zefir Gossamer", 0x060D7285, "Nalif Zefir");
        Add("Zefir Gossamer", 0x060D7286, "Icy Princeling");
        Add("Zefir Gossamer", 0x060D7287, "Tilat Zefir");

        Add("Zefir Wing", 0x060D7288, "Kilif Zefir");
        Add("Zefir Wing", 0x060D7289, "Kalek Zefir");
        Add("Zefir Wing", 0x060D728A, "Azael Princeling", "Azael Zefir");
        Add("Zefir Wing", 0x060D728B, "Sufut Princeling", "Sufut Zefir");
        Add("Zefir Wing", 0x060D728C, "Dark Zefir");
        Add("Zefir Wing", 0x060D728D, "Mountain Prince");
        Add("Zefir Wing", 0x060D728E, "Nalif Zefir");
        Add("Zefir Wing", 0x060D728F, "Icy Princeling");
        Add("Zefir Wing", 0x060D7290, "Tilat Zefir");

        Add("Wisp Heart", 0x060D7291, "Dark Wisp");
        Add("Wisp Heart", 0x060D7292, "Ghost Wisp");
        Add("Wisp Heart", 0x060D7293, "River Spirit");
        Add("Wisp Heart", 0x060D7294, "Shadow Wisp");
        Add("Wisp Heart", 0x060D7295, "Water Spirit", "Water Wisp");
        Add("Wisp Heart", 0x060D7296, "Fox Fire");
        Add("Wisp Heart", 0x060D7297, "Sea Spirit");
        Add("Wisp Heart", 0x060D7298, "Spirit of the Waves");
        Add("Wisp Heart", 0x060D7299, "Fire Wisp");
        Add("Wisp Heart", 0x060D729A, "Stasis Wisp");

        Add("Wisp Essence", 0x060D729B, "Dark Wisp");
        Add("Wisp Essence", 0x060D729C, "Ghost Wisp");
        Add("Wisp Essence", 0x060D729D, "River Spirit");
        Add("Wisp Essence", 0x060D729E, "Shadow Wisp");
        Add("Wisp Essence", 0x060D729F, "Water Spirit", "Water Wisp");
        Add("Wisp Essence", 0x060D72A0, "Fox Fire");
        Add("Wisp Essence", 0x060D72A1, "Sea Spirit");
        Add("Wisp Essence", 0x060D72A2, "Spirit of the Waves");
        Add("Wisp Essence", 0x060D72A3, "Fire Wisp");
        Add("Wisp Essence", 0x060D72A4, "Stasis Wisp");

        Add("Tumerok Insignia", 0x060D72A5, "Tumerok Worker");
        Add("Tumerok Insignia", 0x060D72A6, "Tumerok Field Officer", "Tumerok Major", "Tumerok Supervisor");
        Add("Tumerok Insignia", 0x060D72A7, "Tumerok Scout Leader");
        Add("Tumerok Insignia", 0x060D72A8, "Tumerok Fighter", "Tumerok Gladiator");
        Add("Tumerok Insignia", 0x060D72A9, "Tumerok Marksman", "Tumerok Sharpshooter");
        Add("Tumerok Insignia", 0x060D72AA, "Tumerok High Priest", "Tumerok Priest");
        Add("Tumerok Insignia", 0x060D72AB, "Tumerok Shieldbearer");
        Add("Tumerok Insignia", 0x060D72AC, "Tumerok Soldier", "Tumerok Warrior");
        Add("Tumerok Insignia", 0x060D72AD, "Tumerok Curate");

        Add("Tumerok Salted Meats", 0x060D72AE, "Tumerok Worker");
        Add("Tumerok Salted Meats", 0x060D72AF, "Tumerok Field Officer", "Tumerok Major", "Tumerok Supervisor");
        Add("Tumerok Salted Meats", 0x060D72B0, "Tumerok Scout Leader");
        Add("Tumerok Salted Meats", 0x060D72B1, "Tumerok Fighter", "Tumerok Gladiator");
        Add("Tumerok Salted Meats", 0x060D72B2, "Tumerok Marksman", "Tumerok Sharpshooter");
        Add("Tumerok Salted Meats", 0x060D72B3, "Tumerok High Priest", "Tumerok Priest");
        Add("Tumerok Salted Meats", 0x060D72B4, "Tumerok Shieldbearer");
        Add("Tumerok Salted Meats", 0x060D72B5, "Tumerok Soldier", "Tumerok Warrior");
        Add("Tumerok Salted Meats", 0x060D72B6, "Tumerok Curate");

        Add("Crystalized Fire", 0x060D72B7, "Flare");
        Add("Crystalized Fire", 0x060D72B8, "Flamma");

        Add("Crystalized Frost", 0x060D72B9, "Horripal");
        Add("Crystalized Frost", 0x060D72BA, "Shivver");
        Add("Crystalized Frost", 0x060D72BB, "Brumal");
        Add("Crystalized Frost", 0x060D72BC, "Gelid");

        Add("Crystalized Acid", 0x060D72BD, "Stringent");

        Add("Crystalized Lightning", 0x060D72BE, "Scintilla");
        Add("Crystalized Lightning", 0x060D72BF, "Spark");

        Add("Copper Heart", 0x060D70FA, "Corroded Copper Golem");
        Add("Copper Heart", 0x060D70FB, "Verdigris Copper Golem");
        Add("Copper Heart", 0x060D70FC, "Conductive Copper Golem");

        Add("Granite Heart", 0x060D70FD, "Limestone Golem", "Limestone Titan");
        Add("Granite Heart", 0x060D70FE, "Feldspar Golem");
        Add("Granite Heart", 0x060D70FF, "Dolomite Golem");
        Add("Granite Heart", 0x060D7100, "Ancient Granite Golem");

        Add("Iron Heart", 0x060D7101, "Rusted Iron Golem");
        Add("Iron Heart", 0x060D7102, "Magnetized Iron Golem");

        Add("Wood Heart", 0x060D7103, "Pinewood Golem", "Titan of the Pines");
        Add("Wood Heart", 0x060D7104, "Spruce Golem", "Sprucewood Titan");
        Add("Wood Heart", 0x060D7105, "Fir Golem", "Firwood Titan");
        Add("Wood Heart", 0x060D7106, "Ironwood Golem", "Ironwood Titan");

        Add("Obsidian Heart", 0x060D7107, "Unstable Magma Golem");
        Add("Obsidian Heart", 0x060D7108, "Basalt Golem");

        Add("Mud Golem Heart", 0x060D7109, "Silt Golem", "Silt Lord");

        Add("Sand Golem Heart", 0x060D710A, "Sandstone Golem", "Sandstone Titan");
        Add("Sand Golem Heart", 0x060D710B, "Dust Golem");

        Add("Glacial Golem Heart", 0x060D710C, "Ice Golem", "Ice Titan");
        Add("Glacial Golem Heart", 0x060D710D, "Fractured Glacial Golem");
        Add("Glacial Golem Heart", 0x060D710E, "Frozen Titan");
    }
}
