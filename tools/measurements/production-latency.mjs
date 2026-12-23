// Measures the response time of read operations on the deployed system, one request at a time and below the
// rate limit of the API, so that the result shows the latency a single user sees. It changes no data.
//   EB_API_URL=https://equipment-booking-56wo.onrender.com EB_PASSWORD=... EB_REQUESTS=120 node tools/measurements/production-latency.mjs <result.json>

import fs from 'node:fs';

const baseUrl = (process.env.EB_API_URL ?? 'https://equipment-booking-56wo.onrender.com').replace(/\/$/, '');
const password = process.env.EB_PASSWORD;
const requests = Number(process.env.EB_REQUESTS ?? 120);
const outputFile = process.argv[2];
if (!password || !outputFile) {
  console.error('Usage: EB_PASSWORD=... node tools/measurements/production-latency.mjs <result.json>');
  process.exit(2);
}

const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));
const session = await fetch(`${baseUrl}/api/v1/auth/sessions`, {
  method: 'POST',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify({ email: 'employee@company.example', password }),
});
const headers = { Authorization: `Bearer ${(await session.json()).accessToken}` };
const first = await (await fetch(`${baseUrl}/api/v1/equipment?pageSize=100`, { headers })).json();
const ids = first.items.map((item) => item.id);
const keywords = ['camera', 'laptop', 'monitor', 'projector', 'headset', 'microphone'];
const iso = (days) => new Date(Date.now() + days * 86400000).toISOString().slice(0, 10);

const samples = [];
for (let index = 0; index < requests; index += 1) {
  const kind = ['search', 'item', 'bookedPeriods'][index % 3];
  const path = kind === 'search'
    ? `/api/v1/equipment?q=${keywords[index % keywords.length]}&availableFrom=${iso(10)}&availableTo=${iso(12)}&pageSize=20`
    : kind === 'item'
      ? `/api/v1/equipment/${ids[index % ids.length]}`
      : `/api/v1/equipment/${ids[index % ids.length]}/booked-periods?from=${iso(0)}&to=${iso(119)}`;
  const started = performance.now();
  const response = await fetch(`${baseUrl}${path}`, { headers });
  await response.arrayBuffer();
  samples.push({ kind, status: response.status, ms: Math.round(performance.now() - started) });
  await sleep(350);
}

const times = samples.map((sample) => sample.ms).sort((a, b) => a - b);
const at = (p) => times[Math.min(times.length - 1, Math.ceil((p / 100) * times.length) - 1)];
const result = {
  measuredAt: new Date().toISOString(),
  api: baseUrl,
  requests: samples.length,
  errors: samples.filter((sample) => sample.status !== 200).length,
  p50: at(50),
  p95: at(95),
  max: times.at(-1),
  withinOneSecond: samples.filter((sample) => sample.ms <= 1000).length / samples.length,
};
fs.writeFileSync(outputFile, JSON.stringify(result, null, 2));
console.log(JSON.stringify(result, null, 2));
