import {
  ActionIcon,
  Alert,
  Anchor,
  Badge,
  Button,
  Card,
  Group,
  Loader,
  Paper,
  ScrollArea,
  Stack,
  Text,
  Textarea,
} from '@mantine/core'
import { IconAlertCircle, IconInfoCircle, IconPlus, IconSend } from '@tabler/icons-react'
import { useMutation } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router'
import { getErrorMessage, isApiError } from '@/shared/api/apiError'
import { assistantApi } from '@/shared/api/endpoints'
import type { AssistantReply } from '@/shared/api/types'
import { PageHeader } from '@/shared/ui/PageHeader'
import { type ChatEntry, toApiMessages, useAssistantStore } from './assistantStore'
import { MarkdownText } from './MarkdownText'

export const MESSAGE_MAX = 1000

const EXAMPLES = [
  'I need a camera for a customer interview next Tuesday',
  'Which laptops can I take on a two week business trip?',
  'Is a projector free this Friday?',
]

const itemLink = (entry: ChatEntry, id: number) =>
  entry.availableFrom && entry.availableTo
    ? `/equipment/${id}?from=${entry.availableFrom}&to=${entry.availableTo}`
    : `/equipment/${id}`

function errorText(error: unknown) {
  if (isApiError(error) && error.status === 429) {
    return 'You sent many messages in a short time. Wait a minute and try again.'
  }
  return getErrorMessage(error)
}

/** Chat with the AI assistant that finds equipment from a request in ordinary language (US-20 to US-23). */
export default function AssistantPage() {
  const entries = useAssistantStore((state) => state.entries)
  const add = useAssistantStore((state) => state.add)
  const addRefusal = useAssistantStore((state) => state.addRefusal)
  const removeLast = useAssistantStore((state) => state.removeLast)
  const reset = useAssistantStore((state) => state.reset)
  const [draft, setDraft] = useState('')
  const [failedText, setFailedText] = useState<string | null>(null)
  const bottom = useRef<HTMLDivElement>(null)

  const send = useMutation({
    mutationFn: (messages: { role: 'user' | 'assistant'; content: string }[]) =>
      assistantApi.reply(messages),
    onSuccess: (reply: AssistantReply) => {
      setFailedText(null)
      if (reply.outcome === 'refused') {
        addRefusal(reply.reply)
        return
      }
      add({
        role: 'assistant',
        content: reply.reply,
        items: reply.items,
        availableFrom: reply.availableFrom,
        availableTo: reply.availableTo,
        refused: false,
      })
    },
    onError: () => {
      const last = useAssistantStore.getState().entries.at(-1)
      if (last?.role === 'user') {
        setFailedText(last.content)
        removeLast()
      }
    },
  })

  useEffect(() => {
    bottom.current?.scrollIntoView?.({ behavior: 'smooth', block: 'end' })
  }, [entries.length, send.isPending])

  const submit = (text: string) => {
    const content = text.trim()
    if (content.length === 0 || content.length > MESSAGE_MAX || send.isPending) return
    add({
      role: 'user',
      content,
      items: [],
      availableFrom: null,
      availableTo: null,
      refused: false,
    })
    setDraft('')
    send.mutate(toApiMessages(useAssistantStore.getState().entries))
  }

  const startOver = () => {
    reset()
    send.reset()
    setFailedText(null)
    setDraft('')
  }

  return (
    <>
      <PageHeader
        title="Assistant"
        description="Describe what you need in your own words; the assistant searches the catalogue for you"
        actions={
          <Button
            variant="default"
            leftSection={<IconPlus size={16} />}
            onClick={startOver}
            disabled={send.isPending}
          >
            New conversation
          </Button>
        }
      />
      <Stack gap="md">
        <Alert variant="light" color="blue" icon={<IconInfoCircle size={18} />}>
          Messages are processed by an external AI service. Do not enter personal data such as names
          or health information. The assistant can search and explain, but booking is done on the
          item page.
        </Alert>

        <Paper withBorder p="md" radius="md">
          <ScrollArea.Autosize mah="60vh" type="auto">
            <Stack gap="sm" aria-live="polite">
              {entries.length === 0 && (
                <Stack gap="xs" align="flex-start">
                  <Text size="sm" c="dimmed">
                    Try for example:
                  </Text>
                  {EXAMPLES.map((example) => (
                    <Button key={example} variant="light" size="xs" onClick={() => submit(example)}>
                      {example}
                    </Button>
                  ))}
                </Stack>
              )}
              {entries.map((entry) => (
                <ChatBubble key={entry.id} entry={entry} />
              ))}
              {send.isPending && (
                <Group gap="xs" role="status">
                  <Loader size="xs" type="dots" />
                  <Text size="sm" c="dimmed">
                    The assistant is searching the catalogue...
                  </Text>
                </Group>
              )}
              <div ref={bottom} />
            </Stack>
          </ScrollArea.Autosize>
        </Paper>

        {send.isError && failedText && (
          <Alert color="red" icon={<IconAlertCircle size={18} />} title="No answer" role="alert">
            <Stack gap="xs" align="flex-start">
              <Text size="sm">{errorText(send.error)}</Text>
              <Button size="xs" variant="light" color="red" onClick={() => submit(failedText)}>
                Try again
              </Button>
            </Stack>
          </Alert>
        )}

        <form
          onSubmit={(event) => {
            event.preventDefault()
            submit(draft)
          }}
        >
          <Group align="flex-end" wrap="nowrap">
            <Textarea
              flex={1}
              label="Your message"
              placeholder="For example: a camera for an interview on Tuesday and Wednesday"
              description={`${draft.length}/${MESSAGE_MAX}`}
              autosize
              minRows={1}
              maxRows={5}
              maxLength={MESSAGE_MAX}
              value={draft}
              onChange={(event) => setDraft(event.currentTarget.value)}
              onKeyDown={(event) => {
                if (event.key === 'Enter' && !event.shiftKey) {
                  event.preventDefault()
                  submit(draft)
                }
              }}
            />
            <ActionIcon
              type="submit"
              size="input-sm"
              aria-label="Send message"
              disabled={draft.trim().length === 0 || send.isPending}
            >
              <IconSend size={18} />
            </ActionIcon>
          </Group>
        </form>
      </Stack>
    </>
  )
}

function ChatBubble({ entry }: { entry: ChatEntry }) {
  const mine = entry.role === 'user'
  return (
    <Group justify={mine ? 'flex-end' : 'flex-start'}>
      <Card
        withBorder={!mine}
        bg={mine ? 'var(--mantine-primary-color-light)' : undefined}
        p="sm"
        radius="md"
        maw="85%"
      >
        <Stack gap={6}>
          <Text size="xs" c="dimmed">
            {mine ? 'You' : 'Assistant'}
            {entry.refused && (
              <Badge ml="xs" size="xs" color="orange" variant="light">
                Not processed
              </Badge>
            )}
          </Text>
          {mine ? (
            <Stack gap={0}>
              {entry.content.split('\n').map((line, index) => (
                <Text key={index} size="sm">
                  {line}
                </Text>
              ))}
            </Stack>
          ) : (
            <MarkdownText text={entry.content} />
          )}
          {entry.items.length > 0 && (
            <Group gap="xs" mt={4}>
              {entry.items.map((item) => (
                <Anchor key={item.id} component={Link} to={itemLink(entry, item.id)} size="sm">
                  {item.name} ({item.inventoryNumber})
                </Anchor>
              ))}
            </Group>
          )}
        </Stack>
      </Card>
    </Group>
  )
}
