/*
 * Tiers are stored as 0-7 instead of 1-8, matching what players see, and PropertyInt.Tier moved from 10007 to 560.
 * This moves everything the shard has saved over to the new numbering: items, creatures, and market listings.
 *
 * Goes with the world-db change of the same name. A Tier on 10007 is always the old 1-8, and one on 560 the new 0-7.
 *
 * - Menhir mana hotspots (1050200-1050230) keep a 0-3 mana tier there, so only their property moves.
 * - The market vendor for untiered items goes from 0 to -1, in Tier and in MarketVendorTier: 0 is now a real tier.
 * - capstone_run.difficulty_tier and town_event.tier are other numberings and stay.
 *
 * Safe to run more than once: everything but the last step only happens while there are Tiers left on 10007, and the
 * last step, in the same transaction, moves them all.
 */

-- Preview: how many saved Tiers are still on the old property
-- SELECT COUNT(*) FROM biota_properties_int WHERE `type` = 10007;

START TRANSACTION;

UPDATE player_market_listings
   SET ItemTier = ItemTier - 1,
       MarketVendorTier = MarketVendorTier - 1,
       ItemSnapshotJson = IF(
           JSON_EXTRACT(ItemSnapshotJson, '$.PropertiesInt.Tier') IS NULL,
           ItemSnapshotJson,
           JSON_SET(
               ItemSnapshotJson,
               '$.PropertiesInt.Tier',
               CAST(JSON_EXTRACT(ItemSnapshotJson, '$.PropertiesInt.Tier') AS SIGNED) - 1
           )
       )
 WHERE EXISTS (SELECT 1 FROM biota_properties_int WHERE `type` = 10007);

UPDATE player_market_transactions
   SET market_vendor_tier = market_vendor_tier - 1
 WHERE EXISTS (SELECT 1 FROM biota_properties_int WHERE `type` = 10007);

-- FoundRecipeMinTier (550) and FoundRecipeMaxTier (551) on recipes players hold. A max of 0 (never drops) becomes -1
UPDATE biota_properties_int recipe
  JOIN (SELECT 1 AS old_tiers FROM biota_properties_int WHERE `type` = 10007 LIMIT 1) guard
   SET recipe.value = IF(recipe.`type` = 550, GREATEST(recipe.value - 1, 0), recipe.value - 1)
 WHERE recipe.`type` IN (550, 551);

-- an object saved by the new server already has its Tier on 560, and that one is right
DELETE old_tier
  FROM biota_properties_int old_tier
  JOIN biota_properties_int new_tier ON new_tier.object_Id = old_tier.object_Id AND new_tier.`type` = 560
 WHERE old_tier.`type` = 10007;

UPDATE biota_properties_int bpi
  JOIN biota b ON b.id = bpi.object_Id
   SET bpi.`type` = 560,
       bpi.value = IF(b.weenie_Class_Id BETWEEN 1050200 AND 1050230, bpi.value, bpi.value - 1)
 WHERE bpi.`type` = 10007;

COMMIT;
