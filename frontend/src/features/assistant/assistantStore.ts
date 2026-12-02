import { create } from 'zustand'
import { createJSONStorage, persist } from 'zustand/middleware'
import { useAuthStore } from '@/features/auth/authStore'
import type { AssistantItemReference, AssistantRole } from '@/shared/api/types'

export interface ChatEntry {
  id: string
  role: AssistantRole
  content: string
  items: AssistantItemReference[]
  availableFrom: string | null
  availableTo: string | null
  refused: boolean
}

interface AssistantState {
  entries: ChatEntry[]
  add: (entry: Omit<ChatEntry, 'id'>) => void
  addRefusal: (content: string) => void
  removeLast: () => void
  reset: () => void
}

/** Messages that are sent with every request, so the assistant keeps the context of the conversation. */
export const HISTORY_LIMIT = 20

let sequence = 0

/**
 * Conversation of the current browser tab. It is kept in session storage, so it survives a reload of the page
 * but not the end of the browser session, and it is cleared when the session ends and on "New conversation".
 */
export const useAssistantStore = create<AssistantState>()(
  persist(
    (set) => ({
      entries: [],
      add: (entry) =>
        set((state) => ({
          entries: [...state.entries, { ...entry, id: `${Date.now()}-${(sequence += 1)}` }],
        })),
      addRefusal: (content) =>
        set((state) => {
          const last = state.entries.at(-1)
          const entries =
            last?.role === 'user'
              ? [...state.entries.slice(0, -1), { ...last, refused: true }]
              : state.entries
          return {
            entries: [
              ...entries,
              {
                id: `${Date.now()}-${(sequence += 1)}`,
                role: 'assistant',
                content,
                items: [],
                availableFrom: null,
                availableTo: null,
                refused: true,
              },
            ],
          }
        }),
      removeLast: () => set((state) => ({ entries: state.entries.slice(0, -1) })),
      reset: () => set({ entries: [] }),
    }),
    { name: 'equipment-booking-assistant', storage: createJSONStorage(() => sessionStorage) },
  ),
)

/** The last messages of the conversation in the format of the API; refused messages and their answers are left out. */
export const toApiMessages = (entries: ChatEntry[]) =>
  entries
    .filter((entry) => !entry.refused)
    .slice(-HISTORY_LIMIT)
    .map((entry) => ({ role: entry.role, content: entry.content }))

useAuthStore.subscribe((state, previous) => {
  if (state.status === 'signedOut' && previous.status !== 'signedOut') {
    useAssistantStore.getState().reset()
  }
})
