// Generates the Markdown API reference (docs/api/reference) from the OpenAPI specification, so the
// reference always matches the API. No dependencies; run from the repository root with:
//   node tools/openapi/generate-reference.mjs

import fs from 'node:fs';
import path from 'node:path';

const specPath = 'docs/api/schemas/openapi.json';
const outDir = 'docs/api/reference';
const spec = JSON.parse(fs.readFileSync(specPath, 'utf8'));
const methods = ['get', 'post', 'put', 'patch', 'delete'];

// GitHub heading anchors: lower case, punctuation removed, each space replaced by a hyphen.
const slug = (text) => text.toLowerCase().replace(/[^a-z0-9 _-]/g, '').replace(/ /g, '-');
const refName = (ref) => ref.split('/').pop();
const cell = (text) => (text ?? '').replace(/\|/g, '\\|').replace(/\n+/g, ' ');
const json = (value) => ['```json', JSON.stringify(value, null, 2), '```'].join('\n');

function typeOf(schema) {
  if (!schema) return '';
  if (schema.$ref) return `[${refName(schema.$ref)}](models.md#${slug(refName(schema.$ref))})`;
  for (const key of ['oneOf', 'anyOf', 'allOf']) {
    if (schema[key]) {
      const parts = schema[key].filter((part) => part.type !== 'null').map(typeOf);
      const nullable = schema[key].some((part) => part.type === 'null');
      return parts.join(' or ') + (nullable ? ', nullable' : '');
    }
  }
  const types = [].concat(schema.type ?? []);
  const nullable = types.includes('null');
  const main = types.filter((type) => type !== 'null');
  let text;
  if (main.includes('array')) text = `array of ${typeOf(schema.items)}`;
  else if (main.includes('object') && schema.additionalProperties) text = `map of ${typeOf(schema.additionalProperties)}`;
  else text = main.join(' or ') + (schema.format ? ` (${schema.format})` : '');
  return text + (nullable ? ', nullable' : '');
}

function exampleOf(schema) {
  if (!schema) return undefined;
  if (schema.examples) return schema.examples[0];
  if (schema.example !== undefined) return schema.example;
  if (schema.$ref) return exampleOf(spec.components.schemas[refName(schema.$ref)]);
  if (schema.type === 'array' && schema.items) {
    const item = exampleOf(schema.items);
    return item === undefined ? undefined : [item];
  }
  return undefined;
}

function renderOperation(method, route, operation) {
  const lines = [`## ${method.toUpperCase()} ${route}`, '', `**${operation.summary ?? ''}**`, ''];
  if (operation.description) lines.push(operation.description, '');

  const parameters = operation.parameters ?? [];
  if (parameters.length) {
    lines.push('### Parameters', '', '| Name | In | Type | Required | Description |', '|---|---|---|---|---|');
    for (const parameter of parameters) {
      lines.push(`| ${parameter.name} | ${parameter.in} | ${typeOf(parameter.schema)} | ${parameter.required ? 'yes' : 'no'} | ${cell(parameter.description)} |`);
    }
    lines.push('');
  }

  const body = operation.requestBody?.content?.['application/json'];
  if (body) {
    lines.push('### Request body', '', `Content type \`application/json\`, model ${typeOf(body.schema)}.`, '');
    const example = exampleOf(body.schema);
    if (example !== undefined) lines.push('Example:', '', json(example), '');
  }

  lines.push('### Responses', '', '| Status | Description |', '|---|---|');
  for (const [status, response] of Object.entries(operation.responses ?? {})) {
    const media = Object.entries(response.content ?? {})[0];
    const model = media && !status.startsWith('4') && !status.startsWith('5') ? `. Model ${typeOf(media[1].schema)}.` : '';
    const description = (response.description ?? '').replace(/\n+- /g, '<br>- ');
    lines.push(`| ${status} | ${cell(description)}${model} |`);
  }
  lines.push('');

  for (const [status, response] of Object.entries(operation.responses ?? {})) {
    const media = Object.entries(response.content ?? {})[0];
    if (!media) continue;
    const [contentType, content] = media;
    if (content.examples) {
      for (const [code, example] of Object.entries(content.examples)) {
        lines.push(`<details><summary>${status} ${code}</summary>`, '', `Content type \`${contentType}\`:`, '', json(example.value), '', '</details>', '');
      }
    } else {
      const example = exampleOf(content.schema);
      if (example !== undefined) lines.push(`Example response ${status} (\`${contentType}\`):`, '', json(example), '');
    }
  }
  return lines.join('\n');
}

function renderModel(name, schema) {
  const lines = [`## ${name}`, ''];
  if (schema.description) lines.push(schema.description, '');
  const required = new Set(schema.required ?? []);
  const properties = Object.entries(schema.properties ?? {});
  if (properties.length) {
    lines.push('| Property | Type | Required | Description |', '|---|---|---|---|');
    for (const [property, definition] of properties) {
      const description = definition.description ?? definition.oneOf?.find((part) => part.description)?.description ?? '';
      const allowed = definition.enum ? ` Allowed values: ${definition.enum.map((value) => `\`${value}\``).join(', ')}.` : '';
      lines.push(`| ${property} | ${typeOf(definition)} | ${required.has(property) ? 'yes' : 'no'} | ${cell(description + allowed)} |`);
    }
    lines.push('');
  }
  const example = exampleOf(schema);
  if (example !== undefined) lines.push('Example:', '', json(example), '');
  return lines.join('\n');
}

fs.mkdirSync(outDir, { recursive: true });
for (const file of fs.readdirSync(outDir)) {
  if (file.endsWith('.md')) fs.rmSync(path.join(outDir, file));
}

const header = '<!-- Generated from docs/api/schemas/openapi.json by tools/openapi/generate-reference.mjs; do not edit by hand. -->';
const byTag = new Map();
for (const [route, item] of Object.entries(spec.paths)) {
  for (const method of methods) {
    const operation = item[method];
    if (!operation) continue;
    const tag = operation.tags?.[0] ?? 'Other';
    if (!byTag.has(tag)) byTag.set(tag, []);
    byTag.get(tag).push({ method, route, operation });
  }
}

const index = [header, '', '# API reference', '', `${spec.info.title} ${spec.info.version}. Base path \`/api/v1\`; every operation below lists its parameters, request and response examples, status codes and error codes. Models are described in [models.md](models.md).`, '', '| Resource | Description | Operations |', '|---|---|---|'];
for (const tag of spec.tags ?? []) {
  const operations = byTag.get(tag.name) ?? [];
  const file = `${tag.name.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/(^-|-$)/g, '')}.md`;
  const content = [header, '', `# ${tag.name}`, '', tag.description ?? '', '', ...operations.map(({ method, route }) => `- [${method.toUpperCase()} ${route}](#${slug(`${method} ${route}`)})`), '', ...operations.map(({ method, route, operation }) => renderOperation(method, route, operation))];
  fs.writeFileSync(path.join(outDir, file), content.join('\n').replace(/\n{3,}/g, '\n\n'));
  index.push(`| [${tag.name}](${file}) | ${cell(tag.description)} | ${operations.length} |`);
}
fs.writeFileSync(path.join(outDir, 'README.md'), index.join('\n') + '\n');

const models = [header, '', '# Models', '', 'Request and response models of the API with the meaning, type and constraints of every property.', ''];
for (const [name, schema] of Object.entries(spec.components.schemas).sort(([a], [b]) => a.localeCompare(b))) {
  models.push(renderModel(name, schema));
}
fs.writeFileSync(path.join(outDir, 'models.md'), models.join('\n').replace(/\n{3,}/g, '\n\n'));
console.log(`Generated ${byTag.size} resource pages and ${Object.keys(spec.components.schemas).length} models in ${outDir}.`);
