import { computed, ref, type ComputedRef, type Ref } from 'vue'
import { useViewError } from '@shared/composables/use-view-error'
import { useTranslations } from '@shared/i18n/create-i18n'
import { RESOURCE_KEYS } from '@/constants/resource-keys'
import type { AuditEntry, AuditQuery } from '@/models/audit-entry'
import { exportAuditEntries, type AuditExportContext } from './audit-export'

export interface AuditExport {
  isExporting: Ref<boolean>
  exportError: Ref<string>
  exportLabel: ComputedRef<string>
  canExport: ComputedRef<boolean>
  exportEntries(): Promise<void>
}

export interface AuditExportOptions {
  query: AuditQuery
  tooManyMatches: Ref<boolean>
  actionLabel: (action: string) => string
  sourceLabel: (source: string) => string
  actorName: (entry: AuditEntry) => string
}

export function useAuditExport(options: AuditExportOptions): AuditExport {
  const { tr } = useTranslations()
  const { errorMessage, run } = useViewError()
  const isExporting = ref(false)

  const exportLabel = computed(() =>
    isExporting.value ? tr(RESOURCE_KEYS.AUDIT_EXPORTING) : tr(RESOURCE_KEYS.AUDIT_EXPORT),
  )

  const canExport = computed(() => !isExporting.value && !options.tooManyMatches.value)

  function createContext(): AuditExportContext {
    return {
      query: options.query,
      actionLabel: options.actionLabel,
      sourceLabel: options.sourceLabel,
      actorName: options.actorName,
      columns: {
        time: tr(RESOURCE_KEYS.AUDIT_COLUMN_TIME),
        user: tr(RESOURCE_KEYS.AUDIT_COLUMN_USER),
        action: tr(RESOURCE_KEYS.AUDIT_COLUMN_ACTION),
        target: tr(RESOURCE_KEYS.AUDIT_COLUMN_TARGET),
        source: tr(RESOURCE_KEYS.AUDIT_COLUMN_SOURCE),
      },
    }
  }

  async function exportEntries(): Promise<void> {
    if (isExporting.value) return

    isExporting.value = true
    await run(() => exportAuditEntries(createContext()))
    isExporting.value = false
  }

  return { isExporting, exportError: errorMessage, exportLabel, canExport, exportEntries }
}
