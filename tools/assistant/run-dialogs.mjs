// Runs scripted dialogs against a running Equipment Booking API and writes the real replies of the assistant
// to a Markdown file. No dependencies; Node.js 20 or later.
//   EB_API_URL=https://... EB_EMAIL=employee@company.example EB_PASSWORD=... EB_DELAY_MS=20000 node tools/assistant/run-dialogs.mjs <scenarios.json> <output.md>
// EB_DELAY_MS is the pause between messages; the free tier of the provider limits tokens per minute.

import fs from 'node:fs';

const [scenarioFile, outputFile] = process.argv.slice(2);
const baseUrl = (process.env.EB_API_URL ?? 'http://localhost:5186').replace(/\/$/, '');
const email = process.env.EB_EMAIL ?? 'employee@company.example';
const password = process.env.EB_PASSWORD;
if (!scenarioFile || !outputFile || !password) {
  console.error('Usage: EB_PASSWORD=... node tools/assistant/run-dialogs.mjs <scenarios.json> <output.md>');
  process.exit(2);
}

const scenarios = JSON.parse(fs.readFileSync(scenarioFile, 'utf8'));

async function signIn() {
  const response = await fetch(`${baseUrl}/api/v1/auth/sessions`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password }),
  });
  if (!response.ok) throw new Error(`Sign in failed with HTTP ${response.status}`);
  return (await response.json()).accessToken;
}

async function ask(token, messages) {
  const started = Date.now();
  const response = await fetch(`${baseUrl}/api/v1/assistant/replies`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${token}` },
    body: JSON.stringify({ messages }),
  });
  const body = await response.json();
  return { status: response.status, body, milliseconds: Date.now() - started };
}

const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const token = await signIn();
const lines = [];

for (const scenario of scenarios) {
  const history = [];
  lines.push(`### ${scenario.title}`, '', scenario.purpose, '');
  for (const text of scenario.turns) {
    history.push({ role: 'user', content: text });
    const result = await ask(token, history);
    lines.push(`**Employee:** ${text.length > 300 ? `${text.slice(0, 300)}... (${text.length} characters)` : text || '(empty message)'}`, '');
    if (result.status === 200) {
      const reply = result.body;
      lines.push(`**Assistant** (${reply.outcome}, ${reply.model ?? 'no model'}${reply.usedFallback ? ', fallback' : ''}, ${result.milliseconds} ms${reply.toolsUsed.length ? `, tools: ${reply.toolsUsed.join(', ')}` : ''}):`, '');
      lines.push(reply.reply.split('\n').map((line) => `> ${line}`).join('\n'), '');
      if (reply.items.length) {
        lines.push(`Item links shown: ${reply.items.map((item) => `${item.name} (${item.inventoryNumber})`).join(', ')}`, '');
      }
      history.push({ role: 'assistant', content: reply.reply });
    } else {
      const fieldErrors = Object.values(result.body.errors ?? {}).flat().join(' ');
      lines.push(`**API** HTTP ${result.status}, code \`${result.body.code}\`: ${fieldErrors || result.body.detail}`, '');
      history.pop();
    }
    await sleep(Number(process.env.EB_DELAY_MS ?? 6500));
  }
}

fs.writeFileSync(outputFile, lines.join('\n'));
console.log(`Wrote ${scenarios.length} dialogs to ${outputFile}`);
