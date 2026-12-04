import { Card, Group, SimpleGrid, Stack, Table, Text, Title } from '@mantine/core'
import { useQuery } from '@tanstack/react-query'
import { assistantApi } from '@/shared/api/endpoints'
import { formatDateTime } from '@/shared/lib/format'
import { PageHeader } from '@/shared/ui/PageHeader'
import { QueryState } from '@/shared/ui/QueryState'

function Stat({ label, value }: { label: string; value: string | number }) {
  return (
    <Card withBorder>
      <Text size="xs" c="dimmed">
        {label}
      </Text>
      <Text fw={700} size="xl">
        {value}
      </Text>
    </Card>
  )
}

function CountTable({
  title,
  counts,
  empty,
}: {
  title: string
  counts: Record<string, number>
  empty: string
}) {
  const rows = Object.entries(counts)
  return (
    <Card withBorder>
      <Title order={5} mb="xs">
        {title}
      </Title>
      {rows.length === 0 ? (
        <Text size="sm" c="dimmed">
          {empty}
        </Text>
      ) : (
        <Table>
          <Table.Tbody>
            {rows.map(([name, count]) => (
              <Table.Tr key={name}>
                <Table.Td>
                  <Text size="sm" ff="monospace">
                    {name}
                  </Text>
                </Table.Td>
                <Table.Td ta="right">{count}</Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      )}
    </Card>
  )
}

/** Usage of the AI assistant since the start of the API instance, for administrators. */
export default function AssistantMetricsPage() {
  const metrics = useQuery({
    queryKey: ['assistant', 'metrics'],
    queryFn: assistantApi.metrics,
    refetchInterval: 30_000,
  })

  return (
    <>
      <PageHeader
        title="Assistant metrics"
        description="Usage of the AI assistant and the purpose check since the last start of the API"
      />
      <QueryState
        data={metrics.data}
        isPending={metrics.isPending}
        error={metrics.error}
        onRetry={() => void metrics.refetch()}
      >
        {(data) => (
          <Stack>
            <Text size="sm" c="dimmed">
              Counting since {formatDateTime(data.since)}
            </Text>
            <SimpleGrid cols={{ base: 2, sm: 3, lg: 6 }}>
              <Stat label="Messages" value={data.messages} />
              <Stat label="Answered" value={data.answered} />
              <Stat label="Refused (injection)" value={data.refused} />
              <Stat label="Failed" value={data.failed} />
              <Stat label="Fallback answers" value={data.fallbackAnswers} />
              <Stat label="Corrected after check" value={data.correctedAnswers} />
              <Stat label="Still wrong after check" value={data.unresolvedAnswers} />
              <Stat
                label="Average answer"
                value={`${(data.averageResponseMilliseconds / 1000).toFixed(1)} s`}
              />
            </SimpleGrid>
            <Group grow align="flex-start">
              <CountTable title="Tool calls" counts={data.toolCalls} empty="No tool calls yet." />
              <CountTable
                title="Purpose checks of requests"
                counts={data.purposeChecks}
                empty="No purpose checks yet."
              />
              <Card withBorder>
                <Title order={5} mb="xs">
                  Tokens and limits
                </Title>
                <Text size="sm">Prompt tokens: {data.inputTokens}</Text>
                <Text size="sm">Completion tokens: {data.outputTokens}</Text>
                <Text size="sm">
                  Longest answer: {(data.maxResponseMilliseconds / 1000).toFixed(1)} s
                </Text>
              </Card>
            </Group>
          </Stack>
        )}
      </QueryState>
    </>
  )
}
