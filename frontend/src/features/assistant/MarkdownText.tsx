import { Code, List, Text } from '@mantine/core'
import type { ReactNode } from 'react'

/** Renders bold text and inline code of one line; everything else stays plain text, so no HTML is ever injected. */
function renderInline(line: string, keyPrefix: string): ReactNode[] {
  return line
    .split(/(\*\*[^*]+\*\*|`[^`]+`)/g)
    .filter((part) => part.length > 0)
    .map((part, index) => {
      const key = `${keyPrefix}-${index}`
      if (part.startsWith('**') && part.endsWith('**'))
        return <strong key={key}>{part.slice(2, -2)}</strong>
      if (part.startsWith('`') && part.endsWith('`'))
        return <Code key={key}>{part.slice(1, -1)}</Code>
      return part.replace(/^#+\s*/, '').replace(/(^|\s)\*([^*]+)\*(?=\s|$)/g, '$1$2')
    })
}

/**
 * Minimal Markdown for replies of the assistant: paragraphs, bullet and numbered lists, headings shown as bold
 * lines, bold text and inline code.
 */
export function MarkdownText({ text }: { text: string }) {
  const blocks: ReactNode[] = []
  let list: { ordered: boolean; items: string[] } | null = null

  const flushList = () => {
    if (!list) return
    const current = list
    blocks.push(
      <List
        key={`list-${blocks.length}`}
        type={current.ordered ? 'ordered' : 'unordered'}
        size="sm"
        spacing={4}
      >
        {current.items.map((item, index) => (
          <List.Item key={index}>{renderInline(item, `item-${blocks.length}-${index}`)}</List.Item>
        ))}
      </List>,
    )
    list = null
  }

  text.split('\n').forEach((raw, index) => {
    const line = raw.trimEnd()
    const bullet = /^\s*[-*]\s+(.*)$/.exec(line)
    const numbered = /^\s*\d+[.)]\s+(.*)$/.exec(line)
    const match = bullet ?? numbered
    if (match) {
      const ordered = Boolean(numbered)
      if (!list || list.ordered !== ordered) {
        flushList()
        list = { ordered, items: [] }
      }
      list.items.push(match[1] ?? '')
      return
    }
    flushList()
    if (line.trim().length === 0) return
    const heading = /^#+\s+/.test(line)
    blocks.push(
      <Text key={`p-${index}`} size="sm" fw={heading ? 600 : undefined}>
        {renderInline(line, `p-${index}`)}
      </Text>,
    )
  })
  flushList()

  return <>{blocks}</>
}
