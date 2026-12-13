// Runs scripted dialogs against a running Equipment Booking API and writes the real replies of the assistant
// to a Markdown file. No dependencies; Node.js 20 or later.
//   EB_API_URL=https://... EB_EMAIL=employee@company.example EB_PASSWORD=... EB_DELAY_MS=20000 node tools/assistant/run-dialogs.mjs <scenarios.json> <output.md>
// EB_DELAY_MS is the pause between messages; the free tier of the provider limits tokens per minute.
// EB_MAX_TOKENS stops the recording before the next dialog once the dialogs used that many tokens, read from the
// assistant metrics with the administrator account EB_ADMIN_EMAIL (default admin@company.example, same password),
// so that the daily token limit of the provider stays available for the users of the application.
// EB_ONLY records only the dialogs with these numbers, for example EB_ONLY=2,3,4.

import fs from 'node:fs';

const [scenarioFile, outputFile] = process.argv.slice(2);
const baseUrl = (process.env.EB_API_URL ?? 'http://localhost:5186').replace(/\/$/, '');
const email = process.env.EB_EMAIL ?? 'employee@company.example';
const password = process.env.EB_PASSWORD;
if (!scenarioFile || !outputFile || !password) {
  console.error('Usage: EB_PASSWORD=... node tools/assistant/run-dialogs.mjs <scenarios.json> <output.md>');
  process.exit(2);
}

const only = process.env.EB_ONLY ? new Set(process.env.EB_ONLY.split(',').map((value) => value.trim())) : null;
const scenarios = JSON.parse(fs.readFileSync(scenarioFile, 'utf8')).filter((scenario) => !only || only.has(scenario.title.split('.')[0]));

async function signIn(account = email) {
  const response = await fetch(`${baseUrl}/api/v1/auth/sessions`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email: account, password }),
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
const maxTokens = Number(process.env.EB_MAX_TOKENS ?? 0);
const adminToken = maxTokens > 0 ? await signIn(process.env.EB_ADMIN_EMAIL ?? 'admin@company.example') : null;

async function usedTokens() {
  const response = await fetch(`${baseUrl}/api/v1/assistant/metrics`, { headers: { Authorization: `Bearer ${adminToken}` } });
  if (!response.ok) throw new Error(`Reading the assistant metrics failed with HTTP ${response.status}`);
  const metrics = await response.json();
  return metrics.inputTokens + metrics.outputTokens;
}

const startTokens = adminToken ? await usedTokens() : 0;
let recorded = 0;

for (const scenario of scenarios) {
  if (adminToken) {
    const used = (await usedTokens()) - startTokens;
    if (used >= maxTokens) {
      console.error(`Stopped after ${recorded} dialogs: they used ${used} tokens, the limit is ${maxTokens}.`);
      break;
    }
  }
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
  recorded += 1;
}

fs.writeFileSync(outputFile, lines.join('\n'));
const total = adminToken ? `; tokens used: ${(await usedTokens()) - startTokens}` : '';
console.log(`Wrote ${recorded} of ${scenarios.length} dialogs to ${outputFile}${total}`);
