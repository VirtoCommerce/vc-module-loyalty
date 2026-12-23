<template>
  <!-- A tier evaluation run of one store: what changed, or, in a dry run, what would change -->
  <VcBlade
    :title="$t(dryRun ? 'LOYALTY.TIERS.EVALUATION.DRY_RUN_TITLE' : 'LOYALTY.TIERS.EVALUATION.TITLE')"
    :toolbar-items="bladeToolbar"
    :loading="loading"
    width="60%"
  >
    <VcContainer>
      <div class="tw-space-y-4">
        <VcBanner
          :variant="dryRun ? 'info' : 'success'"
          :icon="dryRun ? 'lucide-flask-conical' : 'lucide-circle-check'"
          >{{ summary }}</VcBanner
        >
        <VcDataTable
          :items="changes"
          :total-count="changes.length"
          state-key="LOYALTY_TIER_EVALUATION"
          :empty-state="{ icon: 'lucide-medal', title: $t('LOYALTY.TIERS.EVALUATION.EMPTY') }"
        >
          <VcColumn
            id="holder"
            :title="$t('LOYALTY.TIERS.FIELDS.HOLDER')"
            always-visible
          >
            <template #body="{ data }">{{ names[data.holder?.holderId ?? ""] ?? data.holder?.holderId }}</template>
          </VcColumn>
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
            id="tiers"
            :title="$t('LOYALTY.TIERS.FIELDS.TIER')"
          >
            <template #body="{ data }">{{ data.fromTierCode ?? "—" }} → {{ data.toTierCode ?? "—" }}</template>
          </VcColumn>
          <VcColumn
            id="metrics"
            :title="$t('LOYALTY.TIERS.FIELDS.METRICS')"
          >
            <template #body="{ data }">
              <span v-if="data.metrics"
                >{{ $t("LOYALTY.TIERS.METRICS.ORDERTOTAL") }} {{ n(data.metrics.orderTotal) }} · {{ $t("LOYALTY.TIERS.METRICS.ORDERCOUNT") }}
                {{ data.metrics.orderCount }}</span
              >
            </template>
          </VcColumn>
          <VcColumn
            id="reason"
            :title="$t('LOYALTY.TIERS.FIELDS.REASON')"
          />
        </VcDataTable>
      </div>
    </VcContainer>
  </VcBlade>
</template>

<script setup lang="ts">
import { useAsync, useBlade, usePopup, type IBladeToolbar } from "@vc-shell/framework";
import { VcBanner, VcBlade, VcColumn, VcContainer, VcDataTable, VcStatus } from "@vc-shell/framework/ui";
import { computed, onMounted, ref } from "vue";
import { useI18n } from "vue-i18n";
import { changeTypeKey, changeTypeVariant, searchMembers, tiersApi, type TierChange } from "../tiers-api";

defineBlade({ url: "/loyalty-tier-evaluation", name: "LoyaltyTierEvaluation", permissions: ["loyalty:update"] });

const { t } = useI18n({ useScope: "global" });
const { options, callParent } = useBlade<{ storeId: string; dryRun: boolean }>();
const { showConfirmation } = usePopup();

const dryRun = ref(options.value?.dryRun ?? true);
const all = ref<TierChange[]>([]);
const names = ref<Record<string, string>>({});
// the rows worth reading: changes, then holders skipped because they are locked or manual-only
const changes = computed(() => all.value.filter((x) => x.changeType || x.isSkipped));

const n = (value?: number) => (value ?? 0).toLocaleString(undefined, { maximumFractionDigits: 2 });

const summary = computed(() => {
  const changed = all.value.filter((x) => x.changeType).length;
  return t(dryRun.value ? "LOYALTY.TIERS.EVALUATION.DRY_RUN_SUMMARY" : "LOYALTY.TIERS.EVALUATION.SUMMARY", { total: all.value.length, changed });
});

const { loading, action: run } = useAsync<boolean>(async (isDryRun) => {
  dryRun.value = !!isDryRun;
  all.value = await tiersApi.evaluate({ storeId: options.value!.storeId, dryRun: dryRun.value });

  // holder names: organizations first, then contacts (by user id the names stay ids)
  const ids = [...new Set(all.value.map((x) => x.holder?.holderId).filter((x): x is string => !!x))];
  if (ids.length) {
    const orgs = await searchMembers("Organization", undefined, 0, ids);
    names.value = Object.fromEntries(orgs.results.map((x) => [x.id, x.name]));
  }
  if (!dryRun.value) callParent("reload");
});

onMounted(() => run(options.value?.dryRun ?? true));

const bladeToolbar = ref<IBladeToolbar[]>([
  {
    id: "rerun",
    title: t("LOYALTY.TIERS.EVALUATION.DRY_RUN"),
    icon: "lucide-flask-conical",
    clickHandler: () => run(true),
  },
  {
    id: "apply",
    title: t("LOYALTY.TIERS.EVALUATION.RUN"),
    icon: "lucide-play",
    permissions: ["loyalty:update"],
    clickHandler: async () => {
      if (!(await showConfirmation(t("LOYALTY.TIERS.EVALUATION.RUN_CONFIRM")))) return;
      await run(false);
    },
  },
]);
</script>
