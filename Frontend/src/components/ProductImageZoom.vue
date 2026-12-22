
<script setup lang="ts">
import { computed, ref } from 'vue'

const props = defineProps<{
  imageUrl: string
  alt?: string
}>()

const emit = defineEmits<{
  (event: 'image-error'): void
}>()

const isZoomed = ref(false)
const zoomPosition = ref({ x: 50, y: 50 })

const lensStyle = computed(() => ({
  left: `${zoomPosition.value.x}%`,
  top: `${zoomPosition.value.y}%`,
}))

const zoomWindowStyle = computed(() => ({
  backgroundImage: `url("${props.imageUrl}")`,
  backgroundPosition: `${zoomPosition.value.x}% ${zoomPosition.value.y}%`,
}))

function handleMouseMove(event: MouseEvent) {
  const bounds = (event.currentTarget as HTMLElement).getBoundingClientRect()

  const x = ((event.clientX - bounds.left) / bounds.width) * 100
  const y = ((event.clientY - bounds.top) / bounds.height) * 100

  zoomPosition.value = {
    x: Math.max(0, Math.min(100, x)),
    y: Math.max(0, Math.min(100, y)),
  }
}
</script>

<template>
  <div class="product-zoom-container">
    <!-- Original Product Image -->
    <div
      class="product-zoom-image"
      @mouseenter="isZoomed = true"
      @mouseleave="isZoomed = false"
      @mousemove="handleMouseMove"
    >
      <img 
        :src="imageUrl" 
        :alt="alt || 'Product image'"
        @error="emit('image-error')" />

      <!-- Magnification Lens -->
      <div
        v-if="isZoomed"
        class="product-zoom-lens"
        :style="lensStyle"
      />
    </div>

    <!-- Enlarged Image Window -->
    <div
      v-if="isZoomed"
      class="product-zoom-window"
      :style="zoomWindowStyle"
    />
  </div>
</template>

<style scoped>
.product-zoom-container {
  position: relative;
  width: 100%;
}

.product-zoom-image {
  position: relative;
  width: 100%;
  aspect-ratio: 1 / 1;
  overflow: hidden;
  cursor: crosshair;
}

.product-zoom-image img {
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.product-zoom-lens {
  position: absolute;
  width: 25%;
  height: 25%;
  transform: translate(-50%, -50%);
  background: rgb(255 255 255 / 35%);
  border: 1px solid rgb(0 0 0 / 35%);
  pointer-events: none;
}

.product-zoom-window {
  position: absolute;
  z-index: 20;
  inset: 0;
  width: 100%;
  height: 100%;
  border: 1px solid #d6d3d1;
  background-color: white;
  background-size: 200% 200%;
  background-repeat: no-repeat;
  pointer-events: none;
}

@media (max-width: 768px) {
  .product-zoom-window {
    display: none;
  }

  .product-zoom-image {
    cursor: default;
  }
}
</style>
