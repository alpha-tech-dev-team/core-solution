<script setup lang="ts">
import { useTranslations } from '@shared/i18n/create-i18n'
import AppHeader from '@/components/AppHeader.vue'
import { NAV_SECTIONS } from '@/constants/navigation'
import { RESOURCE_KEYS } from '@/constants/resource-keys'

const { tr } = useTranslations()
</script>

<template>
  <div class="page">
    <AppHeader :title="tr(RESOURCE_KEYS.NAV_HOME)" />

    <main class="page__body">
      <div class="home-view__sections">
        <RouterLink
          v-for="section in NAV_SECTIONS"
          :key="section.name"
          class="card card--padded home-view__section"
          :to="{ name: section.name }"
        >
          <h2 class="home-view__section-title">{{ tr(section.title) }}</h2>
          <p class="text-muted text-sm">{{ tr(section.hint) }}</p>
        </RouterLink>
      </div>
    </main>
  </div>
</template>

<style scoped src="./home-view.css"></style>
