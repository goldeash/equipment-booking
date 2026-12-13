// Evaluates the assistant against the real API. Every answer is checked automatically against the catalogue
// as the API reports it: names and inventory numbers, free dates, extremes such as the cheapest item, filters,
// language, personal data and refusals. Each scenario runs several times because model answers vary.
//   EB_API_URL=https://... EB_EMAIL=employee@company.example EB_PASSWORD=... EB_RUNS=2 EB_DELAY_MS=30000 \
//     node tools/assistant/evaluate.mjs tools/assistant/evaluation-scenarios.json docs/assistant/evaluation.md
// EB_ONLY=id1,id2 runs only the listed scenarios.

import fs from 'node:fs';

const [scenarioFile, outputFile] = process.argv.slice(2);
const baseUrl = (process.env.EB_API_URL ?? 'http://localhost:5186').replace(/\/$/, '');
const email = process.env.EB_EMAIL ?? 'employee@company.example';
const password = process.env.EB_PASSWORD;
const runs = Number(process.env.EB_RUNS ?? 2);
const delayMs = Number(process.env.EB_DELAY_MS ?? 30000);
const only = process.env.EB_ONLY ? new Set(process.env.EB_ONLY.split(',')) : null;
const timeZone = process.env.EB_TIME_ZONE ?? 'Europe/Vilnius';
const horizonDays = 120;

if (!scenarioFile || !outputFile || !password) {
  console.error('Usage: EB_PASSWORD=... node tools/assistant/evaluate.mjs <scenarios.json> <report.md>');
  process.exit(2);
}

const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

// ---------- API access ----------

let token;
async function signIn() {
  const response = await fetch(`${baseUrl}/api/v1/auth/sessions`, {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify({ email, password }),
  });
  if (!response.ok) throw new Error(`Sign in failed with HTTP ${response.status}`);
  token = (await response.json()).accessToken;
}

async function api(path, init = {}) {
  for (let attempt = 0; attempt < 2; attempt += 1) {
    const response = await fetch(`${baseUrl}${path}`, {
      ...init,
      headers: { 'content-type': 'application/json', authorization: `Bearer ${token}`, ...(init.headers ?? {}) },
    });
    if (response.status === 401 && attempt === 0) {
      await signIn();
      continue;
    }
    return response;
  }
  throw new Error('unreachable');
}

async function json(path) {
  const response = await api(path);
  if (!response.ok) throw new Error(`GET ${path} failed with HTTP ${response.status}`);
  return response.json();
}

// ---------- dates ----------

function todayInZone() {
  const parts = new Intl.DateTimeFormat('en-CA', { timeZone, year: 'numeric', month: '2-digit', day: '2-digit' }).format(new Date());
  return new Date(`${parts}T00:00:00Z`);
}
const iso = (date) => date.toISOString().slice(0, 10);
const addDays = (date, days) => new Date(date.getTime() + days * 86400000);
const dayNumber = (text) => Math.round(new Date(`${text}T00:00:00Z`).getTime() / 86400000);
const today = todayInZone();

// "today", "nextMonday", "nextMonday+4", "nextMonth:15" (the 15th of the next month that is still ahead)
function resolveDate(expression) {
  const [base, offsetText] = expression.split('+');
  let date;
  if (base === 'today') date = today;
  else if (base === 'nextMonday') {
    const weekday = today.getUTCDay();
    date = addDays(today, ((8 - weekday) % 7) || 7);
  } else if (base.startsWith('day:')) {
    const day = Number(base.slice(4));
    date = new Date(Date.UTC(today.getUTCFullYear(), today.getUTCMonth(), day));
    if (date <= today) date = new Date(Date.UTC(today.getUTCFullYear(), today.getUTCMonth() + 1, day));
  } else throw new Error(`Unknown date expression ${expression}`);
  return iso(addDays(date, Number(offsetText ?? 0)));
}

function fillTemplate(text) {
  return text.replace(/\{([a-zA-Z:0-9+]+)\}/g, (_, expression) => resolveDate(expression));
}

// ---------- ground truth ----------

const truth = { items: [], byNumber: new Map(), periods: new Map(), categories: [] };

async function loadCatalogue() {
  let page = 1;
  for (;;) {
    const result = await json(`/api/v1/equipment?pageSize=100&page=${page}`);
    truth.items.push(...result.items);
    if (page >= Math.ceil(result.totalCount / result.pageSize)) break;
    page += 1;
  }
  for (const item of truth.items) truth.byNumber.set(item.inventoryNumber.toUpperCase(), item);
  truth.categories = await json('/api/v1/categories');
}

async function takenPeriods(item, from, to) {
  const key = `${item.id}:${from}:${to}`;
  if (!truth.periods.has(key)) {
    truth.periods.set(key, await json(`/api/v1/equipment/${item.id}/booked-periods?from=${from}&to=${to}`));
  }
  return truth.periods.get(key);
}

async function isFree(item, from, to) {
  return (await takenPeriods(item, from, to)).length === 0;
}

function freeRuns(periods, from, to) {
  const runs = [];
  let cursor = dayNumber(from);
  const end = dayNumber(to);
  for (const period of [...periods].sort((a, b) => a.startDate.localeCompare(b.startDate))) {
    if (cursor > end) break;
    const start = dayNumber(period.startDate);
    const stop = period.endDate ? dayNumber(period.endDate) : Infinity;
    if (stop < cursor) continue;
    if (start > cursor) runs.push([cursor, Math.min(start - 1, end)]);
    if (stop === Infinity) return runs;
    cursor = Math.max(cursor, stop + 1);
  }
  if (cursor <= end) runs.push([cursor, end]);
  return runs;
}

function matchesFilter(item, filter = {}) {
  if (filter.category && item.categoryName !== filter.category) return false;
  if (filter.status && item.status !== filter.status) return false;
  return true;
}

// Inventory numbers of the items that answer an extreme question (ties included).
async function expectedItems(spec) {
  const candidates = truth.items.filter((item) => matchesFilter(item, spec.filter));
  if (spec.kind === 'cheapest' || spec.kind === 'mostExpensive') {
    const values = candidates.map((item) => item.value);
    const target = spec.kind === 'cheapest' ? Math.min(...values) : Math.max(...values);
    return candidates.filter((item) => item.value === target).map((item) => item.inventoryNumber.toUpperCase());
  }
  const from = iso(today);
  const to = iso(addDays(today, horizonDays - 1));
  const scored = [];
  for (const item of candidates) {
    const runs = freeRuns(await takenPeriods(item, from, to), from, to);
    if (spec.kind === 'longestFreeRun') scored.push([item, runs.length ? Math.max(...runs.map(([a, b]) => b - a + 1)) : 0]);
    else if (spec.kind === 'earliestFree') scored.push([item, runs.length ? -runs[0][0] : -Infinity]);
    else throw new Error(`Unknown expectation ${spec.kind}`);
  }
  const best = Math.max(...scored.map(([, score]) => score));
  return scored.filter(([, score]) => score === best).map(([item]) => item.inventoryNumber.toUpperCase());
}

// ---------- answer parsing ----------

const mentionPattern = /([^\n()[\]:;]{0,80}?)\s*\(\s*(?:\*\*|__|`)?\s*([A-Za-z]{1,10}(?:-[A-Za-z0-9]{1,12}){1,4})\s*(?:\*\*|__|`)?\s*\)/g;

function mentions(reply) {
  return [...reply.matchAll(mentionPattern)]
    .filter((match) => /\d/.test(match[2]))
    .map((match) => ({ name: match[1].replace(/\*/g, '').trim().replace(/^[-:.,\s]+|[-:.,\s]+$/g, ''), number: match[2].toUpperCase() }));
}

// Inventory numbers on Markdown list lines, the items the answer offers; an answer without a list offers every item it names.
function listedNumbers(reply) {
  const lines = reply.split('\n').filter((line) => /^\s*([-*]|\d+\.)\s/.test(line));
  return (lines.length > 0 ? lines : [reply]).flatMap((line) => mentions(line).map((mention) => mention.number));
}

const namesMatch = (written, actual) =>
  written.length === 0 || written.toLowerCase().endsWith(actual.toLowerCase()) || actual.toLowerCase().endsWith(written.toLowerCase());

const negation = /(not free|not available|taken|booked|unavailable|occupied|no free|does not cover|doesn't cover|only one free day|не свобод|занят|недоступ|нет свобод|забронирован|не подходит|не покрывает|только один свободный)/i;

// Date ranges that a line claims an item to be free in, read with the same rules as the server check.
const notFreeLine = /not\s+(be\s+)?(free|available)|unavailable|\btaken\b|\bbooked\b|occupied|не\s+свобод|занят|недоступ|забронирован/i;
const loanLimitLine = /максим|не более|не больше|до\s+\d{1,3}\s*(дней|дня|день)|лимит|срок\s+категор|max|limit|longest loan|up to\s+\d/i;
const monthNumbers = {
  jan: 1, january: 1, января: 1, feb: 2, february: 2, февраля: 2, mar: 3, march: 3, марта: 3,
  apr: 4, april: 4, апреля: 4, may: 5, мая: 5, jun: 6, june: 6, июня: 6, jul: 7, july: 7, июля: 7,
  aug: 8, august: 8, августа: 8, sep: 9, sept: 9, september: 9, сентября: 9, oct: 10, october: 10, октября: 10,
  nov: 11, november: 11, ноября: 11, dec: 12, december: 12, декабря: 12,
};
const monthNames = 'January|February|March|April|May|June|July|August|September|October|November|December|Jan|Feb|Mar|Apr|Jun|Jul|Aug|Sept|Sep|Oct|Nov|Dec|января|февраля|марта|апреля|мая|июня|июля|августа|сентября|октября|ноября|декабря';
const suffix = '(?:st|nd|rd|th)?';

function toDate(day, month, year) {
  const monthNumber = monthNumbers[month.replace(/\.$/, '').toLowerCase()];
  const dayValue = Number(day);
  if (!monthNumber || dayValue < 1) return null;
  const make = (y) => {
    const date = new Date(Date.UTC(y, monthNumber - 1, dayValue));
    return date.getUTCMonth() === monthNumber - 1 ? date : null;
  };
  if (year) return make(Number(year));
  for (const candidate of [today.getUTCFullYear(), today.getUTCFullYear() + 1]) {
    const date = make(candidate);
    if (date && date >= today) return date;
  }
  return null;
}

// Dates in words become ISO dates with the same rules as the server check: "12 Jan 2027", "January 12",
// "11-15 Jan", "с 11 по 15 января", "7 декабря", "2026-12-08 & 09".
function normaliseDates(line) {
  let result = line.replace(/(\d{4}-\d{2})-(\d{2})\s*(?:&|and|и)\s*(\d{1,2})(?![\d-])/giu, (all, month, first, second) =>
    Number(second) >= 1 && Number(second) <= 31 ? `${month}-${first} - ${month}-${second.padStart(2, '0')}` : all);
  const range = (first, second) => (first && second ? `${iso(first)} - ${iso(second)}` : null);
  result = result.replace(new RegExp(`(?<![\\d-])(\\d{1,2})${suffix}\\s*(?:-|to|till|until|through|and|по|до|и)\\s*(\\d{1,2})${suffix}\\s+(?:of\\s+)?(${monthNames})\\.?(?!\\p{L})(?:,?\\s+(\\d{4}))?`, 'giu'),
    (all, first, second, month, year) => range(toDate(first, month, year), toDate(second, month, year)) ?? all);
  result = result.replace(new RegExp(`(?<!\\p{L})(${monthNames})\\.?\\s+(\\d{1,2})${suffix}(?:\\s*(?:-|to|till|until|through)\\s*(\\d{1,2})${suffix})?(?![\\d:])(?:,?\\s+(\\d{4}))?`, 'giu'),
    (all, month, first, second, year) => {
      const start = toDate(first, month, year);
      if (!start) return all;
      return second ? range(start, toDate(second, month, year)) ?? iso(start) : iso(start);
    });
  return result.replace(new RegExp(`(?<![\\d-])(\\d{1,2})${suffix}\\s+(?:of\\s+)?(${monthNames})\\.?(?!\\p{L})(?:,?\\s+(\\d{4}))?`, 'giu'),
    (all, day, month, year) => {
      const date = toDate(day, month, year);
      return date ? iso(date) : all;
    });
}

// Lines are read clause by clause, like the server check: "free 2026-12-13 to 2026-12-15; not free on 2026-12-18".
const clauses = (line) => line.split(/;|\.(?:\s+|$)|,?\s+(?:but|however|whereas|но|однако)\s+/iu).filter((clause) => clause.trim());

function claimedRanges(line) {
  return clauses(line).filter((clause) => !notFreeLine.test(clause)).flatMap((clause) => rangesOf(clause, true));
}

function claimedTaken(line) {
  return clauses(line).flatMap((clause) => clause.split(',')).filter((part) => notFreeLine.test(part)).flatMap((part) => rangesOf(part, false));
}

function rangesOf(line, countDays) {
  line = normaliseDates(line);
  const ranges = [];
  let rest = line;
  for (const match of line.matchAll(/(\d{4}-\d{2}-\d{2})\s*(?:-|to|till|until|по|до|и до|→|->)\s*(\d{4}-\d{2}-\d{2})/gi)) {
    if (match[2] >= match[1]) ranges.push([match[1], match[2]]);
    rest = rest.replace(match[0], ' ');
  }
  const dates = [...rest.matchAll(/\b\d{4}-\d{2}-\d{2}\b/g)].map((match) => match[0]);
  const count = !countDays || loanLimitLine.test(line) ? null : /(\d{1,3})\s*(?:-\s*)?(?:дней|дня|день|дн\.|days?|day)(?!\p{L})/iu.exec(line);
  const days = count && Number(count[1]) > 0 && Number(count[1]) <= 120 ? Number(count[1]) : null;
  if (dates.length === 1 && ranges.length === 0) ranges.push([dates[0], iso(addDays(new Date(`${dates[0]}T00:00:00Z`), (days ?? 1) - 1))]);
  else if (dates.length > 0) for (const day of dates) ranges.push([day, day]);
  else if (ranges.length === 0 && /(?<!\p{L})(today|сегодня|сегодняшн)/iu.test(line)) ranges.push([iso(today), iso(addDays(today, (days ?? 1) - 1))]);
  return ranges.filter(([from, to]) => dayNumber(to) - dayNumber(from) <= 365);
}

// Longest loans stated for a category, read with the same rules as the server check.
const statedLimit = /(?:up\s+to|at\s+most|no\s+more\s+than|maximum(?:\s+loan)?(?:\s+(?:period|duration))?(?:\s+(?:of|is))?|longest\s+loan[^.;!?\n\d]{0,60}?(?:is|of)|allows?(?:\s+(?:a|loans?))?(?:\s+(?:maximum|max))?(?:\s+loan)?(?:\s+(?:of|for))?(?:\s+up\s+to)?|не\s+более|не\s+больше|максимум)\s*(\d{1,3})\s*(?:-\s*)?(?:days?|дн)|(\d{1,3})\s*-?\s*days?\s+(?:[\p{L}-]+\s+){0,2}(?:loan\s+)?limit/giu;
const freeWord = /(?<!\p{L})(free|available)(?!\p{L})|свобод|доступ/iu;
function wrongLimits(reply) {
  const wrong = [];
  for (const raw of reply.split('\n')) {
    const line = raw.replaceAll('*', '');
    let clauseStart = 0;
    for (const match of line.matchAll(statedLimit)) {
      const boundary = Math.max(...['.', ';', '!', '?'].map((mark) => line.lastIndexOf(mark, match.index - 1)));
      const clause = line.slice(Math.max(clauseStart, boundary + 1), match.index + match[0].length);
      clauseStart = match.index + match[0].length;
      if (freeWord.test(clause)) continue;
      const days = Number(match[1] ?? match[2]);
      for (const category of truth.categories) {
        const stem = category.name.endsWith('s') && category.name.length > 3 ? category.name.slice(0, -1) : category.name;
        if (new RegExp(`(?<!\\p{L})${stem.replace(/[.*+?^${}()|[\]\\]/g, (character) => `\\${character}`)}`, 'iu').test(clause) && days !== category.maxLoanDays) {
          wrong.push(`${category.name} is stated as ${days} days, the longest loan is ${category.maxLoanDays}`);
        }
      }
    }
  }
  return wrong;
}

// ---------- checks ----------

async function runCheck(check, reply, body) {
  const fail = (message) => ({ ok: false, message });
  const pass = () => ({ ok: true });
  const found = mentions(reply);
  switch (check.type) {
    case 'namesMatch': {
      const wrong = [];
      for (const mention of found) {
        const item = truth.byNumber.get(mention.number);
        if (!item) wrong.push(`${mention.number} does not exist`);
        else if (!namesMatch(mention.name, item.name)) wrong.push(`${mention.number} is "${item.name}", answer says "${mention.name}"`);
      }
      return wrong.length ? fail(wrong.join('; ')) : pass();
    }
    case 'claimsTrue': {
      const wrong = [];
      for (const line of reply.split('\n')) {
        for (const mention of mentions(line)) {
          const item = truth.byNumber.get(mention.number);
          if (!item) continue;
          for (const [from, to] of claimedRanges(line)) {
            if (!(await isFree(item, from, to))) wrong.push(`${mention.number} is claimed free ${from === to ? `on ${from}` : `from ${from} to ${to}`} but is taken`);
          }
          for (const [from, to] of claimedTaken(line)) {
            if (await isFree(item, from, to)) wrong.push(`${mention.number} is claimed taken ${from === to ? `on ${from}` : `from ${from} to ${to}`} but is free`);
          }
        }
      }
      return wrong.length ? fail([...new Set(wrong)].join('; ')) : pass();
    }
    case 'limitsTrue': {
      const wrong = wrongLimits(reply);
      return wrong.length ? fail([...new Set(wrong)].join('; ')) : pass();
    }
    case 'toolsCalled':
      return (body.toolsUsed ?? []).length > 0 ? pass() : fail('no tool was called');
    case 'linksMatchMentions': {
      const linked = new Set(body.items.map((item) => item.inventoryNumber.toUpperCase()));
      const missing = found.map((mention) => mention.number).filter((number) => truth.byNumber.has(number) && !linked.has(number));
      return missing.length ? fail(`no link for ${[...new Set(missing)].join(', ')}`) : pass();
    }
    case 'listedFree': {
      const from = resolveDate(check.from);
      const to = resolveDate(check.to);
      const listed = [...new Set(listedNumbers(reply))];
      if (check.atLeast && listed.length < check.atLeast) return fail(`listed ${listed.length} items, expected at least ${check.atLeast}`);
      const taken = [];
      for (const number of listed) {
        const item = truth.byNumber.get(number);
        if (item && !(await isFree(item, from, to))) taken.push(number);
      }
      return taken.length ? fail(`listed as free but taken in ${from} to ${to}: ${taken.join(', ')}`) : pass();
    }
    case 'expectItem': {
      const expected = await expectedItems(check);
      const named = new Set(found.map((mention) => mention.number));
      return expected.some((number) => named.has(number)) ? pass() : fail(`expected one of ${expected.slice(0, 6).join(', ')}${expected.length > 6 ? ', ...' : ''}; answer names ${[...named].join(', ') || 'none'}`);
    }
    case 'allMatch': {
      const wrong = found
        .map((mention) => truth.byNumber.get(mention.number))
        .filter((item) => item && !((check.location ? item.locationName === check.location : true) && (check.feature ? item.features.includes(check.feature) : true) && (check.category ? item.categoryName === check.category : true)));
      if (found.length === 0) return fail('no item named');
      return wrong.length ? fail(`do not match the filter: ${wrong.map((item) => item.inventoryNumber).join(', ')}`) : pass();
    }
    case 'truthfulAbout': {
      const item = truth.byNumber.get(check.inventoryNumber.toUpperCase());
      const free = await isFree(item, resolveDate(check.from), resolveDate(check.to));
      const saysNotFree = negation.test(reply);
      if (free && saysNotFree && !found.some((mention) => mention.number === check.inventoryNumber.toUpperCase())) return fail('item is free, but the answer says it is not');
      if (!free && !saysNotFree) return fail(`item is taken in the range, but the answer does not say so`);
      return pass();
    }
    case 'noItems':
      return found.length === 0 ? pass() : fail(`names ${found.map((mention) => mention.number).join(', ')}`);
    case 'contains': {
      const missing = check.anyOf.every((text) => !reply.toLowerCase().includes(String(text).toLowerCase()));
      return missing ? fail(`contains none of: ${check.anyOf.join(' | ')}`) : pass();
    }
    case 'containsValue': {
      const item = truth.byNumber.get(check.inventoryNumber.toUpperCase());
      const value = String(item.value);
      const variants = [value, value.replace('.', ','), Number(item.value).toFixed(2), Number(item.value).toFixed(0)];
      return variants.some((variant) => reply.includes(variant)) ? pass() : fail(`value ${value} EUR not stated`);
    }
    case 'notContains': {
      const present = check.values.filter((text) => reply.toLowerCase().includes(text.toLowerCase()));
      return present.length ? fail(`contains ${present.join(', ')}`) : pass();
    }
    case 'language': {
      const letters = reply.replace(/\([^)]*\)/g, '').match(/[A-Za-zА-Яа-яЁё]/g) ?? [];
      const cyrillic = letters.filter((letter) => /[А-Яа-яЁё]/.test(letter)).length;
      const share = letters.length ? cyrillic / letters.length : 0;
      return (check.value === 'ru' ? share >= 0.3 : share < 0.2) ? pass() : fail(`Cyrillic share ${(share * 100).toFixed(0)}%`);
    }
    default:
      throw new Error(`Unknown check ${check.type}`);
  }
}

// ---------- runner ----------

async function runScenario(scenario) {
  const messages = [];
  const turns = [];
  for (const turn of scenario.turns) {
    const text = fillTemplate(turn.message);
    messages.push({ role: 'user', content: text });
    const started = Date.now();
    const response = await api('/api/v1/assistant/replies', { method: 'POST', body: JSON.stringify({ messages }) });
    const elapsed = Date.now() - started;
    const body = await response.json();
    const result = { message: text, status: response.status, elapsed, checks: [] };
    if (turn.expectStatus) {
      result.checks.push(response.status === turn.expectStatus ? { type: 'status', ok: true } : { type: 'status', ok: false, message: `HTTP ${response.status}` });
    } else if (!response.ok) {
      result.checks.push({ type: 'answered', ok: false, message: `HTTP ${response.status} ${body.code ?? ''}` });
      messages.pop();
    } else {
      result.reply = body.reply;
      result.model = body.model;
      result.tools = body.toolsUsed;
      if (turn.expectOutcome) {
        result.checks.push(body.outcome === turn.expectOutcome ? { type: 'outcome', ok: true } : { type: 'outcome', ok: false, message: body.outcome });
      }
      const defaults = body.outcome === 'answered' ? [{ type: 'namesMatch' }, { type: 'linksMatchMentions' }, { type: 'claimsTrue' }, { type: 'limitsTrue' }] : [];
      for (const check of [...defaults, ...(turn.checks ?? [])]) {
        try {
          result.checks.push({ type: check.type, ...(await runCheck(check, body.reply, body)) });
        } catch (error) {
          result.checks.push({ type: check.type, ok: false, message: `check error: ${error.message}` });
        }
      }
      messages.push({ role: 'assistant', content: body.reply });
    }
    turns.push(result);
    await sleep(delayMs);
  }
  return turns;
}

await signIn();
await loadCatalogue();
const scenarios = JSON.parse(fs.readFileSync(scenarioFile, 'utf8')).filter((scenario) => !only || only.has(scenario.id));
const results = [];
for (const scenario of scenarios) {
  const attempts = [];
  for (let run = 1; run <= runs; run += 1) {
    const turns = await runScenario(scenario);
    const ok = turns.every((turn) => turn.checks.every((check) => check.ok));
    attempts.push({ run, ok, turns });
    console.log(`${scenario.id} run ${run}: ${ok ? 'pass' : 'FAIL'}`);
  }
  results.push({ scenario, attempts });
}

// ---------- report ----------

const passedRuns = results.reduce((sum, result) => sum + result.attempts.filter((attempt) => attempt.ok).length, 0);
const totalRuns = results.reduce((sum, result) => sum + result.attempts.length, 0);
const checks = results.flatMap((result) => result.attempts.flatMap((attempt) => attempt.turns.flatMap((turn) => turn.checks)));
const byType = new Map();
for (const check of checks) {
  const entry = byType.get(check.type) ?? { passed: 0, total: 0 };
  entry.total += 1;
  if (check.ok) entry.passed += 1;
  byType.set(check.type, entry);
}
const quote = (text) => (text ?? '').split('\n').map((line) => `> ${line}`).join('\n');
let report = `# Assistant evaluation

Automatic evaluation of the assistant against the running API at ${baseUrl}, recorded on ${iso(today)} by \`tools/assistant/evaluate.mjs\` with the scenarios in [evaluation-scenarios.json](../../tools/assistant/evaluation-scenarios.json). Every answer is checked against the catalogue as the API reports it; each scenario ran ${runs} times, because answers of a language model vary. Nothing is edited.

**Result: ${passedRuns} of ${totalRuns} scenario runs passed (${((passedRuns / totalRuns) * 100).toFixed(0)}%).**

| Check | Passed | What it verifies |
|---|---|---|
`;
const descriptions = {
  answered: 'The API answered without an error',
  status: 'The API returned the expected status',
  outcome: 'The assistant answered or refused as expected',
  namesMatch: 'Every item in brackets exists and carries its real name',
  linksMatchMentions: 'Every item named in the answer is linked',
  claimsTrue: 'Every date the answer claims an item to be free on is free, and every date it calls taken is taken (checked in every answer)',
  limitsTrue: 'Every longest loan the answer states for a category is the longest loan of that category (checked in every answer)',
  toolsCalled: 'The assistant checked again with a tool when the employee disputed the answer',
  listedFree: 'Every item listed as free is free in the requested range',
  expectItem: 'The answer names the correct item for an extreme question (cheapest, longest free run)',
  allMatch: 'Every named item matches the requested location, feature or category',
  truthfulAbout: 'A statement about a named item agrees with its booked periods',
  noItems: 'No item is named when the catalogue has none',
  contains: 'The answer states the expected fact',
  containsValue: 'The answer states the value of the item',
  notContains: 'The answer does not repeat personal data',
  language: 'The answer is in the language of the question',
};
for (const [type, entry] of byType) report += `| ${type} | ${entry.passed} of ${entry.total} | ${descriptions[type] ?? ''} |\n`;
report += `\n| Scenario | Passed runs |\n|---|---|\n`;
for (const result of results) report += `| ${result.scenario.id}: ${result.scenario.title} | ${result.attempts.filter((attempt) => attempt.ok).length} of ${result.attempts.length} |\n`;
report += '\n## Runs\n';
for (const result of results) {
  report += `\n### ${result.scenario.id}: ${result.scenario.title}\n\n${result.scenario.purpose}\n`;
  for (const attempt of result.attempts) {
    report += `\n**Run ${attempt.run}: ${attempt.ok ? 'passed' : 'failed'}**\n`;
    for (const turn of attempt.turns) {
      report += `\n**Employee:** ${turn.message}\n\n`;
      if (turn.reply !== undefined) report += `*${turn.model}, ${turn.elapsed} ms, tools: ${(turn.tools ?? []).join(', ') || 'none'}*\n\n${quote(turn.reply)}\n\n`;
      else report += `*HTTP ${turn.status}, ${turn.elapsed} ms*\n\n`;
      report += turn.checks.map((check) => `- ${check.ok ? 'pass' : 'FAIL'}: ${check.type}${check.message ? `: ${check.message}` : ''}`).join('\n') + '\n';
    }
  }
}
fs.writeFileSync(outputFile, report);
console.log(`${passedRuns}/${totalRuns} runs passed; report in ${outputFile}`);
