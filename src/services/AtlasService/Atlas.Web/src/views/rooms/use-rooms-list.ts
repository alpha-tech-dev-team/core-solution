import type { Ref } from 'vue'
import { fetchRooms } from '@/api/rooms'
import type { RoomItem } from '@/models/room-item'
import { usePagedList, type PagedList } from '@/composables/use-paged-list'

export type RoomsList = PagedList<RoomItem>

export function useRoomsList(
  pageSize: Ref<number>,
  total: Ref<number>,
  run: (action: () => Promise<void>) => Promise<boolean>,
): RoomsList {
  return usePagedList(fetchRooms, pageSize, total, run)
}
