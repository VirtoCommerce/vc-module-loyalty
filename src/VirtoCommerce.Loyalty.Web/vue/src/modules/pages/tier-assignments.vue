<template>
  <!-- Who holds which tier in a store: the organizations (or customers) with their review dates and locks -->
  <VcBlade
    :title="$t('LOYALTY.MENU.CUSTOMER_TIERS')"
    :toolbar-items="bladeToolbar"
    :loading="loading"
    width="60%"
  >
    <VcDataTable
      v-model:search-value="searchValue"
      v-model:sort-field="sortField"
      v-model:sort-order="sortOrder"
      :items="items"
      :total-count="totalCount"
      :pagination="pagination"
      :searchable="true"
      search-bar
      :global-filters="globalFilters"
      state-key="LOYALTY_TIER_ASSIGNMENTS"
      :active-item-id="activeItemId"
      :show-all-columns="!childOpen"
      :empty-state="{ icon: 'lucide-users', title: $t('LOYALTY.TIERS.ASSIGNMENTS_EMPTY') }"
      @row-click="(e: { data: TierAssignment }) => openHolder(e.data)"
      @pagination-click="pagination.goToPage"
      @filter="onFilter"
    >
      <VcColumn
        id="holderName"
        :title="$t('LOYALTY.TIERS.FIELDS.HOLDER')"
        sortable
        always-visible
        mobile-role="title"
      >
        <template #body="{ data }">{{ data.holderName || data.holderId }}</template>
      </VcColumn>
      <VcColumn
        id="tierId"
        :title="$t('LOYALTY.TIERS.FIELDS.TIER')"
        always-visible
        mobile-role="status"
      >
        <template #body="{ data }">
          <span class="tw-inline-flex tw-items-center tw-gap-2">
            <span
              class="ly-tier-dot"
              :style="{ background: tierById(data.tierId)?.color || 'var(--neutrals-300)' }"
            />
            {{ tierById(data.tierId)?.name ?? data.tierId }}
          </span>
        </template>
      </VcColumn>
      <VcColumn
        id="assignedDate"
        :title="$t('LOYALTY.TIERS.FIELDS.ASSIGNED')"
        type="date"
        sortable
      />
      <VcColumn
        id="reviewDate"
        :title="$t('LOYALTY.TIERS.FIELDS.REVIEW_DATE')"
        type="date"
        sortable
        mobile-role="field"
      />
      <VcColumn
        id="isLocked"
        :title="$t('LOYALTY.FIELDS.STATUS')"
      >
        <template #body="{ data }">
          <VcStatus
            v-if="data.isLocked"
            variant="warning"
            >{{ $t("LOYALTY.TIERS.LOCKED") }}</VcStatus
          >
          <VcStatus
            v-else-if="data.graceUntil"
            variant="danger"
            >{{ $t("LOYALTY.TIERS.IN_GRACE") }}</VcStatus
          >
          <VcStatus
            v-else
            :variant="data.source === 'Manual' ? 'info' : 'success'"
            >{{ $t(data.source === "Manual" ? "LOYALTY.TIERS.SOURCE_MANUAL" : "LOYALTY.TIERS.SOURCE_AUTO") }}</VcStatus
          >
        </template>
      </VcColumn>
    </VcDataTable>
  </VcBlade>
</template>

<script setup lang="ts">
import { useAsync, useBlade, useDataTablePagination, useDataTableSort, useFunctions, useLatestRequest, useTableSearch, type IBladeToolbar, type SearchBarField } from "@vc-shell/framework";
import { VcBlade, VcColumn, VcDataTable, VcStatus } from "@vc-shell/framework/ui";
import { computed, ref, watch } from "vue";
import { useI18n } from "vue-i18n";
import { searchStores, useChildOpen, type Option } from "../api";
import { tiersApi, type LoyaltyTier, type TierAssignment } from "../tiers-api";

defineBlade({
  url: "/loyalty-customer-tiers",
  name: "LoyaltyTierAssignments",
  isWorkspace: true,
  permissions: ["loyalty:access"],
  menuItem: {
    title: "LOYALTY.MENU.CUSTOMER_TIERS",
    icon: "lucide-users",
    priority: 43,
  },
});

// options (when opened from a tier): storeId, tierId
const { t } = useI18n({ useScope: "global" });
const { options, openBlade, exposeToChildren } = useBlade<{ storeId?: string; tierId?: string }>();
const { debounce } = useFunctions();

const PAGE_SIZE = 20;
const STATE = "LOYALTY_TIER_ASSIGNMENTS";
const items = ref<TierAssignment[]>([]);
const totalCount = ref(0);
const activeItemId = ref<string>();
const { childOpen, track } = useChildOpen();

const { sortField, sortOrder, sortExpression } = useDataTableSort({ stateKey: STATE, initialField: "modifiedDate", initialDirection: "DESC" });
const { searchValue } = useTableSearch({ stateKey: STATE });
const pagination = useDataTablePagination({ stateKey: STATE, pageSize: PAGE_SIZE, totalCount });

// filters: one store (tiers are per store), its tier, locked only
const stores = ref<Option[]>([]);
const tiers = ref<LoyaltyTier[]>([]);
const storeId = ref<string | undefined>(options.value?.storeId);
const tierId = ref<string | undefined>(options.value?.tierId);
const lockedOnly = ref(false);

searchStores(undefined, 0, undefined, 100).then((r) => {
  stores.value = r.results;
  if (!storeId.value && r.results.length === 1) storeId.value = r.results[0].id;
});

watch(
  storeId,
  async (id) => {
    tiers.value = id ? ((await tiersApi.search({ storeId: id, take: 100 })).results ?? []) : [];
  },
  { immediate: true },
);
const tierById = (id?: string) => tiers.value.find((x) => x.id === id);

const globalFilters = computed<SearchBarField[]>(() => [
  { id: "storeId", label: t("LOYALTY.FIELDS.STORE"), filter: { options: stores.value.map((s) => ({ value: s.id, label: s.name })) } },
  { id: "tierId", label: t("LOYALTY.TIERS.FIELDS.TIER"), filter: { options: tiers.value.map((x) => ({ value: x.id!, label: x.name ?? x.code ?? x.id! })) } },
  { id: "lockedOnly", label: t("LOYALTY.TIERS.LOCKED_ONLY"), filter: { toggle: true } },
]);

function onFilter(event: { filters: Record<string, unknown> }) {
  storeId.value = (event.filters.storeId as string | undefined) || storeId.value;
  tierId.value = (event.filters.tierId as string | undefined) || undefined;
  lockedOnly.value = !!event.filters.lockedOnly;
}

const search = useLatestRequest();
const { loading, action: load } = useAsync(async () => {
  const result = await search.latest(
    tiersApi.searchAssignments({
      storeId: storeId.value,
      tierId: tierId.value,
      isLocked: lockedOnly.value ? true : undefined,
      keyword: searchValue.value || undefined,
      sort: sortExpression.value,
      skip: pagination.skip,
      take: PAGE_SIZE,
    }),
  );
  if (!result) return;
  items.value = result.results ?? [];
  totalCount.value = result.totalCount ?? 0;
});

watch([searchValue, storeId, tierId, lockedOnly], () => pagination.setPage(1));
watch([sortExpression, searchValue, storeId, tierId, lockedOnly, () => pagination.skip], debounce(load, 300), { immediate: true });

function openHolder(assignment: TierAssignment) {
  activeItemId.value = assignment.id;
  const close = track();
  openBlade({
    name: "LoyaltyTierHolder",
    options: { storeId: assignment.storeId, holderType: assignment.holderType, holderId: assignment.holderId, holderName: assignment.holderName },
    onClose: () => {
      activeItemId.value = undefined;
      close();
    },
  });
}

const bladeToolbar = ref<IBladeToolbar[]>([
  { id: "refresh", title: t("LOYALTY.ACTIONS.REFRESH"), icon: "lucide-refresh-cw", clickHandler: () => load() },
  {
    id: "assign",
    title: t("LOYALTY.TIERS.ASSIGN"),
    icon: "lucide-user-plus",
    permissions: ["loyalty:update"],
    disabled: computed(() => !storeId.value),
    clickHandler: () => openBlade({ name: "LoyaltyTierAssign", options: { storeId: storeId.value, mode: "assign" }, onClose: track() }),
  },
  {
    id: "dryRun",
    title: t("LOYALTY.TIERS.EVALUATION.DRY_RUN"),
    icon: "lucide-flask-conical",
    permissions: ["loyalty:update"],
    disabled: computed(() => !storeId.value),
    clickHandler: () => openBlade({ name: "LoyaltyTierEvaluation", options: { storeId: storeId.value, dryRun: true }, onClose: track() }),
  },
  {
    id: "evaluate",
    title: t("LOYALTY.TIERS.EVALUATION.RUN"),
    icon: "lucide-play",
    permissions: ["loyalty:update"],
    disabled: computed(() => !storeId.value),
    clickHandler: () => openBlade({ name: "LoyaltyTierEvaluation", options: { storeId: storeId.value, dryRun: false }, onClose: track() }),
  },
]);

exposeToChildren({ reload: () => load() });
</script>
