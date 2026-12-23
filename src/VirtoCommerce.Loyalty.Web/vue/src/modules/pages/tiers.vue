<template>
  <VcBlade
    :title="$t('LOYALTY.MENU.TIERS')"
    :toolbar-items="bladeToolbar"
    :loading="loading"
    width="50%"
  >
    <VcDataTable
      v-model:search-value="searchValue"
      v-model:sort-field="sortField"
      v-model:sort-order="sortOrder"
      v-model:selection="selection"
      selection-mode="multiple"
      :items="items"
      :total-count="totalCount"
      :pagination="pagination"
      :searchable="true"
      search-bar
      :global-filters="globalFilters"
      state-key="LOYALTY_TIERS"
      :active-item-id="activeChildParam"
      :show-all-columns="!childOpen"
      :row-actions="rowActions"
      row-actions-mode="dropdown"
      :empty-state="{ icon: 'lucide-medal', title: $t('LOYALTY.TIERS.EMPTY') }"
      @row-click="(e: { data: LoyaltyTier }) => openDetails(e.data.id)"
      @pagination-click="pagination.goToPage"
      @filter="onFilter"
    >
      <VcColumn
        id="level"
        :title="$t('LOYALTY.TIERS.FIELDS.LEVEL')"
        type="number"
        sortable
        always-visible
        width="80px"
      />
      <VcColumn
        id="name"
        :title="$t('LOYALTY.FIELDS.NAME')"
        sortable
        always-visible
        mobile-role="title"
      >
        <template #body="{ data }">
          <span class="tw-inline-flex tw-items-center tw-gap-2">
            <span
              class="ly-tier-dot"
              :style="{ background: data.color || 'var(--neutrals-300)' }"
            />
            {{ data.name }}
          </span>
        </template>
      </VcColumn>
      <VcColumn
        id="code"
        :title="$t('LOYALTY.TIERS.FIELDS.CODE')"
        sortable
      />
      <VcColumn
        id="storeId"
        :title="$t('LOYALTY.FIELDS.STORE')"
        sortable
        mobile-role="field"
      />
      <VcColumn
        id="pointsMultiplier"
        :title="$t('LOYALTY.TIERS.FIELDS.MULTIPLIER')"
        sortable
      >
        <!-- a number column rounds to integers: 1.25 would read 1 -->
        <template #body="{ data }">×{{ data.pointsMultiplier }}</template>
      </VcColumn>
      <VcColumn
        id="isActive"
        :title="$t('LOYALTY.FIELDS.STATUS')"
        always-visible
        mobile-role="status"
      >
        <template #body="{ data }">
          <VcStatus :variant="data.isActive ? 'success' : 'info'">{{
            $t(data.isActive ? "LOYALTY.STATUS.ACTIVE" : "LOYALTY.STATUS.INACTIVE")
          }}</VcStatus>
          <VcStatus
            v-if="data.isManualOnly"
            variant="warning"
            class="tw-ml-1"
            >{{ $t("LOYALTY.TIERS.FIELDS.MANUAL_ONLY") }}</VcStatus
          >
        </template>
      </VcColumn>
    </VcDataTable>
  </VcBlade>
</template>

<script setup lang="ts">
import {
  useAsync,
  useBlade,
  useDataTablePagination,
  useDataTableSort,
  useFunctions,
  useLatestRequest,
  useLoading,
  usePermissions,
  usePopup,
  useTableSearch,
  type IBladeToolbar,
} from "@vc-shell/framework";
import { VcBlade, VcColumn, VcDataTable, VcStatus } from "@vc-shell/framework/ui";
import { computed, ref, watch } from "vue";
import { useI18n } from "vue-i18n";
import { useChildOpen } from "../api";
import { useListFilters } from "../filters";
import { TierApiError, tiersApi, type LoyaltyTier } from "../tiers-api";

defineBlade({
  url: "/loyalty-tiers",
  name: "LoyaltyTiers",
  isWorkspace: true,
  permissions: ["loyalty:access"],
  menuItem: {
    title: "LOYALTY.MENU.TIERS",
    icon: "lucide-medal",
    priority: 42,
  },
});

const { t } = useI18n({ useScope: "global" });
const { activeChildParam, openBlade, exposeToChildren, closeChildren } = useBlade();
const { debounce } = useFunctions();
const { showConfirmation, showError } = usePopup();
const { hasAccess } = usePermissions();

const PAGE_SIZE = 20;
const STATE = "LOYALTY_TIERS";
const items = ref<LoyaltyTier[]>([]);
const totalCount = ref(0);
const selection = ref<LoyaltyTier[]>([]);
const { childOpen, track } = useChildOpen();

const { sortField, sortOrder, sortExpression } = useDataTableSort({ stateKey: STATE, initialField: "level", initialDirection: "ASC" });
const { searchValue } = useTableSearch({ stateKey: STATE });
const pagination = useDataTablePagination({ stateKey: STATE, pageSize: PAGE_SIZE, totalCount });

// the store filter (tiers are per store) and "active only"
const { filters, globalFilters, onFilter } = useListFilters(t);

const openDetails = (id?: string) =>
  openBlade({ name: "LoyaltyTierDetails", param: id, options: { storeId: filters.value.storeIds?.[0] }, onClose: track() });

const search = useLatestRequest();
const { loading: listLoading, action: load } = useAsync(async () => {
  const result = await search.latest(
    tiersApi.search({
      keyword: searchValue.value || undefined,
      storeId: filters.value.storeIds?.[0],
      isActive: filters.value.onlyActive,
      sort: sortExpression.value,
      skip: pagination.skip,
      take: PAGE_SIZE,
    }),
  );
  if (!result) return;
  items.value = result.results ?? [];
  totalCount.value = result.totalCount ?? 0;
});

const { loading: deleteLoading, action: remove } = useAsync<string[]>((ids) => tiersApi.delete(ids ?? []));
const loading = useLoading(listLoading, deleteLoading);

watch([searchValue, filters], () => pagination.setPage(1));
watch([sortExpression, searchValue, filters, () => pagination.skip], debounce(load, 300), { immediate: true });

async function confirmDelete(list: LoyaltyTier[]) {
  await closeChildren(async () => {
    if (!(await showConfirmation(t("LOYALTY.TIERS.DELETE_CONFIRM", { count: list.length })))) return;
    try {
      await remove(list.map((x) => x.id!));
    } catch (e) {
      if (e instanceof TierApiError) showError(e.message);
      else throw e;
    }
    selection.value = [];
    await load();
  });
}

const rowActions = (item: LoyaltyTier) => [
  {
    id: "delete",
    icon: "lucide-trash-2",
    title: t("LOYALTY.ACTIONS.DELETE"),
    type: "danger" as const,
    variant: "danger" as const,
    hidden: !hasAccess("loyalty:delete"),
    clickHandler: () => confirmDelete([item]),
  },
];

const bladeToolbar = ref<IBladeToolbar[]>([
  { id: "refresh", title: t("LOYALTY.ACTIONS.REFRESH"), icon: "lucide-refresh-cw", clickHandler: () => load() },
  { id: "add", title: t("LOYALTY.ACTIONS.ADD"), icon: "lucide-plus", permissions: ["loyalty:create"], clickHandler: () => openDetails() },
  {
    id: "delete",
    title: t("LOYALTY.ACTIONS.DELETE"),
    icon: "lucide-trash-2",
    permissions: ["loyalty:delete"],
    disabled: computed(() => !selection.value.length),
    clickHandler: () => confirmDelete(selection.value),
  },
]);

exposeToChildren({ reload: () => load() });
</script>
