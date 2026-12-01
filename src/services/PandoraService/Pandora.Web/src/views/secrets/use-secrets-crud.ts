import { ref, type Ref } from 'vue'
import { createSecret, deleteSecret, updateSecret } from '@/api/secrets'
import type { SecretItem } from '@/models/secret-item'
import type { SecretsList } from './use-secrets-list'
import type { SecretForm } from './use-secret-form'

export interface SecretsCrud {
  isSaving: Ref<boolean>
  isDeleteConfirmOpen: Ref<boolean>
  save(): Promise<void>
  editSelected(): void
  requestDelete(): void
  confirmDelete(): Promise<void>
  cancelDelete(): void
}

export function useSecretsCrud(
  list: SecretsList,
  form: SecretForm,
  run: (action: () => Promise<void>) => Promise<boolean>,
): SecretsCrud {
  const isSaving = ref(false)
  const isDeleting = ref(false)
  const isDeleteConfirmOpen = ref(false)
  const pendingDelete = ref<SecretItem | null>(null)

  async function save(): Promise<void> {
    isSaving.value = true

    try {
      const isSaved = await run(async () => {
        const editingId = form.editingId.value
        if (editingId === null) {
          await createSecret(form.toCreatePayload())
          return
        }

        await updateSecret(editingId, form.toUpdatePayload())
      })

      if (!isSaved) return

      form.close()
      await list.load()
    } finally {
      isSaving.value = false
    }
  }

  function requestDelete(): void {
    const item = list.selectedItem.value
    if (item === null) return

    pendingDelete.value = item
    isDeleteConfirmOpen.value = true
  }

  function cancelDelete(): void {
    pendingDelete.value = null
    isDeleteConfirmOpen.value = false
  }

  async function confirmDelete(): Promise<void> {
    const item = pendingDelete.value
    if (item === null || isDeleting.value) return

    isDeleteConfirmOpen.value = false
    pendingDelete.value = null
    isDeleting.value = true

    try {
      await run(async () => {
        await deleteSecret(item.id)
        list.resetSelection()
        await list.load()
      })
    } finally {
      isDeleting.value = false
    }
  }

  return {
    isSaving,
    isDeleteConfirmOpen,
    save,
    editSelected: () => {
      const item = list.selectedItem.value
      if (item !== null) form.openEdit(item)
    },
    requestDelete,
    confirmDelete,
    cancelDelete,
  }
}
