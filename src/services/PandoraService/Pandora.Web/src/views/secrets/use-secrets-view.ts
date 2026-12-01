import { onMounted, ref } from 'vue'
import { useTranslations } from '@shared/i18n/create-i18n'
import { useViewError } from '@shared/composables/use-view-error'
import { SECRETS_PAGE_SIZE } from '@/constants/pagination'
import { validateSecretForm } from './validate-secret-form'
import { useSecretForm } from './use-secret-form'
import { useSecretsCrud } from './use-secrets-crud'
import { useSecretsList } from './use-secrets-list'

export function useSecretsView() {
  const { trValidationMessage } = useTranslations()
  const { errorMessage, run } = useViewError()

  const pageSize = ref(SECRETS_PAGE_SIZE)
  const total = ref(0)
  const showPasswords = ref(false)

  const list = useSecretsList(pageSize, total, showPasswords, run)
  const form = useSecretForm()

  const crud = useSecretsCrud(list, form, run)

  async function save(): Promise<void> {
    const validationMessage = validateSecretForm({
      name: form.name.value,
      username: form.username.value,
      password: form.password.value,
      isEditing: form.editingId.value !== null,
    })

    if (validationMessage !== null) {
      errorMessage.value = trValidationMessage(validationMessage)
      return
    }

    await crud.save()
  }

  onMounted(list.load)

  return {
    secrets: list.items,
    page: list.page,
    totalPages: list.totalPages,
    isLoading: list.isLoading,
    isSaving: crud.isSaving,
    isFormVisible: form.isVisible,
    editingId: form.editingId,
    formName: form.name,
    formUsername: form.username,
    formPassword: form.password,
    selectedItem: list.selectedItem,
    selectedId: list.selectedId,
    showPasswords,
    errorMessage,
    changePage: list.changePage,
    togglePasswords: list.togglePasswords,
    openCreateForm: form.openCreate,
    closeForm: form.close,
    selectRow: list.select,
    editSelected: crud.editSelected,
    requestDelete: crud.requestDelete,
    isDeleteConfirmOpen: crud.isDeleteConfirmOpen,
    confirmDelete: crud.confirmDelete,
    cancelDelete: crud.cancelDelete,
    save,
  }
}
