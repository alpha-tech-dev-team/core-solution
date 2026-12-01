import type { Ref } from 'vue'
import { fetchIncidents } from '@/api/incidents'
import type { IncidentItem } from '@/models/incident-item'
import { usePagedList, type PagedList } from '@/composables/use-paged-list'

export type IncidentsList = PagedList<IncidentItem>

export function useIncidentsList(
  pageSize: Ref<number>,
  total: Ref<number>,
  run: (action: () => Promise<void>) => Promise<boolean>,
): IncidentsList {
  return usePagedList(fetchIncidents, pageSize, total, run)
}
