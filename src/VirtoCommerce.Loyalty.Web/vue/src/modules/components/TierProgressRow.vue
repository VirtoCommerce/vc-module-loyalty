<template>
  <div class="tw-space-y-1">
    <div class="tw-flex tw-justify-between tw-text-sm">
      <span>{{ $t(metricKey(progress.metric)) }}</span>
      <span :class="progress.isMet ? 'tw-text-[color:var(--success-500)]' : ''"
        >{{ n(progress.current ?? 0) }} / {{ n(progress.target ?? 0) }}</span
      >
    </div>
    <div class="ly-progress">
      <div
        class="ly-progress__bar"
        :class="{ 'ly-progress__bar--met': progress.isMet }"
        :style="{ width: `${progress.percent ?? 0}%` }"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { metricKey, type TierRuleProgress } from "../tiers-api";

defineProps<{ progress: TierRuleProgress }>();

const n = (value: number) => value.toLocaleString(undefined, { maximumFractionDigits: 2 });
</script>
