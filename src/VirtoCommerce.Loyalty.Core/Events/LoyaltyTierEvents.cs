using System.Collections.Generic;
using VirtoCommerce.Loyalty.Core.Models.Tiers;
using VirtoCommerce.Platform.Core.Events;

namespace VirtoCommerce.Loyalty.Core.Events;

public class LoyaltyTierChangingEvent(IEnumerable<GenericChangedEntry<LoyaltyTier>> changedEntries)
    : GenericChangedEntryEvent<LoyaltyTier>(changedEntries);

public class LoyaltyTierChangedEvent(IEnumerable<GenericChangedEntry<LoyaltyTier>> changedEntries)
    : GenericChangedEntryEvent<LoyaltyTier>(changedEntries);

/// <summary>
/// Raised before a holder's tier assignment is saved.
/// </summary>
public class LoyaltyTierAssignmentChangingEvent(IEnumerable<GenericChangedEntry<LoyaltyTierAssignment>> changedEntries)
    : GenericChangedEntryEvent<LoyaltyTierAssignment>(changedEntries);

/// <summary>
/// Raised after a holder's tier assignment is saved: a tier was reached, lost, locked or changed by hand.
/// Old and new entries carry the previous and the current tier. Notifications and webhooks build on it.
/// </summary>
public class LoyaltyTierAssignmentChangedEvent(IEnumerable<GenericChangedEntry<LoyaltyTierAssignment>> changedEntries)
    : GenericChangedEntryEvent<LoyaltyTierAssignment>(changedEntries);

public class LoyaltyTierHistoryChangingEvent(IEnumerable<GenericChangedEntry<LoyaltyTierHistory>> changedEntries)
    : GenericChangedEntryEvent<LoyaltyTierHistory>(changedEntries);

public class LoyaltyTierHistoryChangedEvent(IEnumerable<GenericChangedEntry<LoyaltyTierHistory>> changedEntries)
    : GenericChangedEntryEvent<LoyaltyTierHistory>(changedEntries);
