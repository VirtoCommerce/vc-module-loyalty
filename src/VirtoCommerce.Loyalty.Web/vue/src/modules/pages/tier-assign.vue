<template>
  <!-- Assign a tier by hand, or lock / unlock a holder's tier, with a reason kept in the history -->
  <VcBlade
    :title="title"
    :toolbar-items="bladeToolbar"
    :loading="loading"
    width="40%"
  >
    <VcContainer>
      <VcForm class="ly-form tw-space-y-4">
        <VcBanner
          v-if="serverError"
          variant="danger"
          icon="lucide-circle-alert"
          >{{ serverError }}</VcBanner
        >
        <VcSelect
          v-if="!options?.holderId"
          v-model="holderId"
          :label="$t(holderType === 'Organization' ? 'LOYALTY.TIERS.FIELDS.ORGANIZATION' : 'LOYALTY.TIERS.FIELDS.CUSTOMER')"
          :options="searchHolders"
          option-value="id"
          option-label="name"
          searchable
          required
        />
        <VcSelect
          v-if="mode === 'assign'"
          v-model="tierId"
          :label="$t('LOYALTY.TIERS.FIELDS.TIER')"
          :options="tierOptions"
          option-value="id"
          option-label="name"
          required
        />
        <VcTextarea
          v-model="reason"
          :label="$t('LOYALTY.TIERS.FIELDS.REASON')"
          :placeholder="$t('LOYALTY.TIERS.REASON_PLACEHOLDER')"
          :required="mode === 'lock'"
          maxlength="1024"
        />
        <VcSwitch
          v-if="mode === 'assign'"
          v-model="lock"
          :label="$t('LOYALTY.TIERS.LOCK_AFTER_ASSIGN')"
        />
      </VcForm>
    </VcContainer>
  </VcBlade>
</template>

<script setup lang="ts">
import { useAsync, useBlade, type IBladeToolbar } from "@vc-shell/framework";
import { VcBanner, VcBlade, VcContainer, VcForm, VcSelect, VcSwitch, VcTextarea } from "@vc-shell/framework/ui";
import { computed, onMounted, ref } from "vue";
import { useI18n } from "vue-i18n";
import { http } from "../api";
import { TierApiError, searchMembers, tiersApi, type LoyaltyTier } from "../tiers-api";

defineBlade({ url: "/loyalty-tier-assign", name: "LoyaltyTierAssign", permissions: ["loyalty:update"] });

type AssignOptions = { storeId: string; holderType?: string; holderId?: string; currentTierId?: string; mode: "assign" | "lock" | "unlock" };
const { t } = useI18n({ useScope: "global" });
const { options, callParent, closeSelf } = useBlade<AssignOptions>();

const mode = computed(() => options.value?.mode ?? "assign");
const holderType = ref(options.value?.holderType ?? "Organization");
const holderId = ref<string | undefined>(options.value?.holderId);
const tierId = ref<string | undefined>(options.value?.currentTierId);
const reason = ref("");
const lock = ref(false);
const tiers = ref<LoyaltyTier[]>([]);
const serverError = ref("");

const TITLES = { assign: "LOYALTY.TIERS.ASSIGN", lock: "LOYALTY.TIERS.LOCK", unlock: "LOYALTY.TIERS.UNLOCK" } as const;
const title = computed(() => t(TITLES[mode.value]));
const tierOptions = computed(() => tiers.value.filter((x) => x.isActive).map((x) => ({ id: x.id!, name: `${x.level}. ${x.name}` })));

// the holder follows the store's balance mode: organizations, or customers (by their user's contact)
const searchHolders = (keyword?: string, skip = 0, ids?: string[]) =>
  searchMembers(holderType.value === "Organization" ? "Organization" : "Contact", keyword, skip, ids);

const { loading: initLoading, action: init } = useAsync(async () => {
  const storeId = options.value!.storeId;
  tiers.value = (await tiersApi.search({ storeId, take: 100 })).results ?? [];
  if (!options.value?.holderType) {
    const store = await http<{ settings?: { name?: string; value?: unknown }[] }>(`/api/stores/${encodeURIComponent(storeId)}`);
    const balanceMode = store?.settings?.find((x) => x.name === "Loyalty.LoyaltyBalanceCalculationMode")?.value;
    holderType.value = balanceMode === "Customer" ? "Customer" : "Organization";
  }
});

const { loading: saveLoading, action: submit } = useAsync<void, boolean>(async () => {
  serverError.value = "";
  const o = options.value!;
  try {
    if (mode.value === "assign") {
      await tiersApi.assign({ storeId: o.storeId, holderType: holderType.value, holderId: holderId.value!, tierId: tierId.value!, reason: reason.value || undefined, lock: lock.value });
    } else {
      await tiersApi.setLock({ storeId: o.storeId, holderType: holderType.value, holderId: holderId.value!, isLocked: mode.value === "lock", reason: reason.value || undefined });
    }
  } catch (e) {
    if (!(e instanceof TierApiError)) throw e;
    serverError.value = e.message;
    return false;
  }
  return true;
});
const loading = computed(() => initLoading.value || saveLoading.value);

const canSubmit = computed(() => {
  if (!holderId.value) return false;
  if (mode.value === "assign") return !!tierId.value;
  if (mode.value === "lock") return !!reason.value.trim();
  return true;
});

const bladeToolbar = ref<IBladeToolbar[]>([
  {
    id: "apply",
    title: t("LOYALTY.ACTIONS.APPLY"),
    icon: "lucide-check",
    disabled: computed(() => !canSubmit.value),
    clickHandler: async () => {
      if (!(await submit())) return;
      callParent("reload");
      await closeSelf();
    },
  },
]);

onMounted(init);
</script>
