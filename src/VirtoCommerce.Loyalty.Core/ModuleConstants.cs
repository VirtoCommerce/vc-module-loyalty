using System.Collections.Generic;
using VirtoCommerce.Platform.Core.Settings;

namespace VirtoCommerce.Loyalty.Core;

public static class ModuleConstants
{
    public static class Security
    {
        public static class Permissions
        {
            public const string Read = "loyalty:read";
            public const string Access = "loyalty:access";
            public const string Create = "loyalty:create";
            public const string Update = "loyalty:update";
            public const string Delete = "loyalty:delete";

            public static string[] AllPermissions { get; } =
            [
                Read,
                Access,
                Create,
                Update,
                Delete,
            ];
        }
    }

    public static class LoyaltyPrograms
    {
        public const string EarnedOperationType = "Earned";
        public const string RedeemedOperationType = "Redeemed";

        public const string ProductProgramType = "ProductPoints";
        public const string DefaultProgramType = "Default";
    }

    public static class MissionTypes
    {
        public const string OrderValue = "OrderValue";
        public const string OrderCount = "OrderCount";
        public const string PerSku = "PerSku";
        public const string PerSkuAll = "PerSkuAll";
        public const string PerSkuAny = "PerSkuAny";
    }

    public static class MissionStatuses
    {
        public const string Draft = "Draft";
        public const string Published = "Published";
        public const string Archived = "Archived";
    }

    public static class MissionProgressStatuses
    {
        public const string InProgress = "InProgress";
        public const string Completed = "Completed";
        public const string Expired = "Expired";
    }

    public static class MissionPeriodicities
    {
        public const string None = "None";
    }

    public static class LoyaltyBalanceCalculationModes
    {
        public const string Customer = "Customer";
        public const string Organization = "Organization";
    }

    /// <summary>
    /// Values for <see cref="Models.LoyaltyBalanceOperationLog.SourceType"/>.
    /// </summary>
    public static class LoyaltySourceTypes
    {
        public const string LoyaltyProgram = nameof(Models.LoyaltyProgram);
        public const string LoyaltyMission = nameof(Models.LoyaltyMission);
    }

    public static class LoyaltyModes
    {
        public const string LoyaltyStore = "Loyalty Store";
        public const string MixedCart = "Mixed Cart";
        public const string CouponRedemption = "Coupon Redemption";
        public const string PaymentMethod = "Payment Method";
    }

    public static class LoyaltyTiers
    {
        /// <summary>
        /// Page size for reading tiers, assignments, stores and orders in batches.
        /// </summary>
        public const int PageSize = 100;

        public const int DefaultReviewPeriodMonths = 12;

        public const int DefaultGracePeriodDays = 30;

        public static class HolderTypes
        {
            public const string Organization = "Organization";
            public const string Customer = "Customer";
        }

        public static class Metrics
        {
            /// <summary>Sum of order totals in the store currency (cancelled orders excluded).</summary>
            public const string OrderTotal = "OrderTotal";
            /// <summary>Number of orders (cancelled orders excluded).</summary>
            public const string OrderCount = "OrderCount";
            /// <summary>Loyalty points earned.</summary>
            public const string PointsEarned = "PointsEarned";

            public static readonly string[] All = [OrderTotal, OrderCount, PointsEarned];
        }

        public static class PeriodTypes
        {
            public const string RollingMonths = "RollingMonths";
            public const string CalendarYear = "CalendarYear";
            public const string SinceAssigned = "SinceAssigned";

            public static readonly string[] All = [RollingMonths, CalendarYear, SinceAssigned];
        }

        public static class RuleOperators
        {
            public const string All = "All";
            public const string Any = "Any";
        }

        public static class ChangeTypes
        {
            public const string Initial = "Initial";
            public const string Upgrade = "Upgrade";
            public const string Downgrade = "Downgrade";
            public const string Retained = "Retained";
            public const string GraceStarted = "GraceStarted";
            public const string Manual = "Manual";
            public const string Locked = "Locked";
            public const string Unlocked = "Unlocked";
        }

        public static class Sources
        {
            public const string Auto = "Auto";
            public const string Manual = "Manual";
        }

        public static class EvaluationModes
        {
            /// <summary>After an order: upgrades only.</summary>
            public const string Realtime = "Realtime";
            /// <summary>Recurring review: upgrades, retention review, grace and downgrades.</summary>
            public const string Scheduled = "Scheduled";
        }

        public const string MemberGroupPrefix = "Loyalty-";
    }

    public const string LoyaltyPaymentMethodGatewayCode = "LoyaltyPaymentMethod";

    public const string FallbackLoyaltyCurrencyCode = "XPT";

    public static class Settings
    {
        public static class General
        {
            public static SettingDescriptor Enable { get; } = new()
            {
                Name = "Loyalty.Enable",
                GroupName = "Loyalty|General",
                ValueType = SettingValueType.Boolean,
                DefaultValue = false,
                IsPublic = true,
            };

            public static SettingDescriptor LoyaltyMode { get; } = new()
            {
                Name = "Loyalty.Mode",
                GroupName = "Loyalty|General",
                ValueType = SettingValueType.ShortText,
                IsPublic = true,
                AllowedValues = [LoyaltyModes.LoyaltyStore, LoyaltyModes.MixedCart, LoyaltyModes.CouponRedemption, LoyaltyModes.PaymentMethod]
            };

            public static SettingDescriptor LoyaltyCurrency { get; } = new()
            {
                Name = "Loyalty.Currency",
                GroupName = "Loyalty|General",
                ValueType = SettingValueType.ShortText,
                IsPublic = true,
            };

            public static SettingDescriptor DefaultProductMultiplyFactor { get; } = new()
            {
                Name = "Loyalty.DefaultProductMultiplyFactor",
                GroupName = "Loyalty|General",
                ValueType = SettingValueType.Decimal,
                DefaultValue = 1m,
                IsPublic = true,
            };

            /// <summary>
            /// What one point is worth in the store currency. 0 = the storefront shows points without their value.
            /// </summary>
            public static SettingDescriptor PointValue { get; } = new()
            {
                Name = "Loyalty.PointValue",
                GroupName = "Loyalty|General",
                ValueType = SettingValueType.Decimal,
                DefaultValue = 0m,
                IsPublic = true,
            };

            public static SettingDescriptor MissionsEnable { get; } = new()
            {
                Name = "Loyalty.Missions.Enable",
                GroupName = "Loyalty|Missions",
                ValueType = SettingValueType.Boolean,
                DefaultValue = false,
                IsPublic = true,
            };

            public static SettingDescriptor LoyaltyBalanceCalculationMode { get; } = new()
            {
                Name = "Loyalty.LoyaltyBalanceCalculationMode",
                GroupName = "Loyalty|Missions",
                ValueType = SettingValueType.ShortText,
                IsPublic = false,
                DefaultValue = LoyaltyBalanceCalculationModes.Customer,
                AllowedValues = [LoyaltyBalanceCalculationModes.Customer, LoyaltyBalanceCalculationModes.Organization],
            };

            public static SettingDescriptor TiersEnable { get; } = new()
            {
                Name = "Loyalty.Tiers.Enable",
                GroupName = "Loyalty|Tiers",
                ValueType = SettingValueType.Boolean,
                DefaultValue = false,
                IsPublic = true,
            };

            public static SettingDescriptor TiersReviewPeriodMonths { get; } = new()
            {
                Name = "Loyalty.Tiers.ReviewPeriodMonths",
                GroupName = "Loyalty|Tiers",
                ValueType = SettingValueType.Integer,
                DefaultValue = LoyaltyTiers.DefaultReviewPeriodMonths,
                IsPublic = true,
            };

            public static SettingDescriptor TiersGracePeriodDays { get; } = new()
            {
                Name = "Loyalty.Tiers.GracePeriodDays",
                GroupName = "Loyalty|Tiers",
                ValueType = SettingValueType.Integer,
                DefaultValue = LoyaltyTiers.DefaultGracePeriodDays,
                IsPublic = true,
            };

            public static IEnumerable<SettingDescriptor> AllGeneralSettings
            {
                get
                {
                    yield return Enable;
                    yield return LoyaltyMode;
                    yield return LoyaltyCurrency;
                    yield return DefaultProductMultiplyFactor;
                    yield return PointValue;
                    yield return MissionsEnable;
                    yield return LoyaltyBalanceCalculationMode;
                    yield return TiersEnable;
                    yield return TiersReviewPeriodMonths;
                    yield return TiersGracePeriodDays;
                }
            }
        }

        public static IEnumerable<SettingDescriptor> StoreSettings
        {
            get
            {
                yield return General.Enable;
                yield return General.LoyaltyMode;
                yield return General.LoyaltyCurrency;
                yield return General.DefaultProductMultiplyFactor;
                yield return General.PointValue;
                yield return General.MissionsEnable;
                yield return General.LoyaltyBalanceCalculationMode;
                yield return General.TiersEnable;
                yield return General.TiersReviewPeriodMonths;
                yield return General.TiersGracePeriodDays;
            }
        }

        public static IEnumerable<SettingDescriptor> AllSettings
        {
            get
            {
                return General.AllGeneralSettings;
            }
        }
    }
}
