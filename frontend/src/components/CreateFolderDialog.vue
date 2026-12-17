<script setup lang="ts">
import { nextTick, ref, watch } from 'vue'
import { FolderPlus, Info } from '@lucide/vue'
import Modal from '@/components/Modal.vue'
import { Button, Input } from '@/components/ui'
import { createFolder } from '@/api/client'

const props = defineProps<{
  open: boolean
  path: string
}>()

const emit = defineEmits<{
  (e: 'close'): void
  (e: 'created'): void
}>()

const name = ref('')
const error = ref('')
const creating = ref(false)
const input = ref<{ focus: () => void } | null>(null)

watch(
  () => props.open,
  async (open) => {
    if (open) {
      name.value = ''
      error.value = ''
      creating.value = false
      await nextTick()
      input.value?.focus()
    }
  }
)

function requestClose() {
  if (!creating.value) {
    emit('close')
  }
}

async function submit() {
  const trimmed = name.value.trim()
  if (!trimmed || creating.value) {
    return
  }
  creating.value = true
  error.value = ''
  try {
    await createFolder(props.path, trimmed)
    emit('created')
    emit('close')
  } catch (e) {
    error.value = e instanceof Error ? e.message : 'Failed to create folder'
  } finally {
    creating.value = false
  }
}
</script>

<template>
  <Modal
    :open="open"
    title="New folder"
    :description="'Create in: ' + (path || 'root')"
    size="sm"
    @close="requestClose">
    <form id="create-folder-form" class="grid gap-3" @submit.prevent="submit">
      <div class="grid gap-1.5">
        <label for="new-folder-name" class="text-sm font-medium">Folder name</label>
        <Input
          id="new-folder-name"
          ref="input"
          v-model="name"
          placeholder="New folder"
          maxlength="255"
          autocomplete="off"
          :disabled="creating" />
      </div>
      <p v-if="error" class="flex items-start gap-1.5 text-sm text-destructive" role="alert">
        <Info class="mt-0.5 size-4 shrink-0" aria-hidden="true" />
        <span class="min-w-0 break-words">{{ error }}</span>
      </p>
    </form>

    <template #footer>
      <div class="flex items-center justify-end gap-2">
        <Button variant="outline" :disabled="creating" @click="requestClose">Cancel</Button>
        <Button
          type="submit"
          form="create-folder-form"
          :disabled="creating || name.trim().length === 0">
          <FolderPlus class="size-4" aria-hidden="true" />
          {{ creating ? 'Creating…' : 'Create folder' }}
        </Button>
      </div>
    </template>
  </Modal>
</template>
