// Writes a Markdown table with the number of tests per test suite to the GitHub job summary.
// Reads xUnit TRX files (backend) or JUnit XML files (frontend). No dependencies.
//   node tools/ci/test-summary.mjs <trx|junit> <directory> <title>

import fs from 'node:fs';
import path from 'node:path';

const [format, directory, title] = process.argv.slice(2);
if (!['trx', 'junit'].includes(format) || !directory || !title) {
  console.error('Usage: node tools/ci/test-summary.mjs <trx|junit> <directory> <title>');
  process.exit(2);
}

const files = [];
const walk = (dir) => {
  if (!fs.existsSync(dir)) return;
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) walk(full);
    else if (entry.name.endsWith(format === 'trx' ? '.trx' : '.xml')) files.push(full);
  }
};
walk(directory);

const attribute = (tag, name) => Number(new RegExp(`\\b${name}="(\\d+)"`).exec(tag)?.[1] ?? 0);

const rows = files.map((file) => {
  const xml = fs.readFileSync(file, 'utf8');
  if (format === 'trx') {
    const counters = /<Counters [^>]*>/.exec(xml)?.[0] ?? '';
    const codeBase = /codeBase="([^"]+)"/.exec(xml)?.[1] ?? file;
    const total = attribute(counters, 'total');
    const passed = attribute(counters, 'passed');
    const failed = attribute(counters, 'failed') + attribute(counters, 'error');
    return { suite: path.basename(codeBase).replace(/\.dll$/, ''), total, passed, failed, skipped: total - passed - failed };
  }
  const suites = /<testsuites [^>]*>/.exec(xml)?.[0] ?? '';
  const total = attribute(suites, 'tests');
  const failed = attribute(suites, 'failures') + attribute(suites, 'errors');
  const skipped = (xml.match(/<skipped\b/g) ?? []).length;
  return { suite: path.basename(file, '.xml'), total, passed: total - failed - skipped, failed, skipped };
});

const sum = (key) => rows.reduce((total, row) => total + row[key], 0);
const lines = [
  `### ${title}`,
  '',
  '| Suite | Total | Passed | Failed | Skipped |',
  '|---|---:|---:|---:|---:|',
  ...rows.map((row) => `| ${row.suite} | ${row.total} | ${row.passed} | ${row.failed} | ${row.skipped} |`),
  `| **All** | **${sum('total')}** | **${sum('passed')}** | **${sum('failed')}** | **${sum('skipped')}** |`,
  '',
];
const markdown = lines.join('\n');
console.log(markdown);
if (process.env.GITHUB_STEP_SUMMARY) fs.appendFileSync(process.env.GITHUB_STEP_SUMMARY, markdown + '\n');

if (rows.length === 0) {
  console.error(`No ${format} reports found in ${directory}.`);
  process.exit(1);
}
