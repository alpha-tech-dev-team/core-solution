import { fetchAuditEntries } from '@/api/audit'
import { AUDIT_EXPORT_FILENAME_PREFIX, AUDIT_EXPORT_PAGE_SIZE } from '@/constants/audit'
import type { AuditEntry, AuditQuery } from '@/models/audit-entry'
import { buildCsv, downloadCsv, type CsvColumn } from './csv'

export interface AuditExportContext {
  query: AuditQuery
  actionLabel: (action: string) => string
  sourceLabel: (source: string) => string
  actorName: (entry: AuditEntry) => string
  columns: {
    time: string
    user: string
    action: string
    target: string
    source: string
  }
}

function createColumns(context: AuditExportContext): CsvColumn<AuditEntry>[] {
  return [
    {
      title: context.columns.time,
      value: (entry) => new Date(entry.timestamp).toLocaleString(),
    },
    {
      title: context.columns.user,
      value: (entry) => context.actorName(entry),
    },
    { title: context.columns.action, value: (entry) => context.actionLabel(entry.action) },
    { title: context.columns.target, value: (entry) => entry.targetItemId ?? '' },
    { title: context.columns.source, value: (entry) => context.sourceLabel(entry.requestSource) },
  ]
}

async function loadAllEntries(query: AuditQuery): Promise<AuditEntry[]> {
  const collected: AuditEntry[] = []
  let page = 1

  for (;;) {
    const result = await fetchAuditEntries(page, AUDIT_EXPORT_PAGE_SIZE, query)
    collected.push(...result.items)

    if (collected.length >= result.total || result.items.length === 0) {
      return collected
    }

    page += 1
  }
}

export async function exportAuditEntries(context: AuditExportContext): Promise<void> {
  const entries = await loadAllEntries(context.query)
  const csv = buildCsv(createColumns(context), entries)

  downloadCsv(`${AUDIT_EXPORT_FILENAME_PREFIX}-${new Date().toISOString().slice(0, 10)}.csv`, csv)
}
