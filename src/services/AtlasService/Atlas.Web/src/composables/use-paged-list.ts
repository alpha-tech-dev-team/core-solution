import { computed, ref, type ComputedRef, type Ref } from 'vue'
import { FIRST_PAGE } from '@shared/constants/pagination'
import type { Page } from '@shared/models/page'

export interface PagedListItem {
  id: string
}

export interface PagedList<TItem extends PagedListItem> {
  items: Ref<TItem[]>
  page: Ref<number>
  totalPages: ComputedRef<number>
  isLoading: Ref<boolean>
  selectedId: Ref<string | null>
  selectedItem: ComputedRef<TItem | null>
  load(): Promise<void>
  changePage(target: number): Promise<void>
  select(item: TItem): void
  resetSelection(): void
}

export function usePagedList<TItem extends PagedListItem>(
  fetchPage: (page: number, pageSize: number) => Promise<Page<TItem>>,
  pageSize: Ref<number>,
  total: Ref<number>,
  run: (action: () => Promise<void>) => Promise<boolean>,
): PagedList<TItem> {
  const items = ref<TItem[]>([]) as Ref<TItem[]>
  const page = ref(FIRST_PAGE)
  const isLoading = ref(false)
  const selectedId = ref<string | null>(null)
  let latestRequest = 0

  const totalPages = computed(() => Math.max(FIRST_PAGE, Math.ceil(total.value / pageSize.value)))
  const selectedItem = computed(
    () => items.value.find((item) => item.id === selectedId.value) ?? null,
  )

  async function load(): Promise<void> {
    const request = ++latestRequest
    const targetPage = page.value
    isLoading.value = true

    try {
      await run(async () => {
        let resolvedPage = targetPage
        let result = await fetchPage(resolvedPage, pageSize.value)

        while (result.items.length === 0 && result.total > 0 && resolvedPage > FIRST_PAGE) {
          resolvedPage -= 1
          result = await fetchPage(resolvedPage, pageSize.value)
        }

        if (request !== latestRequest) return

        items.value = result.items
        page.value = result.page
        pageSize.value = result.pageSize
        total.value = result.total
      })
    } finally {
      if (request === latestRequest) {
        isLoading.value = false
      }
    }
  }

  async function changePage(target: number): Promise<void> {
    if (target < FIRST_PAGE || target > totalPages.value || target === page.value) return

    resetSelection()
    page.value = target
    await load()
  }

  function select(item: TItem): void {
    selectedId.value = item.id
  }

  function resetSelection(): void {
    selectedId.value = null
  }

  return {
    items,
    page,
    totalPages,
    isLoading,
    selectedId,
    selectedItem,
    load,
    changePage,
    select,
    resetSelection,
  }
}
