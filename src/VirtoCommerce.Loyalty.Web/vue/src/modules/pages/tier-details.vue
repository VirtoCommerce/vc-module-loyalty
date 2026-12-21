<template>
  <VcBlade
    :title="title"
    :toolbar-items="bladeToolbar"
    :loading="loading"
    width="70%"
  >
    <VcContainer>
      <VcForm class="ly-form tw-space-y-4">
        <VcBanner
          v-if="serverError"
          variant="danger"
          icon="lucide-circle-alert"
          >{{ serverError }}</VcBanner
        >
        <VcRow class="tw-gap-4">
          <VcCol>
            <VcInput
              v-model="item.name"
              :label="$t('LOYALTY.FIELDS.NAME')"
              :placeholder="$t('LOYALTY.TIERS.NAME_PLACEHOLDER')"
              required
              :error-message="requiredError(item.name)"
              :disabled="readonly"
            />
          </VcCol>
          <VcCol>
            <VcInput
              v-model="item.code"
              :label="$t('LOYALTY.TIERS.FIELDS.CODE')"
              :placeholder="$t('LOYALTY.TIERS.CODE_PLACEHOLDER')"
              required
              :error-message="requiredError(item.code)"
              :disabled="readonly"
            />
          </VcCol>
          <VcCol>
            <VcSelect
              v-model="item.storeId"
              :label="$t('LOYALTY.FIELDS.STORE')"
              :placeholder="$t('LOYALTY.FIELDS.STORE_PLACEHOLDER')"
              :options="searchStores"
              option-value="id"
              option-label="name"
              searchable
              required
              :error-message="requiredError(item.storeId)"
              :disabled="readonly || !isNew"
            />
          </VcCol>
        </VcRow>
        <VcRow class="tw-gap-4">
          <VcCol>
            <VcInput
              :model-value="item.level ?? 1"
              type="number"
              :label="$t('LOYALTY.TIERS.FIELDS.LEVEL')"
              :hint="$t('LOYALTY.TIERS.LEVEL_HINT')"
              required
              :disabled="readonly"
              @update:model-value="(v) => (item.level = Number(v) || 1)"
            />
          </VcCol>
          <VcCol>
            <VcInput
              :model-value="item.pointsMultiplier ?? 1"
              type="number"
              :label="$t('LOYALTY.TIERS.FIELDS.MULTIPLIER')"
              :hint="$t('LOYALTY.TIERS.MULTIPLIER_HINT')"
              :disabled="readonly"
              @update:model-value="(v) => (item.pointsMultiplier = Number(v) || 1)"
            />
          </VcCol>
          <VcCol>
            <VcInput
              v-model="item.color"
              :label="$t('LOYALTY.TIERS.FIELDS.COLOR')"
              placeholder="#C9A227"
              :disabled="readonly"
            >
              <template #prepend-inner>
                <span
                  class="ly-tier-dot"
                  :style="{ background: item.color || 'var(--neutrals-300)' }"
                />
              </template>
            </VcInput>
          </VcCol>
        </VcRow>
        <VcRow class="tw-gap-4">
          <VcCol>
            <VcInput
              v-model="item.memberGroup"
              :label="$t('LOYALTY.TIERS.FIELDS.MEMBER_GROUP')"
              :placeholder="defaultGroup"
              :hint="$t('LOYALTY.TIERS.MEMBER_GROUP_HINT')"
              :disabled="readonly"
            />
          </VcCol>
          <VcCol>
            <VcInput
              v-model="item.iconUrl"
              :label="$t('LOYALTY.TIERS.FIELDS.ICON_URL')"
              :disabled="readonly"
            />
          </VcCol>
        </VcRow>
        <VcRow class="tw-gap-8">
          <VcSwitch
            v-model="item.isActive"
            :label="$t('LOYALTY.STATUS.ACTIVE')"
            :disabled="readonly"
          />
          <VcSwitch
            v-model="item.isManualOnly"
            :label="$t('LOYALTY.TIERS.FIELDS.MANUAL_ONLY')"
            :disabled="readonly"
          />
        </VcRow>

        <LocalizedFields
          :fields="[
            { field: 'localizedName', label: $t('LOYALTY.FIELDS.LOCALIZED_NAME'), placeholder: $t('LOYALTY.TIERS.NAME_PLACEHOLDER') },
            { field: 'description', label: $t('LOYALTY.FIELDS.LOCALIZED_DESCRIPTION'), multiline: true },
          ]"
          :item="item"
          :disabled="readonly"
        />

        <VcCard
          v-if="item.entryRules && !item.isManualOnly"
          :header="$t('LOYALTY.TIERS.ENTRY_RULES')"
        >
          <div class="tw-p-4">
            <TierRulesEditor
              :rule-set="item.entryRules"
              :disabled="readonly"
              :empty-hint="$t('LOYALTY.TIERS.ENTRY_EMPTY')"
            />
          </div>
        </VcCard>
        <VcCard
          v-if="item.retentionRules && !item.isManualOnly"
          :header="$t('LOYALTY.TIERS.RETENTION_RULES')"
        >
          <div class="tw-p-4">
            <TierRulesEditor
              :rule-set="item.retentionRules"
              :disabled="readonly"
              :empty-hint="$t('LOYALTY.TIERS.RETENTION_EMPTY')"
            />
          </div>
        </VcCard>
        <VcBanner
          v-if="item.isManualOnly"
          variant="info"
          icon="lucide-info"
          >{{ $t("LOYALTY.TIERS.MANUAL_ONLY_HINT") }}</VcBanner
        >
      </VcForm>
    </VcContainer>
  </VcBlade>
</template>

<script setup lang="ts">
import { defineBladeContext, useAsync, useBlade, useBladeForm, useBladeWidgets, useLoading, usePermissions, type IBladeToolbar } from "@vc-shell/framework";
import { VcBanner, VcBlade, VcCard, VcCol, VcContainer, VcForm, VcInput, VcRow, VcSelect, VcSwitch } from "@vc-shell/framework/ui";
import { computed, onMounted, ref } from "vue";
import { useI18n } from "vue-i18n";
import { searchStores } from "../api";
import LocalizedFields from "../components/LocalizedFields.vue";
import TierRulesEditor from "../components/TierRulesEditor.vue";
import { TierApiError, tiersApi, type LoyaltyTier } from "../tiers-api";

defineBlade({ url: "/loyalty-tier", name: "LoyaltyTierDetails", permissions: ["loyalty:access"] });

// param: the tier id; options.storeId: the store a new tier starts in
const { t } = useI18n({ useScope: "global" });
const { param, options, expanded, openBlade, callParent, closeChildren, replaceWith } = useBlade<{ storeId?: string }>();
const { hasAccess } = usePermissions();

const item = ref<LoyaltyTier>({});
const id = ref<string | undefined>(param.value);
const isNew = computed(() => !id.value);
const readonly = computed(() => !hasAccess(isNew.value ? "loyalty:create" : "loyalty:update"));
const serverError = ref("");

function normalize(tier: LoyaltyTier): LoyaltyTier {
  // complete rule sets up front, so the form's baseline already holds what the editors would add
  for (const key of ["entryRules", "retentionRules"] as const) {
    const set = (tier[key] ??= {});
    set.operator ??= "All";
    set.period ??= { type: "RollingMonths", months: 12 };
    set.rules ??= [];
  }
  tier.isActive ??= true;
  tier.pointsMultiplier ??= 1;
  tier.level ||= 1;
  return tier;
}

const { loading: itemLoading, action: load } = useAsync(async () => {
  item.value = normalize(id.value ? await tiersApi.get(id.value) : await tiersApi.getNew(options.value?.storeId));
});

const { loading: saveLoading, action: persist } = useAsync<void, boolean>(async () => {
  serverError.value = "";
  try {
    if (id.value) await tiersApi.update(item.value);
    else id.value = (await tiersApi.create(item.value)).id;
  } catch (e) {
    if (!(e instanceof TierApiError)) throw e;
    serverError.value = e.message;
    return false;
  }
  item.value = normalize(await tiersApi.get(id.value!));
  return true;
});
const loading = useLoading(itemLoading, saveLoading);

const form = useBladeForm({
  data: item,
  canSaveOverride: computed(() => !!item.value.name?.trim() && !!item.value.code?.trim() && !!item.value.storeId),
  closeConfirmMessage: computed(() => t("LOYALTY.TIERS.CLOSE_CONFIRM")),
});
const requiredError = (value?: string) => (form.isReady.value && !value?.trim() ? t("LOYALTY.VALIDATION.REQUIRED") : undefined);

const title = computed(() => item.value.name || t(isNew.value ? "LOYALTY.TIERS.NEW_TITLE" : "LOYALTY.TIERS.TITLE"));
const defaultGroup = computed(() => `Loyalty-${item.value.code || "<code>"}`);

async function save() {
  const created = isNew.value;
  if (!(await persist())) return;
  form.setBaseline();
  callParent("reload");
  if (created) {
    await closeChildren(async () => {
      if (expanded.value) await replaceWith({ name: "LoyaltyTierDetails", param: id.value });
    });
  }
}

const bladeToolbar = ref<IBladeToolbar[]>([
  {
    id: "save",
    title: computed(() => t(isNew.value ? "LOYALTY.ACTIONS.CREATE" : "LOYALTY.ACTIONS.SAVE")),
    icon: "lucide-save",
    disabled: computed(() => !form.canSave.value || readonly.value),
    clickHandler: save,
  },
  {
    id: "reset",
    title: t("LOYALTY.ACTIONS.RESET"),
    icon: "lucide-undo-2",
    isVisible: computed(() => !isNew.value),
    disabled: computed(() => !form.isModified.value),
    clickHandler: () => {
      serverError.value = "";
      return form.revert();
    },
  },
]);

// the holders of this tier
useBladeWidgets([
  {
    id: "LoyaltyTierMembers",
    icon: "lucide-users",
    title: "LOYALTY.WIDGETS.TIER_MEMBERS",
    isVisible: computed(() => !isNew.value),
    onClick: () => openBlade({ name: "LoyaltyTierAssignments", options: { storeId: item.value.storeId, tierId: id.value } }),
  },
]);

defineBladeContext({ item });

onMounted(async () => {
  await load();
  form.setBaseline();
});
</script>
