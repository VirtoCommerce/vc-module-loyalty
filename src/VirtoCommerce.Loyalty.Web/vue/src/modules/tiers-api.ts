// Loyalty tiers REST API (api/loyalty-tiers). Hand-written types: regenerate the client with
// `yarn generate-api-client` against a platform running this module to replace them.

export interface LocalizedString {
  values?: Record<string, string>;
}

export interface TierRule {
  metric?: string;
  value?: number;
}

export interface TierPeriod {
  type?: string;
  months?: number;
}

export interface TierRuleSet {
  operator?: string;
  period?: TierPeriod;
  rules?: TierRule[];
}

export interface LoyaltyTier {
  id?: string;
  storeId?: string;
  code?: string;
  name?: string;
  localizedName?: LocalizedString;
  description?: LocalizedString;
  level?: number;
  color?: string;
  iconUrl?: string;
  isActive?: boolean;
  isManualOnly?: boolean;
  pointsMultiplier?: number;
  memberGroup?: string;
  entryRules?: TierRuleSet;
  retentionRules?: TierRuleSet;
  createdDate?: string;
  modifiedDate?: string;
}

export interface TierAssignment {
  id?: string;
  storeId?: string;
  holderType?: string;
  holderId?: string;
  holderName?: string;
  tierId?: string;
  assignedDate?: string;
  reviewDate?: string;
  graceUntil?: string;
  isLocked?: boolean;
  lockReason?: string;
  source?: string;
  modifiedDate?: string;
}

export interface TierMetrics {
  periodStart?: string;
  periodEnd?: string;
  orderTotal?: number;
  orderCount?: number;
  pointsEarned?: number;
}

export interface TierHistory {
  id?: string;
  holderType?: string;
  holderId?: string;
  fromTierId?: string;
  toTierId?: string;
  changeType?: string;
  reason?: string;
  metrics?: TierMetrics;
  createdDate?: string;
  createdBy?: string;
}

export interface TierRuleProgress {
  metric?: string;
  current?: number;
  target?: number;
  remaining?: number;
  percent?: number;
  isMet?: boolean;
}

export interface TierStatus {
  holderType?: string;
  holderId?: string;
  currentTier?: LoyaltyTier;
  nextTier?: LoyaltyTier;
  nextTierProgress?: TierRuleProgress[];
  retentionProgress?: TierRuleProgress[];
  assignedDate?: string;
  reviewDate?: string;
  graceUntil?: string;
  isLocked?: boolean;
  isAtRisk?: boolean;
  pointsMultiplier?: number;
  tiers?: LoyaltyTier[];
}

export interface TierChange {
  holder?: { storeId?: string; holderType?: string; holderId?: string };
  fromTierId?: string;
  fromTierCode?: string;
  toTierId?: string;
  toTierCode?: string;
  changeType?: string;
  reason?: string;
  metrics?: TierMetrics;
  isDryRun?: boolean;
  isSkipped?: boolean;
}

interface SearchResult<T> {
  results?: T[];
  totalCount?: number;
}

/** A request the server rejected with a list of messages (HTTP 400). */
export class TierApiError extends Error {
  constructor(public messages: string[]) {
    super(messages.join("; "));
  }
}

async function call<T>(url: string, method: string, body?: unknown): Promise<T> {
  const res = await fetch(url, {
    method,
    headers: body === undefined ? { Accept: "application/json" } : { "Content-Type": "application/json", Accept: "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await res.text();
  if (res.status === 400) {
    let messages: string[] = [];
    try {
      const parsed = JSON.parse(text);
      messages = (Array.isArray(parsed) ? parsed : [parsed]).map((x) => (typeof x === "string" ? x : x?.errorMessage ?? x?.title)).filter(Boolean);
    } catch {
      messages = [text];
    }
    throw new TierApiError(messages.length ? messages : [res.statusText]);
  }
  if (!res.ok) throw new Error(`${res.status} ${res.statusText}: ${url}`);
  return (text ? JSON.parse(text) : undefined) as T;
}

const BASE = "/api/loyalty-tiers";

export const tiersApi = {
  search: (criteria: { storeId?: string; isActive?: boolean; keyword?: string; sort?: string; skip?: number; take?: number }) =>
    call<SearchResult<LoyaltyTier>>(`${BASE}/search`, "POST", criteria),
  get: (id: string) => call<LoyaltyTier>(`${BASE}/${encodeURIComponent(id)}`, "GET"),
  getNew: (storeId?: string) => {
    const query = storeId ? "?storeId=" + encodeURIComponent(storeId) : "";
    return call<LoyaltyTier>(`${BASE}/new${query}`, "GET");
  },
  create: (tier: LoyaltyTier) => call<LoyaltyTier>(BASE, "POST", tier),
  update: (tier: LoyaltyTier) => call<LoyaltyTier>(BASE, "PUT", tier),
  delete: (ids: string[]) => {
    const query = ids.map((x) => "ids=" + encodeURIComponent(x)).join("&");
    return call<void>(`${BASE}?${query}`, "DELETE");
  },

  searchAssignments: (criteria: {
    storeId?: string;
    holderType?: string;
    holderIds?: string[];
    tierId?: string;
    isLocked?: boolean;
    keyword?: string;
    sort?: string;
    skip?: number;
    take?: number;
  }) => call<SearchResult<TierAssignment>>(`${BASE}/assignments/search`, "POST", criteria),
  assign: (request: { storeId: string; holderType: string; holderId: string; tierId: string; reason?: string; lock?: boolean }) =>
    call<TierAssignment>(`${BASE}/assignments`, "POST", request),
  setLock: (request: { storeId: string; holderType: string; holderId: string; isLocked: boolean; reason?: string }) =>
    call<TierAssignment>(`${BASE}/assignments/lock`, "POST", request),

  searchHistory: (criteria: { storeId?: string; holderType?: string; holderId?: string; sort?: string; skip?: number; take?: number }) =>
    call<SearchResult<TierHistory>>(`${BASE}/history/search`, "POST", criteria),
  status: (storeId: string, holderType: string, holderId: string) =>
    call<TierStatus>(
      `${BASE}/status?storeId=${encodeURIComponent(storeId)}&holderType=${encodeURIComponent(holderType)}&holderId=${encodeURIComponent(holderId)}`,
      "GET",
    ),
  evaluate: (request: { storeId: string; holderIds?: string[]; mode?: string; dryRun: boolean }) => call<TierChange[]>(`${BASE}/evaluate`, "POST", request),
};

export const METRICS = ["OrderTotal", "OrderCount", "PointsEarned"] as const;
export const PERIOD_TYPES = ["RollingMonths", "CalendarYear", "SinceAssigned"] as const;
export const OPERATORS = ["All", "Any"] as const;

export const metricKey = (metric?: string) => `LOYALTY.TIERS.METRICS.${(metric ?? "").toUpperCase()}`;
export const changeTypeKey = (changeType?: string) => `LOYALTY.TIERS.CHANGE_TYPES.${(changeType ?? "").toUpperCase()}`;

export function changeTypeVariant(changeType?: string) {
  switch (changeType) {
    case "Upgrade":
    case "Initial":
    case "Retained":
      return "success";
    case "Downgrade":
      return "danger";
    case "GraceStarted":
      return "warning";
    default:
      return "info";
  }
}

// organizations and contacts, by id or keyword (the holder picker and holder names)
export interface MemberOption {
  id: string;
  name: string;
}

export async function searchMembers(memberType: "Organization" | "Contact", keyword?: string, skip = 0, ids?: string[], take = ids?.length || 20) {
  const r = await call<SearchResult<{ id: string; name?: string }>>("/api/members/search", "POST", {
    memberType,
    keyword: keyword || undefined,
    objectIds: ids?.length ? ids : undefined,
    responseGroup: "Default",
    skip,
    take,
  });
  return { results: (r.results ?? []).map((m) => ({ id: m.id, name: m.name || m.id })), totalCount: r.totalCount ?? 0 };
}
