<template>
  <!-- A tier's entry or retention rules: metric >= value, joined by All/Any, measured over a period -->
  <div class="tw-space-y-3">
    <VcRow class="tw-gap-4">
      <VcCol>
        <VcSelect
          :model-value="ruleSet.operator ?? 'All'"
          :label="$t('LOYALTY.TIERS.RULES.OPERATOR')"
          :options="operatorOptions"
          option-value="id"
          option-label="name"
          :clearable="false"
          :disabled="disabled"
          @update:model-value="(v) => (props.ruleSet.operator = v as string)"
        />
      </VcCol>
      <VcCol>
        <VcSelect
          :model-value="period.type ?? 'RollingMonths'"
          :label="$t('LOYALTY.TIERS.RULES.PERIOD')"
          :options="periodOptions"
          option-value="id"
          option-label="name"
          :clearable="false"
          :disabled="disabled"
          @update:model-value="(v) => (period.type = v as string)"
        />
      </VcCol>
      <VcCol>
        <VcInput
          v-if="(period.type ?? 'RollingMonths') === 'RollingMonths'"
          :model-value="period.months ?? 12"
          type="number"
          :label="$t('LOYALTY.TIERS.RULES.MONTHS')"
          :disabled="disabled"
          @update:model-value="(v) => (period.months = Number(v) || 1)"
        />
      </VcCol>
    </VcRow>

    <VcHint v-if="!rules.length">{{ emptyHint }}</VcHint>

    <VcRow
      v-for="(rule, i) in rules"
      :key="i"
      class="tw-gap-4 tw-items-end"
    >
      <VcCol>
        <VcSelect
          :model-value="rule.metric"
          :label="$t('LOYALTY.TIERS.RULES.METRIC')"
          :options="metricOptions"
          option-value="id"
          option-label="name"
          :clearable="false"
          :disabled="disabled"
          @update:model-value="(v) => (rule.metric = v as string)"
        />
      </VcCol>
      <VcCol>
        <VcInput
          :model-value="rule.value ?? 0"
          type="number"
          :label="$t('LOYALTY.TIERS.RULES.AT_LEAST')"
          :disabled="disabled"
          @update:model-value="(v) => (rule.value = Number(v) || 0)"
        />
      </VcCol>
      <VcCol class="tw-flex-none tw-pb-1">
        <VcButton
          icon="lucide-trash-2"
          variant="danger"
          size="sm"
          text
          :disabled="disabled"
          :aria-label="$t('LOYALTY.ACTIONS.DELETE')"
          @click="rules.splice(i, 1)"
        />
      </VcCol>
    </VcRow>

    <VcButton
      icon="lucide-plus"
      size="sm"
      variant="secondary"
      :disabled="disabled"
      @click="rules.push({ metric: 'OrderTotal', value: 0 })"
      >{{ $t("LOYALTY.TIERS.RULES.ADD") }}</VcButton
    >
  </div>
</template>

<script setup lang="ts">
import { VcButton, VcCol, VcHint, VcInput, VcRow, VcSelect } from "@vc-shell/framework/ui";
import { computed } from "vue";
import { useI18n } from "vue-i18n";
import { METRICS, OPERATORS, PERIOD_TYPES, metricKey, type TierRuleSet } from "../tiers-api";

const props = defineProps<{ ruleSet: TierRuleSet; disabled?: boolean; emptyHint: string }>();
const { t } = useI18n({ useScope: "global" });

// the rule set is edited in place (it belongs to the blade's form data). Always through props: the blade
// replaces its tier object after a save, and a copy captured at setup would then be edited unseen.
const ruleSet = computed(() => props.ruleSet);
const period = computed(() => (props.ruleSet.period ??= { type: "RollingMonths", months: 12 }));
const rules = computed(() => (props.ruleSet.rules ??= []));

const operatorOptions = computed(() => OPERATORS.map((x) => ({ id: x, name: t(`LOYALTY.TIERS.RULES.OPERATORS.${x.toUpperCase()}`) })));
const periodOptions = computed(() => PERIOD_TYPES.map((x) => ({ id: x, name: t(`LOYALTY.TIERS.RULES.PERIODS.${x.toUpperCase()}`) })));
const metricOptions = computed(() => METRICS.map((x) => ({ id: x, name: t(metricKey(x)) })));
</script>
