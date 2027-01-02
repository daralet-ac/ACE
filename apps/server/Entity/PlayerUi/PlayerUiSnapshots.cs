using System.Collections.Generic;

namespace ACE.Server.Entity.PlayerUi;

// The records @playerui sends, as camelCase JSON. The Daralet plugin's Feed/Models.cs mirrors them; tests on both sides
// pin the names.

/// <summary>
/// Who the plugin is talking for, every request this server answers (Kinds), so a newer plugin can tell which of its
/// tabs this server doesn't have yet, and what else this server's commands take that older ones didn't (Features,
/// PlayerUi.Features), so the plugin only sends a command in a form the server reads.
/// </summary>
public record PlayerUiHello(int Protocol, string Name, uint Guid, string[] Kinds, string[] Features);

/// <summary>
/// The player's fellowship. Leader is the leader's guid. MaxMembers is how many it can hold (Fellowship.MaxFellows; a
/// fellowship with no cap would send int.MaxValue, which the plugin reads as no cap).
/// </summary>
public record PlayerUiFellowship(
    string Name,
    uint Leader,
    bool Open,
    bool ShareXp,
    bool EvenShare,
    bool Locked,
    List<PlayerUiFellow> Members,
    int MaxMembers = 0
);

/// <summary>
/// A fellowship member with their vitals. Distance is in meters, or null when they're too far away to say (not in the
/// player's landblock or the ones around it, or in another instance). MapX is east (+) / west (-) and MapY north (+) /
/// south (-), in map units, or null in a dungeon, where the map doesn't reach. InBuilding: they're inside a building, which
/// still has a place on the map (PlayerUiData.GetMapCoords). Focus is the Combat Focus they wear, or null. Buffs and Debuffs
/// are the spell ids in effect on them, one a category, sent only when @playerui fellowship spells asks (null otherwise):
/// the plugin finds each spell's icon in the portal dat.
/// </summary>
public record PlayerUiFellow(
    uint Guid,
    string Name,
    int Level,
    uint Health,
    uint MaxHealth,
    uint Stamina,
    uint MaxStamina,
    uint Mana,
    uint MaxMana,
    float? Distance,
    string Location,
    float? MapX,
    float? MapY,
    bool InBuilding,
    PlayerUiFocus Focus = null,
    List<int> Buffs = null,
    List<int> Debuffs = null
);

/// <summary>A worn Combat Focus: its name and its icon's layers (portal dat ids, 0 for none).</summary>
public record PlayerUiFocus(string Name, uint Icon, uint Underlay, uint Overlay);

/// <summary>
/// The player's social side, for the plugin's Social tab (PlayerUiSocialData): their Appear Offline and fellowship options,
/// friends, squelches, and allegiance (null when they have none).
/// </summary>
public record PlayerUiSocial(
    bool AppearOffline,
    bool IgnoreFellowshipRequests,
    bool AutoAcceptFellowshipRequests,
    bool ShareFellowshipXp,
    bool ShareFellowshipLoot,
    List<PlayerUiFriend> Friends,
    List<PlayerUiSquelch> Squelches,
    PlayerUiAllegiance Allegiance
);

/// <summary>A friend. Online is false for one who appears offline.</summary>
public record PlayerUiFriend(uint Guid, string Name, bool Online);

/// <summary>A squelched character; Account when the squelch is on their whole account.</summary>
public record PlayerUiSquelch(uint Guid, string Name, bool Account);

/// <summary>
/// The player's allegiance: its name, their rank and followers (everyone under them), the XP they've passed to their patron
/// (XpGenerated) and been passed by their vassals (XpReceived), and their monarch (null when they're the monarch), patron
/// and vassals.
/// </summary>
public record PlayerUiAllegiance(
    string Name,
    uint Rank,
    int Followers,
    ulong XpGenerated,
    ulong XpReceived,
    PlayerUiAllegianceMember Monarch,
    PlayerUiAllegianceMember Patron,
    List<PlayerUiAllegianceMember> Vassals
);

/// <summary>
/// One of the player's allegiance. XpGenerated: for the patron, what the player has passed up to them; for a vassal, what
/// the vassal has passed up to the player; for the monarch, 0.
/// </summary>
public record PlayerUiAllegianceMember(uint Guid, string Name, int Level, uint Rank, bool Online, ulong XpGenerated);

/// <summary>
/// Where the player is on the map, the same way as a fellow's MapX / MapY / InBuilding. The plugin works it out itself
/// outdoors; indoors it can't tell a building from a dungeon, so it asks.
/// </summary>
public record PlayerUiPosition(float? MapX, float? MapY, bool InBuilding);

/// <summary>
/// Whether the plugin shows the player's bank (@playerui bankwindow, Player.PlayerUiBankWindow), or their corpses and chests
/// (@playerui lootwindow, Player.PlayerUiLootWindow), in its own window instead of the game's.
/// </summary>
public record PlayerUiWindowSetting(bool On);

/// <summary>
/// The player's character stats, for the plugin's Character tab: the sections the Combat Focus appraisal shows at its
/// bottom (Player.GetStatsSheetSections), each with its title and lines; a section with nothing in it has no lines.
/// </summary>
public record PlayerUiCharacter(List<ACE.Server.WorldObjects.StatsSheetSection> Sections);

/// <summary>
/// The player's rested experience (Player_RestedXp.cs), for the plugin's XP bar (in PlayerUiXp): what's left and the most
/// there can be, the bonus kills earn from it (1.0 doubles their XP), how much an hour of rest adds while less than a level's
/// cost is rested (PerHour), what kills have earned from it since login, and State, one of RestedXpRules' words: resting,
/// combat (in a town in combat mode), away (not in a town), full, maxlevel, norest (too high a level to build any up),
/// lowlevel (too low to start) or off. Past each full LevelCost rested, an hour adds SlowdownPerLevel less (0.5 halves
/// it: RestedXpRules.RateAt), which the plugin needs to say when it's full. Below MinLevel nothing builds up (State lowlevel); logged out, an hour adds
/// OfflineRate of PerHour (0.5 is half). /rested says the same in words (RestedXpRules.Lines).
/// </summary>
public record PlayerUiRested(
    bool Enabled,
    string State,
    long Rested,
    long Max,
    double Bonus,
    long PerHour,
    long EarnedThisSession,
    long LevelCost,
    double SlowdownPerLevel,
    int MinLevel = 0,
    double OfflineRate = 1
);

/// <summary>
/// @playerui xp (PlayerUiXpData), for the plugin's XP bar: the player's level, their total XP, the total their level
/// starts at and the next one does (the same at the highest level, MaxLevel), and their rested experience.
/// </summary>
public record PlayerUiXp(int Level, long TotalXp, long LevelXp, long NextLevelXp, bool MaxLevel, PlayerUiRested Rested);

/// <summary>
/// The ranges loot rolls the plugin's filter stats in, for its loot rules' tooltips (LootGenerationFactory.GetLootFilterRanges).
/// The same for everyone: nothing about the player.
/// </summary>
public record PlayerUiRollRanges(List<PlayerUiRollRange> Ranges);

/// <summary>
/// One stat's range at one tier (0-7): Category and Stat as the Market API names them (Weapon, AttackMod),
/// Min and Max in the units its filter is typed in.
/// </summary>
public record PlayerUiRollRange(string Category, string Stat, int Tier, double Min, double Max);

/// <summary>The player's contracts, for the plugin's Quests tab (PlayerUiQuestData).</summary>
public record PlayerUiQuests(List<PlayerUiQuest> Quests);

/// <summary>
/// One contract: its name and descriptions from the ContractTable, its stage (available, started, done), how many times
/// its progress quest is solved and how many it takes, seconds until its timer is done (DoneIn) and until it can be done
/// again (RepeatsIn), its NPCs, and where they and the quest area are on the map (null in a dungeon).
/// </summary>
public record PlayerUiQuest(
    uint Id,
    string Name,
    string Description,
    string Progress,
    string Stage,
    int? Solves,
    int? MaxSolves,
    double? DoneIn,
    double? RepeatsIn,
    string StartNpc,
    string EndNpc,
    PlayerUiPlace StartAt,
    PlayerUiPlace EndAt,
    PlayerUiPlace Area,
    bool CanAbandon
);

/// <summary>A spot on the map, in the game's map coordinates (east and north positive).</summary>
public record PlayerUiPlace(float MapX, float MapY);

/// <summary>
/// The player's bank, for the plugin's bank window. Open: they have a bank open and are close enough to use it (what every
/// /bank command but balance, log and intro needs). Loaded: its items have come from the database (a moment after opening).
/// Guid is the bank chest's, so the plugin can find its items in what the client was sent. Packs are numbered as /bank packs
/// and /bank inscribe number them. Carried is the side packs the player carries (Number 0), bank open or not: the client
/// only learns a pack's inscription from an appraisal, and one that leaves an inscription out leaves the client's old one
/// in place, so a cleared pack kept its tags in the plugin.
/// </summary>
public record PlayerUiBank(
    bool Open,
    bool Loaded,
    uint Guid,
    int Used,
    int Capacity,
    long Coins,
    long Notes,
    int NoteCount,
    bool AutoSort,
    List<PlayerUiBankPack> Packs,
    List<PlayerUiBankPack> Carried
);

/// <summary>
/// A pack in the bank, or one carried (Number 0). Tags is what it collects, in words (BankCommand.PackTags); Inscription is the text itself.
/// </summary>
public record PlayerUiBankPack(int Number, uint Guid, string Name, string Tags, string Inscription, int Used, int Capacity);

/// <summary>
/// The player's side of the market, for the plugin's Market tab: their account's listings, recent sales and expired
/// listings waiting to be claimed, and whether a Market Broker is near enough (PlayerUiMarket.BrokerRange) for the broker
/// actions. Fees are fractions (0.05 is 5%). Times are seconds from now: ExpiresIn ahead, SoldAgo and ExpiredAgo behind.
/// </summary>
public record PlayerUiMarket(
    bool NearBroker,
    string BrokerName,
    float? BrokerDistance,
    double PayoutFee,
    double CancelFee,
    long PendingPayout,
    List<PlayerUiListing> Listings,
    List<PlayerUiSale> Sales,
    List<PlayerUiExpired> Expired
);

/// <summary>An active listing. Id is the listing's own id, which "cancel" takes.</summary>
public record PlayerUiListing(int Id, string Name, uint WeenieClassId, int? Tier, int Price, double ExpiresIn, PlayerUiIcon Icon);

/// <summary>A sold listing. Payout is what the seller gets after the fee; Claimed: it's been collected from a broker.</summary>
public record PlayerUiSale(int Id, string Name, uint WeenieClassId, int Price, int Payout, bool Claimed, double SoldAgo, PlayerUiIcon Icon);

/// <summary>A listing that ran out unsold, whose item is waiting at the broker.</summary>
public record PlayerUiExpired(int Id, string Name, uint WeenieClassId, int Price, double ExpiredAgo, PlayerUiIcon Icon);

/// <summary>
/// A listed item's icon, as market search has it (MarketListing.IconHex, IconOverlayHex, IconUnderlay): portal.dat ids in
/// hex, the underlay as the kind of item ("Weapon", "Misc"...), and the effect that colours its outline (MarketListing.IconEffect).
/// Null when the listing has no snapshot to read it from.
/// </summary>
public record PlayerUiIcon(string Icon, string Overlay, string Underlay, string Effect);

/// <summary>
/// The arena as the player sees it, for the plugin's Arena tab. State is one of off, idle, queued, watching, defeated
/// (watching the rest of their duel), accepting, starting or fighting; Status says the same in words (ArenaManager.Status).
/// QueuePlace is 0 when they aren't queued. Boards are the ones they've fought a rated duel on. Duels can be watched;
/// Recent are the latest that ended, newest first.
/// </summary>
public record PlayerUiArena(
    bool Enabled,
    int MinimumLevel,
    int StartingRating,
    string State,
    string Status,
    int QueuePlace,
    int QueueCount,
    List<PlayerUiArenaBoard> Boards,
    List<PlayerUiArenaDuel> Duels,
    List<PlayerUiArenaResult> Recent,
    List<string> Maps
);

public record PlayerUiArenaBoard(string Name, int Size, bool Scaled, int Rating, int Wins, int Losses, int Draws);

/// <summary>A duel going on that can be watched. Sides are the fighters' names, "Alice vs Bob".</summary>
public record PlayerUiArenaDuel(int Id, string Sides, int Size, bool Scaled, bool Rated, string Map, string State);

/// <summary>A duel that ended. Winners is null for a draw or one called off.</summary>
public record PlayerUiArenaResult(int Id, string Sides, int Size, bool Scaled, bool Rated, string Map, string Winners, bool CalledOff, double EndedAgo);

/// <summary>
/// Looking for group (@playerui lfg, LfgManager.GetPlayerUiReport). Mine: "seeking" (the player's lfg), "listing" (their
/// fellowship's lfm) or "none"; Activity what for, and Since how many seconds ago. AskedBy: the leader being asked about the
/// player, if any. CantSeek and CantList: why /lfgroup and /lfmore wouldn't work now, or null.
/// </summary>
public record PlayerUiLfg(
    bool Enabled,
    string Mine,
    string Activity,
    double Since,
    bool AutoJoin,
    string AskedBy,
    string CantSeek,
    string CantList,
    bool Leader,
    List<PlayerUiLfgListing> Listings,
    List<PlayerUiLfgSeeker> Seekers,
    List<PlayerUiLfgCapstone> Capstones
);

/// <summary>
/// A fellowship looking for more, as /lfmore list shows it. MinLevel and MaxLevel: both the capstone's level when Activity names
/// one, otherwise the members' lowest and highest. Fits: /lfgroup join would put the player in it. Yours: the player's own.
/// </summary>
public record PlayerUiLfgListing(
    string Leader,
    string Activity,
    int Size,
    int MaxSize,
    int MinLevel,
    int MaxLevel,
    bool AutoJoin,
    double Waited,
    bool Fits,
    bool Yours
);

/// <summary>
/// A player looking for a group. Level: the capstone's when Activity names one, otherwise the player's.
/// Fits: they'd be put in the player's fellowship by its lfm. You: the player themself.
/// </summary>
public record PlayerUiLfgSeeker(string Name, int Level, string Activity, double Waited, bool Fits, bool You);

/// <summary>
/// A capstone /lfgroup and /lfmore know by name: Short is what to type, Level the level its portal lets in from.
/// </summary>
public record PlayerUiLfgCapstone(string Name, string Short, int Level);

/// <summary>
/// A corpse's or an open chest's items, for the plugin's loot rules. Status: "ok"; "gone" (not near enough to use, or not
/// there); "denied" (a corpse someone else's to loot, or a chest this player hasn't got open); "notcorpse" (neither);
/// "closed" (sent unasked when it closes, with the plugin's loot window on, Player.PlayerUiLootWindow; also sent unasked,
/// as the rest, when it opens). Item
/// is each item described the way the Market API describes a listing (ACE.MarketApi.MarketRepository.Describe), so the
/// rules can use the market search's filters.
/// </summary>
public record PlayerUiCorpse(uint Guid, string Status, string Name, List<PlayerUiCorpseItem> Items);

/// <summary>
/// An item on a corpse. Salvageable: salvaging could turn it into salvage (Player.IsSalvageable). Sellable: a Market
/// Broker would list it (MarketBroker.IsSellable: not attuned, bound or unstable, and of a kind it takes). RollQuality:
/// where each rolled stat landed in its range, 0 to 1, by the stat's name in appraisal's Roll Quality section
/// (LootGenerationFactory.GetItemRollRanges); null when nothing on it rolled. Use: the item's own Use text, as the world
/// database has it ("" for none), without what appraisal adds to it. FoundRecipe: what a found recipe teaches, null for
/// anything else. Crafted: what players' crafts have put on it (treatments, modifications, jewelry and trinket imbues) and a
/// trinket's pace, a line each (PlayerUiCraftedLines), null for none.
/// </summary>
public record PlayerUiCorpseItem(
    uint Guid,
    string Name,
    int StackSize,
    int Value,
    int Burden,
    bool Salvageable,
    bool Sellable,
    string Material,
    double? Workmanship,
    ACE.MarketApi.MarketListing Item,
    Dictionary<string, double> RollQuality,
    string Use = null,
    PlayerUiFoundRecipeCopy FoundRecipe = null,
    List<string> Crafted = null
);

/// <summary>
/// One copy of a found recipe: which it is (its WCID, as PlayerUiFoundRecipe has it), its quality (1-100), the trait it
/// teaches (FoundRecipeTrait) and the skill it needs trained. Not whether the player knows it: descriptions are shared
/// (chat links), and the plugin has that from @playerui recipes.
/// </summary>
public record PlayerUiFoundRecipeCopy(uint Wcid, int Quality, string Trait, int Skill);

/// <summary>
/// One of the creatures the plugin asked about. Status says how much there is:
/// <list type="bullet">
/// <item>"ok": a creature near the player, with everything filled in.</item>
/// <item>"player": another player. Only the name is sent; the plugin shows the health the client already has.</item>
/// <item>"gone": not near the player (dead, despawned, too far away, in another instance) or not a creature. Only Guid is set.</item>
/// </list>
/// Threat is null when the creature doesn't keep a threat table.
/// </summary>
public record PlayerUiTarget(
    uint Guid,
    string Status,
    string Name,
    int Level,
    uint Health,
    uint MaxHealth,
    uint Stamina,
    uint MaxStamina,
    uint Mana,
    uint MaxMana,
    float? Distance,
    uint? AttackTarget,
    string AttackTargetName,
    List<PlayerUiEnchantment> Enchantments,
    List<PlayerUiThreat> Threat
);

/// <summary>
/// A spell on a creature: the one in effect in each spell category. SecondsLeft is -1 for one that never runs out.
/// </summary>
public record PlayerUiEnchantment(
    int SpellId,
    string Name,
    uint Level,
    string School,
    bool Beneficial,
    double SecondsLeft,
    uint CasterGuid,
    string CasterName,
    bool Yours,
    uint IconId
);

/// <summary>
/// A row of a monster's threat table: who it would like to attack, and how much.
/// </summary>
public record PlayerUiThreat(uint Guid, string Name, int Threat, bool IsYou, bool IsPlayer);

/// <summary>
/// An item a player linked in chat (@playerui shareitem), as it was when they linked it: Key is the word the plugin asked
/// about it with (@playerui shared), Name what goes in the chat line ("[Name]", PlayerUiItemShares), Owner who linked it,
/// Slots where it's worn or wielded (its ValidLocations, 0 for neither: the plugin compares it with what the reader is
/// wearing there), and Item its description, the same as a corpse item's.
/// </summary>
public record PlayerUiSharedItem(string Key, string Name, string Owner, int Slots, PlayerUiCorpseItem Item);

/// <summary>
/// The answer to @playerui shareitem and shareagain: the item asked about (Guid, 0 for shareagain), and either the share or
/// why there's none (Problem).
/// </summary>
public record PlayerUiShareReply(uint Guid, string Problem, PlayerUiSharedItem Shared);

/// <summary>
/// The answer to @playerui style: the item asked about, the looks the player can choose for it in /style's order (so a
/// look's number is its place here, from 1), null when it has only the one, or why it can't be asked about (Problem).
/// </summary>
public record PlayerUiItemStyleReply(uint Guid, string Name, string Problem, List<PlayerUiItemStyle> Styles);

/// <summary>A look of an item: Showing is the one it has now, Earned one unlocked by a quest.</summary>
public record PlayerUiItemStyle(string Name, bool Showing, bool Earned);

/// <summary>
/// The answer to @playerui shared: the links' items, and the keys there's none for (forgotten after a day, or just text in
/// brackets), so the plugin can tell those from a request that got no answer.
/// </summary>
public record PlayerUiSharedLookup(List<PlayerUiSharedItem> Items, List<string> Missing);

/// <summary>
/// The player's own side of the trade recipes (@playerui recipes), for the plugin's Recipes window: each trade skill, and
/// the found recipes they've learned. Small, since the plugin asks for it every few seconds; the recipes themselves are
/// PlayerUiRecipeBook, asked for once. Version changes when the server's recipes do (a content import), and the plugin then
/// asks for the books again.
/// </summary>
public record PlayerUiRecipes(long Version, List<PlayerUiRecipeSkill> Skills, List<PlayerUiLearnedRecipe> Learned);

/// <summary>
/// A trade skill: Level is what a recipe's difficulty is checked against (the current skill and its luminance
/// augmentation), Training its SkillAdvancementClass (Untrained, Trained, Specialized).
/// </summary>
public record PlayerUiRecipeSkill(int Skill, string Name, int Level, string Training);

/// <summary>A found recipe the player knows, with the best quality they've learned in each trait (0 for none).</summary>
public record PlayerUiLearnedRecipe(uint Wcid, int Bountiful, int Thrifty, int Deft);

/// <summary>
/// A trade skill's Recipe Book as data (@playerui recipebook), the same for everyone: its recipes, easiest first, the items
/// they name (each item once; the recipes point at them by their place in Items), the found recipes that teach them, and
/// the tinkering guide's blocks. Problem says why there's none.
/// </summary>
public record PlayerUiRecipeBook(
    long Version,
    int Skill,
    string Problem,
    List<PlayerUiRecipe> Recipes,
    List<PlayerUiRecipeItem> Items,
    List<PlayerUiFoundRecipe> Found,
    List<string> Tinkering
);

/// <summary>
/// An entry: one recipe, or every tier of one item. Apply: it has no result, but does something to its target (a bandage
/// bound into a kit), which Effect describes.
/// </summary>
public record PlayerUiRecipe(string Name, bool Apply, string Effect, List<PlayerUiRecipeStep> Steps);

/// <summary>
/// One way to make an entry: Tier its place in RecipeBookService.TierNames (null when the entry has no tiers), Skill the
/// skill checked when it isn't the book's, Difficulty what it's checked against (null for no check), Varies when the
/// chance goes by the item's workmanship too (tinkering). Source is used on Target, both and Result places in the book's
/// Items (Result null for none); the amounts are null for 1. Found is the found recipes that teach it, by WCID.
/// </summary>
public record PlayerUiRecipeStep(
    uint Id,
    int? Tier,
    int? Skill,
    uint? Difficulty,
    bool? Varies,
    int Source,
    uint? SourceAmount,
    int Target,
    uint? TargetAmount,
    int? Result,
    uint? Makes,
    List<uint> Found
);

/// <summary>
/// An item a recipe names, or several any of which will do ("Linen or Wool salvage, Wk 1-3"): Wcids is all of them, for
/// counting what the player carries, or null when there are too many. The icon is the first one's.
/// </summary>
public record PlayerUiRecipeItem(string Name, uint Icon, uint? Underlay, uint? Overlay, List<uint> Wcids);

/// <summary>
/// A found recipe: Skill the one it needs trained, when it isn't the book's. TraitOnly: its recipes need no found recipe,
/// and learning it only improves them. Drops: whether it can be found at all at the moment.
/// </summary>
public record PlayerUiFoundRecipe(uint Wcid, string Name, uint Icon, int? Skill, bool TraitOnly, bool Drops);

/// <summary>A long reply's JSON, gzipped, in base64 (PlayerUiProtocol.BuildPackedMessages).</summary>
public record PlayerUiPacked(string Gz);
