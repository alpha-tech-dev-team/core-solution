<script setup lang="ts">
import LogoutButton from '@shared/components/LogoutButton.vue'
import { useTranslations } from '@shared/i18n/create-i18n'
import { NAV_SECTIONS } from '@/constants/navigation'
import { RESOURCE_KEYS } from '@/constants/resource-keys'
import { ROUTE_NAMES } from '@/constants/routes'

defineProps<{
  title: string
}>()

const { tr } = useTranslations()
</script>

<template>
  <header class="page__header">
    <div class="app-header__brand">
      <RouterLink class="app-header__brand-link" :to="{ name: ROUTE_NAMES.HOME }">
        {{ tr(RESOURCE_KEYS.APP_TITLE) }}
      </RouterLink>
      <span class="app-header__divider" aria-hidden="true"></span>
      <h1 class="app-header__title">{{ title }}</h1>
    </div>

    <nav class="page__nav" :aria-label="tr(RESOURCE_KEYS.NAV_MAIN)">
      <RouterLink
        v-for="section in NAV_SECTIONS"
        :key="section.name"
        class="btn btn--ghost btn--sm app-header__link"
        active-class="app-header__link--active"
        :to="{ name: section.name }"
      >
        {{ tr(section.title) }}
      </RouterLink>
      <LogoutButton />
    </nav>
  </header>
</template>

<style scoped src="./app-header.css"></style>
