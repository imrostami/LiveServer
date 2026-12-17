<script setup lang="ts">
import { computed } from 'vue'

const props = withDefaults(defineProps<{
  values: number[]
  color: string
  height?: number
  floor?: number
}>(), {
  height: 44,
  floor: 0
})

const width = 120
const gradientId = 'spark-' + Math.random().toString(36).slice(2, 10)

const points = computed(() => {
  const values = props.values
  if (values.length === 0) {
    return ''
  }
  const data = values.length === 1 ? [values[0], values[0]] : values
  const dataMax = Math.max(...data, props.floor, 0.0001)
  const stepX = width / (data.length - 1)
  return data
    .map((value, index) => {
      const x = index * stepX
      const y =
        props.height -
        (Math.max(0, Math.min(value, dataMax)) / dataMax) * (props.height - 6) -
        3
      return x.toFixed(2) + ',' + y.toFixed(2)
    })
    .join(' ')
})

const areaPoints = computed(() => {
  if (!points.value) {
    return ''
  }
  return '0,' + props.height + ' ' + points.value + ' ' + width + ',' + props.height
})
</script>

<template>
  <svg
    :viewBox="`0 0 ${width} ${height}`"
    preserveAspectRatio="none"
    class="h-11 w-full"
    aria-hidden="true">
    <defs>
      <linearGradient :id="gradientId" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0%" :stop-color="color" stop-opacity="0.35" />
        <stop offset="100%" :stop-color="color" stop-opacity="0" />
      </linearGradient>
    </defs>
    <polygon v-if="areaPoints" :points="areaPoints" :fill="`url(#${gradientId})`" />
    <polyline
      v-if="points"
      :points="points"
      fill="none"
      :stroke="color"
      stroke-width="2"
      stroke-linejoin="round"
      stroke-linecap="round"
      vector-effect="non-scaling-stroke" />
  </svg>
</template>
