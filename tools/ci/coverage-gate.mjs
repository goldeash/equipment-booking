// Fails when the line coverage of the business logic is below the threshold. Reads Summary.json
// written by ReportGenerator (report type JsonSummary). No dependencies.
//   node tools/ci/coverage-gate.mjs <Summary.json> <minimum line coverage in percent>

import fs from 'node:fs';

const [summaryPath, minimumText] = process.argv.slice(2);
const minimum = Number(minimumText);
if (!summaryPath || Number.isNaN(minimum)) {
  console.error('Usage: node tools/ci/coverage-gate.mjs <Summary.json> <minimum percent>');
  process.exit(2);
}

const summary = JSON.parse(fs.readFileSync(summaryPath, 'utf8')).summary;
const lineCoverage = Number(summary.linecoverage);
const message = `Line coverage of the business logic: ${lineCoverage.toFixed(1)}% (minimum ${minimum}%), ${summary.coveredlines} of ${summary.coverablelines} lines.`;
console.log(message);
if (process.env.GITHUB_STEP_SUMMARY) fs.appendFileSync(process.env.GITHUB_STEP_SUMMARY, `**${message}**\n\n`);

if (lineCoverage < minimum) {
  console.error(`::error::Line coverage ${lineCoverage.toFixed(1)}% is below the minimum of ${minimum}%.`);
  process.exit(1);
}
