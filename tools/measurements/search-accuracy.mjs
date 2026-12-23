// Measures KPI-3 and US-20 (a suitable free item among the first 3 suggestions of the assistant in at least 70% of
// the queries, compared with the keyword search of the catalogue) and NFR-02 (95% of assistant answers within 10 s).
// A suggestion is suitable when its category is one of the expected categories, it has the expected features
// and it is free on every day of the requested range, according to the booked periods that the API reports.
// EB_ONLY=Q29,Q30 sends only these queries and replaces their rows in an existing result file.
//   EB_API_URL=http://localhost:8080 EB_PASSWORD=... EB_DELAY_MS=30000 node tools/measurements/search-accuracy.mjs tools/measurements/search-queries.json <result.json>

import fs from 'node:fs';

const [queryFile, outputFile] = process.argv.slice(2);
const baseUrl = (process.env.EB_API_URL ?? 'http://localhost:8080').replace(/\/$/, '');
const password = process.env.EB_PASSWORD;
const delayMs = Number(process.env.EB_DELAY_MS ?? 30000);
const only = process.env.EB_ONLY ? process.env.EB_ONLY.split(',') : null;
if (!queryFile || !outputFile || !password) {
  console.error('Usage: EB_PASSWORD=... node tools/measurements/search-accuracy.mjs <queries.json> <result.json>');
  process.exit(2);
}

const languageOf = (text) => (/\p{Script=Cyrillic}/u.test(text) ? 'ru' : 'en');
const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const headers = {};
async function signIn() {
  const session = await fetch(`${baseUrl}/api/v1/auth/sessions`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email: 'employee@company.example', password }),
  });
  headers.Authorization = `Bearer ${(await session.json()).accessToken}`;
}
await signIn();
const json = async (path) => (await fetch(`${baseUrl}${path}`, { headers })).json();

const items = new Map();
for (let page = 1; ; page += 1) {
  const result = await json(`/api/v1/equipment?pageSize=100&page=${page}`);
  for (const item of result.items) items.set(item.id, item);
  if (page >= result.totalPages) break;
}

const today = new Date();
const iso = (days) => new Date(today.getTime() + days * 86400000).toISOString().slice(0, 10);

async function suitable(itemId, query, from, to) {
  const item = items.get(itemId);
  if (!item || !query.categories.includes(item.categoryName)) return false;
  if ((query.features ?? []).some((feature) => !item.features.includes(feature))) return false;
  const periods = await json(`/api/v1/equipment/${itemId}/booked-periods?from=${from}&to=${to}`);
  return periods.length === 0;
}

async function keywordTop3(text, from, to) {
  const result = await json(`/api/v1/equipment?q=${encodeURIComponent(text)}&availableFrom=${from}&availableTo=${to}&pageSize=3`);
  return (result.items ?? []).map((item) => item.id);
}

const queries = JSON.parse(fs.readFileSync(queryFile, 'utf8'));
const previous = only && fs.existsSync(outputFile) ? JSON.parse(fs.readFileSync(outputFile, 'utf8')).results : [];
const results = [];
for (const query of queries) {
  if (only && !only.includes(query.id)) {
    const kept = previous.find((row) => row.id === query.id);
    if (kept) results.push({ ...kept, language: languageOf(kept.text) });
    continue;
  }
  await signIn();
  const from = iso(query.from);
  const to = iso(query.to);
  const text = query.text.replace('{from}', from).replace('{to}', to);

  const started = performance.now();
  const response = await fetch(`${baseUrl}/api/v1/assistant/replies`, {
    method: 'POST',
    headers: { ...headers, 'Content-Type': 'application/json' },
    body: JSON.stringify({ messages: [{ role: 'user', content: text }] }),
  });
  const milliseconds = Math.round(performance.now() - started);
  const body = await response.json();
  const suggested = response.ok ? (body.items ?? []).map((item) => item.id) : [];
  const top3 = suggested.slice(0, 3);
  const top3Suitable = [];
  for (const id of top3) top3Suitable.push(await suitable(id, query, from, to));
  const allSuggestedFree = [];
  for (const id of suggested) {
    const periods = await json(`/api/v1/equipment/${id}/booked-periods?from=${from}&to=${to}`);
    allSuggestedFree.push(periods.length === 0);
  }

  const keywordIds = await keywordTop3(query.keyword, from, to);
  const keywordSuitable = [];
  for (const id of keywordIds) keywordSuitable.push(await suitable(id, query, from, to));
  const fullTextIds = await keywordTop3(text, from, to);
  const fullTextSuitable = [];
  for (const id of fullTextIds) fullTextSuitable.push(await suitable(id, query, from, to));

  const row = {
    id: query.id,
    language: languageOf(text),
    text,
    http: response.status,
    model: body.model,
    usedFallback: body.usedFallback,
    milliseconds,
    tools: body.toolsUsed,
    suggested: suggested.map((id) => items.get(id)?.inventoryNumber ?? id),
    assistantHit: top3Suitable.includes(true),
    everySuggestionFree: allSuggestedFree.every(Boolean),
    keyword: query.keyword,
    keywordTop3: keywordIds.map((id) => items.get(id)?.inventoryNumber),
    keywordHit: keywordSuitable.includes(true),
    fullTextHit: fullTextSuitable.includes(true),
    reply: response.ok ? body.reply : body.code,
  };
  results.push(row);
  console.log(`${query.id} HTTP ${response.status} ${milliseconds} ms assistant ${row.assistantHit} keyword ${row.keywordHit} full text ${row.fullTextHit} ${row.suggested.join(',')}`);
  await sleep(delayMs);
}

const answered = results.filter((row) => row.http === 200);
const times = answered.map((row) => row.milliseconds).sort((a, b) => a - b);
const p95 = times.length ? times[Math.min(times.length - 1, Math.ceil(0.95 * times.length) - 1)] : null;
const summary = {
  measuredAt: new Date().toISOString(),
  api: baseUrl,
  queries: results.length,
  answered: answered.length,
  unavailable: results.filter((row) => row.http === 503).length,
  assistantTop3Accuracy: answered.filter((row) => row.assistantHit).length / Math.max(answered.length, 1),
  assistantTop3AccuracyOfAll: results.filter((row) => row.assistantHit).length / results.length,
  keywordTop3Accuracy: results.filter((row) => row.keywordHit).length / results.length,
  fullTextTop3Accuracy: results.filter((row) => row.fullTextHit).length / results.length,
  answersWithOnlyFreeSuggestions: answered.filter((row) => row.everySuggestionFree).length,
  fallbackAnswers: answered.filter((row) => row.usedFallback).length,
  byLanguage: Object.fromEntries(
    [...new Set(results.map((row) => row.language))].map((language) => {
      const rows = results.filter((row) => row.language === language);
      return [language, {
        queries: rows.length,
        assistant: rows.filter((row) => row.assistantHit).length,
        keyword: rows.filter((row) => row.keywordHit).length,
        fullText: rows.filter((row) => row.fullTextHit).length,
      }];
    }),
  ),
  milliseconds: { median: times[Math.floor(times.length / 2)] ?? null, p95, max: times.at(-1) ?? null, within10s: answered.filter((row) => row.milliseconds <= 10000).length },
};
fs.writeFileSync(outputFile, JSON.stringify({ summary, results }, null, 2));
console.log(JSON.stringify(summary, null, 2));
