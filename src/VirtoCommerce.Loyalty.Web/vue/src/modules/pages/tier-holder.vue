<template>
  <!-- One holder's tier: where it stands, how far the next tier is, and every change so far -->
  <VcBlade
    :title="options?.holderName || options?.holderId || $t('LOYALTY.TIERS.HOLDER_TITLE')"
    :toolbar-items="bladeToolbar"
    :loading="loading"
    width="50%"
  >
    <VcContainer>
      <div class="tw-space-y-4">
        <VcCard :header="$t('LOYALTY.TIERS.CURRENT_TIER')">
          <div class="tw-p-4 tw-space-y-2">
            <div class="tw-flex tw-items-center tw-gap-3">
              <span
                class="ly-tier-dot ly-tier-dot--large"
                :style="{ background: status?.currentTier?.color || 'var(--neutrals-300)' }"
              />
              <span class="tw-text-lg tw-font-bold">{{ status?.currentTier?.name ?? $t("LOYALTY.TIERS.NO_TIER") }}</span>
              <VcStatus
                v-if="status?.isLocked"
                variant="warning"
                >{{ $t("LOYALTY.TIERS.LOCKED") }}</VcStatus
              >
              <VcStatus
                v-if="status?.isAtRisk && !status?.isLocked"
                variant="danger"
                >{{ $t("LOYALTY.TIERS.AT_RISK") }}</VcStatus
              >
            </div>
            <div
              v-if="status?.currentTier"
              class="tw-grid tw-grid-cols-2 tw-gap-2 tw-text-sm"
            >
              <span>{{ $t("LOYALTY.TIERS.FIELDS.ASSIGNED") }}: {{ date(status.assignedDate) }}</span>
              <span>{{ $t("LOYALTY.TIERS.FIELDS.REVIEW_DATE") }}: {{ date(status.reviewDate) }}</span>
              <span v-if="status.graceUntil">{{ $t("LOYALTY.TIERS.FIELDS.GRACE_UNTIL") }}: {{ date(status.graceUntil) }}</span>
              <span>{{ $t("LOYALTY.TIERS.FIELDS.MULTIPLIER") }}: ×{{ status.pointsMultiplier }}</span>
            </div>
          </div>
        </VcCard>

        <VcCard
          v-if="status?.nextTier"
          :header="$t('LOYALTY.TIERS.NEXT_TIER', { name: status.nextTier.name })"
        >
          <div class="tw-p-4 tw-space-y-3">
            <ProgressRow
              v-for="p in status.nextTierProgress ?? []"
              :key="p.metric"
              :progress="p"
            />
          </div>
        </VcCard>

        <VcCard
          v-if="status?.retentionProgress?.length"
          :header="$t('LOYALTY.TIERS.RETENTION')"
        >
          <div class="tw-p-4 tw-space-y-3">
            <ProgressRow
              v-for="p in status.retentionProgress"
              :key="p.metric"
              :progress="p"
            />
          </div>
        </VcCard>

        <VcCard :header="$t('LOYALTY.TIERS.HISTORY')">
          <VcDataTable
            :items="history"
            :total-count="history.length"
            state-key="LOYALTY_TIER_HISTORY"
            :empty-state="{ icon: 'lucide-history', title: $t('LOYALTY.TIERS.HISTORY_EMPTY') }"
          >
            <VcColumn
              id="createdDate"
              :title="$t('LOYALTY.LOG.CREATED')"
              type="datetime"
              always-visible
            />
            <VcColumn
              id="changeType"
              :title="$t('LOYALTY.TIERS.FIELDS.CHANGE')"
              always-visible
            >
              <template #body="{ data }">
                <VcStatus :variant="changeTypeVariant(data.changeType)">{{ $t(changeTypeKey(data.changeType)) }}</VcStatus>
              </template>
            </VcColumn>
            <VcColumn
              id="toTierId"
              :title="$t('LOYALTY.TIERS.FIELDS.TIER')"
            >
              <template #body="{ data }">{{ tierName(data.fromTierId) }} → {{ tierName(data.toTierId) }}</template>
            </VcColumn>
            <VcColumn
              id="reason"
              :title="$t('LOYALTY.TIERS.FIELDS.REASON')"
            />
            <VcColumn
              id="createdBy"
              :title="$t('LOYALTY.TIERS.FIELDS.BY')"
            />
          </VcDataTable>
        </VcCard>
      </div>
    </VcContainer>
  </VcBlade>
</template>

<script setup lang="ts">
import { useAsync, useBlade, type IBladeToolbar } from "@vc-shell/framework";
import { VcBlade, VcCard, VcColumn, VcContainer, VcDataTable, VcStatus } from "@vc-shell/framework/ui";
import { computed, onMounted, ref } from "vue";
import { useI18n } from "vue-i18n";
import ProgressRow from "../components/TierProgressRow.vue";
import { changeTypeKey, changeTypeVariant, tiersApi, type TierHistory, type TierStatus } from "../tiers-api";

defineBlade({ url: "/loyalty-tier-holder", name: "LoyaltyTierHolder", permissions: ["loyalty:read"] });

type HolderOptions = { storeId: string; holderType: string; holderId: string; holderName?: string };
const { t, d } = useI18n({ useScope: "global" });
const { options, openBlade, callParent, exposeToChildren } = useBlade<HolderOptions>();

const status = ref<TierStatus>();
const history = ref<TierHistory[]>([]);

const date = (value?: string) => (value ? d(new Date(value)) : "—");
const tierName = (id?: string) => (id ? (status.value?.tiers?.find((x) => x.id === id)?.name ?? id) : "—");

const { loading, action: load } = useAsync(async () => {
  const o = options.value!;
  const [s, h] = await Promise.all([
    tiersApi.status(o.storeId, o.holderType, o.holderId),
    tiersApi.searchHistory({ storeId: o.storeId, holderType: o.holderType, holderId: o.holderId, take: 50 }),
  ]);
  status.value = s;
  history.value = h.results ?? [];
});

onMounted(load);

const holder = () => ({ ...options.value!, currentTierId: status.value?.currentTier?.id });

const bladeToolbar = ref<IBladeToolbar[]>([
  { id: "refresh", title: t("LOYALTY.ACTIONS.REFRESH"), icon: "lucide-refresh-cw", clickHandler: () => load() },
  {
    id: "assign",
    title: t("LOYALTY.TIERS.ASSIGN"),
    icon: "lucide-medal",
    permissions: ["loyalty:update"],
    clickHandler: () => openBlade({ name: "LoyaltyTierAssign", options: { ...holder(), mode: "assign" } }),
  },
  {
    id: "lock",
    title: computed(() => t(status.value?.isLocked ? "LOYALTY.TIERS.UNLOCK" : "LOYALTY.TIERS.LOCK")),
    icon: () => (status.value?.isLocked ? "lucide-lock-open" : "lucide-lock"),
    permissions: ["loyalty:update"],
    disabled: computed(() => !status.value?.currentTier),
    clickHandler: () => openBlade({ name: "LoyaltyTierAssign", options: { ...holder(), mode: status.value?.isLocked ? "unlock" : "lock" } }),
  },
]);

exposeToChildren({
  reload: async () => {
    await load();
    callParent("reload");
  },
});
</script>
