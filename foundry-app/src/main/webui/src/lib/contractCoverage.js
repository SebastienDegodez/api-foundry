// The coverage of each contract by its traffic (E2.18), as the Contract vs
// traffic screen (zone 3) and the Overview (zone 6) show it: one row per
// finding, from GET /api/traffic/coverage. No figure is computed here that the
// resource does not give; an operation nobody called is never reported (E2.10).

export const COVERAGE = '/api/traffic/coverage';

// The rows of every contract: its undocumented operations, then its
// undocumented parameters, then the operations nobody called.
export function coverageRows(coverage) {
  return (coverage?.apis ?? []).flatMap(api => {
    const name = `${api.apiName} ${api.apiVersion}`;
    return [
      ...api.undocumented.map(operation => ({ kind: 'undocumented', api: name, apiName: api.apiName,
        apiVersion: api.apiVersion, operation: `${operation.method} ${operation.pattern}`, ...operation })),
      ...api.parameters.map(parameter => ({ kind: 'parameter', api: name, ...parameter })),
      ...api.unobserved.map(unobserved => ({ kind: 'unobserved', api: name, ...unobserved }))
    ];
  });
}

// What a row says, in the person's language.
export function findingText(label, row, days) {
  if (row.kind === 'undocumented') {
    return row.calls === 1 ? label('ui.coverage.traffic.operation.one')
      : label('ui.coverage.traffic.operation.many', row.calls);
  }
  if (row.kind === 'parameter') {
    return label(row.of === 1 ? 'ui.coverage.traffic.parameter.one' : 'ui.coverage.traffic.parameter.many',
      row.name, row.calls, row.of);
  }
  return label('ui.coverage.traffic.unobserved', days);
}

export function impactText(label, row) {
  return label(row.kind === 'unobserved' ? 'ui.coverage.traffic.notReported' : 'ui.coverage.traffic.nonBreaking');
}

// What was not listed, one line per kind, singular or plural.
export function omittedLines(label, coverage) {
  return (coverage?.apis ?? []).flatMap(api => api.omitted.map(omitted => ({
    key: `${api.apiName} ${api.apiVersion} ${omitted.kind}`,
    text: label(`ui.coverage.traffic.omitted.${omitted.kind}.${omitted.count === 1 ? 'one' : 'many'}`,
      omitted.count, `${api.apiName} ${api.apiVersion}`)
  })));
}

// The OpenAPI path item to add for an undocumented operation: its path
// parameters, each a required string. Every name and path is written as a
// JSON string, which YAML reads as written. Foundry never writes it.
export function additionSnippet(row) {
  const lines = ['paths:', `  ${JSON.stringify(row.pattern)}:`, `    ${row.method.toLowerCase()}:`];
  if (row.parameters.length > 0) {
    lines.push('      parameters:');
    row.parameters.forEach(name => lines.push(`        - name: ${JSON.stringify(name)}`, '          in: path',
      '          required: true', '          schema:', '            type: string'));
  }
  lines.push('      responses:', '        "200":', '          description: Observed response');
  return lines.join('\n');
}
