import type { RouteRecordRaw } from 'vue-router'
import { defineAuthRoute } from '@shared/router/create-auth-router'
import { ROUTE_META_KEY } from '@shared/constants/routes'
import { ROUTES, ROUTE_NAMES } from '@/constants/routes'
import { RESOURCE_KEYS } from '@/constants/resource-keys'
import HomeView from '@/views/home/HomeView.vue'
import EmployeesView from '@/views/employees/EmployeesView.vue'
import SecretsView from '@/views/secrets/SecretsView.vue'
import CredentialAccessSettingsView from '@/views/settings/CredentialAccessSettingsView.vue'
import AuditView from '@/views/audit/AuditView.vue'

function withTitle(route: RouteRecordRaw, titleKey: string): RouteRecordRaw {
  return { ...route, meta: { ...route.meta, [ROUTE_META_KEY.TITLE]: titleKey } }
}

export const routes = [
  withTitle(
    defineAuthRoute({
      path: ROUTES.HOME,
      name: ROUTE_NAMES.HOME,
      component: HomeView,
    }),
    RESOURCE_KEYS.NAV_HOME,
  ),
  withTitle(
    defineAuthRoute({
      path: ROUTES.EMPLOYEES,
      name: ROUTE_NAMES.EMPLOYEES,
      component: EmployeesView,
    }),
    RESOURCE_KEYS.EMPLOYEES_TITLE,
  ),
  withTitle(
    defineAuthRoute({
      path: ROUTES.SECRETS,
      name: ROUTE_NAMES.SECRETS,
      component: SecretsView,
    }),
    RESOURCE_KEYS.SECRETS_TITLE,
  ),
  withTitle(
    defineAuthRoute({
      path: ROUTES.SETTINGS,
      name: ROUTE_NAMES.SETTINGS,
      component: CredentialAccessSettingsView,
    }),
    RESOURCE_KEYS.SETTINGS_TITLE,
  ),
  withTitle(
    defineAuthRoute({
      path: ROUTES.AUDIT,
      name: ROUTE_NAMES.AUDIT,
      component: AuditView,
    }),
    RESOURCE_KEYS.AUDIT_TITLE,
  ),
]
