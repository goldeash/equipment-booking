// Measures NFR-01 (95% of catalogue and booking operations within 1 s at 50 concurrent users) and KPI-4
// (no overlapping booking is accepted, also for simultaneous requests) against a running API with the demo data.
// The booking phases create bookings, so the script refuses to run against production.
// All virtual users share one address, so the API runs with a raised limit (RateLimiting__GlobalPermitsPerMinute=1000000).
//   EB_API_URL=http://localhost:8080 EB_PASSWORD=... EB_USERS=50 EB_SECONDS=60 node tools/measurements/load-test.mjs <result.json>

import fs from 'node:fs';

const baseUrl = (process.env.EB_API_URL ?? 'http://localhost:8080').replace(/\/$/, '');
const password = process.env.EB_PASSWORD;
const users = Number(process.env.EB_USERS ?? 50);
const seconds = Number(process.env.EB_SECONDS ?? 60);
const outputFile = process.argv[2];
if (!password || !outputFile) {
  console.error('Usage: EB_PASSWORD=... node tools/measurements/load-test.mjs <result.json>');
  process.exit(2);
}
if (/onrender\.com/.test(baseUrl)) {
  console.error('This script creates bookings and must not run against production.');
  process.exit(2);
}

const session = await fetch(`${baseUrl}/api/v1/auth/sessions`, {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({ email: 'employee@company.example', password }),
});
const headers = { Authorization: `Bearer ${(await session.json()).accessToken}` };

const items = [];
for (let page = 1; ; page += 1) {
  const result = await (await fetch(`${baseUrl}/api/v1/equipment?pageSize=100&page=${page}`, { headers })).json();
  items.push(...result.items);
  if (page >= result.totalPages) break;
}
const categories = await (await fetch(`${baseUrl}/api/v1/categories`, { headers })).json();
const keywords = ['camera', 'laptop', 'monitor', 'projector', 'headset', 'microphone', 'tablet', 'canon', 'dell', 'hdmi'];
const today = new Date();
const iso = (date) => date.toISOString().slice(0, 10);
const addDays = (date, days) => new Date(date.getTime() + days * 86400000);
const pick = (list) => list[Math.floor(Math.random() * list.length)];

function percentile(values, p) {
  const sorted = [...values].sort((a, b) => a - b);
  return sorted.length === 0 ? null : sorted[Math.min(sorted.length - 1, Math.ceil((p / 100) * sorted.length) - 1)];
}

function summarise(samples) {
  const byKind = {};
  for (const sample of samples) (byKind[sample.kind] ??= []).push(sample);
  const describe = (rows) => {
    const times = rows.map((row) => row.ms);
    return {
      requests: rows.length,
      errors: rows.filter((row) => row.status >= 500 || row.status === 0).length,
      p50: percentile(times, 50),
      p95: percentile(times, 95),
      p99: percentile(times, 99),
      max: times.reduce((largest, time) => Math.max(largest, time), 0),
      withinOneSecond: rows.filter((row) => row.ms <= 1000).length / rows.length,
    };
  };
  return { all: describe(samples), ...Object.fromEntries(Object.entries(byKind).map(([kind, rows]) => [kind, describe(rows)])) };
}

async function timed(kind, path, init) {
  const started = performance.now();
  let status = 0;
  try {
    const response = await fetch(`${baseUrl}${path}`, init ?? { headers });
    status = response.status;
    await response.arrayBuffer();
  } catch {
    status = 0;
  }
  return { kind, status, ms: Math.round(performance.now() - started) };
}

// Phase 1: read operations of the catalogue by many users at once.
const readSamples = [];
const deadline = Date.now() + seconds * 1000;
async function virtualUser() {
  while (Date.now() < deadline) {
    const roll = Math.random();
    const from = iso(addDays(today, 7 + Math.floor(Math.random() * 30)));
    const to = iso(addDays(new Date(`${from}T00:00:00Z`), 2));
    if (roll < 0.4) readSamples.push(await timed('search', `/api/v1/equipment?q=${pick(keywords)}&availableFrom=${from}&availableTo=${to}&pageSize=20`));
    else if (roll < 0.6) readSamples.push(await timed('search', `/api/v1/equipment?categoryId=${pick(categories).id}&pageSize=20`));
    else if (roll < 0.8) readSamples.push(await timed('item', `/api/v1/equipment/${pick(items).id}`));
    else readSamples.push(await timed('bookedPeriods', `/api/v1/equipment/${pick(items).id}/booked-periods?from=${from}&to=${iso(addDays(today, 120))}`));
  }
}
console.log(`Phase 1: ${users} users for ${seconds} s`);
await Promise.all(Array.from({ length: users }, virtualUser));

// Phase 2: one booking request from each user at the same moment, each for another item. Items whose fixed
// checks route them to a manager are used, so the phase measures the booking path without the language model.
const threshold = Number(process.env.EB_THRESHOLD ?? 500);
const candidates = items.filter((item) => item.status === 'available' && item.value >= threshold);
const routedItems = candidates.slice(0, users);

// Warm-up: a few sequential bookings of other items, so the burst measures a running service and not the first
// compilation of the booking path after a restart. Their times are reported separately.
const warmupStart = iso(addDays(today, 140));
const warmupEnd = iso(addDays(new Date(`${warmupStart}T00:00:00Z`), 1));
const warmupSamples = [];
for (const item of candidates.slice(users, users + 5)) {
  warmupSamples.push(await timed('warmupBooking', '/api/v1/bookings', {
    method: 'POST',
    headers: { ...headers, 'Content-Type': 'application/json' },
    body: JSON.stringify({ equipmentItemId: item.id, startDate: warmupStart, endDate: warmupEnd, purpose: 'Warm-up of the booking service' }),
  }));
}
console.log(`Warm-up: ${warmupSamples.length} sequential bookings`);
const bookingStart = iso(addDays(today, 150 + Math.floor(Math.random() * 20)));
const bookingEnd = iso(addDays(new Date(`${bookingStart}T00:00:00Z`), 1));
console.log(`Phase 2: ${routedItems.length} simultaneous booking requests`);
const bookingSamples = await Promise.all(routedItems.map((item) => timed('createBooking', '/api/v1/bookings', {
  method: 'POST',
  headers: { ...headers, 'Content-Type': 'application/json' },
  body: JSON.stringify({ equipmentItemId: item.id, startDate: bookingStart, endDate: bookingEnd, purpose: 'Load test of the booking service' }),
})));

// Phase 3: 20 simultaneous requests for the same item and the same days; only one may be accepted (KPI-4).
const contested = items.find((item) => item.status === 'available' && item.value >= threshold && !routedItems.slice(0, -1).includes(item)) ?? routedItems.at(-1);
const contestStart = iso(addDays(today, 175 + Math.floor(Math.random() * 20)));
const contestEnd = iso(addDays(new Date(`${contestStart}T00:00:00Z`), 2));
console.log(`Phase 3: 20 simultaneous requests for ${contested.inventoryNumber} ${contestStart} to ${contestEnd}`);
const contestSamples = await Promise.all(Array.from({ length: 20 }, () => timed('contested', '/api/v1/bookings', {
  method: 'POST',
  headers: { ...headers, 'Content-Type': 'application/json' },
  body: JSON.stringify({ equipmentItemId: contested.id, startDate: contestStart, endDate: contestEnd, purpose: 'Concurrency test of the overlap rule' }),
})));
const statusCounts = (rows) => rows.reduce((counts, row) => ({ ...counts, [row.status]: (counts[row.status] ?? 0) + 1 }), {});

const result = {
  measuredAt: new Date().toISOString(),
  api: baseUrl,
  users,
  seconds,
  reads: summarise(readSamples),
  readThroughputPerSecond: Math.round(readSamples.length / seconds),
  warmup: { ...summarise(warmupSamples).all, statuses: statusCounts(warmupSamples) },
  bookings: { ...summarise(bookingSamples).all, statuses: statusCounts(bookingSamples) },
  contested: { item: contested.inventoryNumber, start: contestStart, end: contestEnd, statuses: statusCounts(contestSamples), accepted: contestSamples.filter((row) => row.status === 201).length },
};
fs.writeFileSync(outputFile, JSON.stringify(result, null, 2));
console.log(JSON.stringify(result, null, 2));
