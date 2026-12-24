using ACE.Database.Models.Shard;
using ACE.Server.WorldObjects;

namespace ACE.Server.Market;

public static class PlayerMarketVendorFilter
{
    /// <summary>
    /// The Tier of the market vendor for items without a tier (MarketBroker.IsNonTier), and the MarketVendorTier of their
    /// listings. Tier 0 is a tier like any other.
    /// </summary>
    public const int UntieredVendorTier = -1;

    /// <summary>
    /// For now, use the vendor's Tier property directly for routing listings.
    /// </summary>
    public static int GetVendorTierFromVendor(Vendor vendor) => vendor.Tier ?? UntieredVendorTier;

    public static bool VendorMatchesListing(Vendor vendor, PlayerMarketListing listing)
    {
        return listing.MarketVendorTier == GetVendorTierFromVendor(vendor);
    }
}
