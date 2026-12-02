import { RESOURCE_KEYS } from './resource-keys'
import { ROUTE_NAMES } from './routes'

export const NAV_SECTIONS = [
  {
    name: ROUTE_NAMES.EMPLOYEES,
    title: RESOURCE_KEYS.EMPLOYEES_TITLE,
    hint: RESOURCE_KEYS.HOME_EMPLOYEES_HINT,
  },
  {
    name: ROUTE_NAMES.SECRETS,
    title: RESOURCE_KEYS.NAV_SECRETS,
    hint: RESOURCE_KEYS.HOME_SECRETS_HINT,
  },
  {
    name: ROUTE_NAMES.SETTINGS,
    title: RESOURCE_KEYS.NAV_SETTINGS,
    hint: RESOURCE_KEYS.HOME_SETTINGS_HINT,
  },
  {
    name: ROUTE_NAMES.AUDIT,
    title: RESOURCE_KEYS.NAV_AUDIT,
    hint: RESOURCE_KEYS.HOME_AUDIT_HINT,
  },
] as const
