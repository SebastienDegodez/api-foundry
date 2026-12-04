<script>
  // The coverage of each contract by its traffic (PRD §19, Contract vs traffic,
  // zone 3; Overview, zone 6; E2.18): what the contracts do not document, with
  // its calls, and what nobody called over the window, never reported (E2.10).
  // Compact on the Overview: no status, no action. « Propose the addition »
  // shows the path item to add; Foundry writes nothing. Read only, from
  // GET /api/traffic/coverage.
  import { tick } from 'svelte';
  import { additionSnippet, coverageRows, findingText, impactText, omittedLines } from '../../lib/contractCoverage.js';

  let { coverage, label, compact = false } = $props();

  let rows = $derived(coverageRows(coverage));
  let omitted = $derived(omittedLines(label, coverage));
  let shown = $state(null);
  let snippet = $state(null);

  async function propose(row) {
    const key = `${row.api} ${row.operation}`;
    shown = shown === key ? null : key;
    await tick();
    snippet?.focus();
  }
</script>

{#if rows.length > 0}
  <table class="coverage-table">
    <thead>
      <tr>
        <th scope="col">{label('ui.overview.column.api')}</th>
        <th scope="col">{label('ui.overview.column.operation')}</th>
        <th scope="col">{label('ui.overview.column.finding')}</th>
        <th scope="col">{label('ui.overview.column.impact')}</th>
        {#if !compact}
          <th scope="col">{label('ui.coverage.traffic.status')}</th>
          <th scope="col"><span class="hidden">{label('ui.coverage.traffic.propose')}</span></th>
        {/if}
      </tr>
    </thead>
    <tbody>
      {#each rows as row (`${row.kind} ${row.api} ${row.operation} ${row.name ?? ''}`)}
        <tr data-kind={row.kind}>
          <td><span class="api">{row.api}</span></td>
          <td><code class="operation">{#each row.operation.split('/') as part, index (index)}{#if index > 0}<wbr
                />/{/if}{part}{/each}</code></td>
          <td class="finding">{findingText(label, row, coverage.windowDays)}</td>
          <td class="impact {row.kind === 'unobserved' ? 'quiet' : 'non-breaking'}">{impactText(label, row)}</td>
          {#if !compact}
            <td class="status">{row.kind === 'unobserved' ? label('ui.coverage.traffic.noTraffic')
              : row.status === 'proposed' ? label('ui.coverage.traffic.toConfirm') : ''}</td>
            <td class="actions">
              {#if row.kind === 'undocumented'}
                <button type="button" class="link" aria-expanded={shown === `${row.api} ${row.operation}`}
                  aria-label={label('ui.coverage.traffic.proposeOf', row.operation)}
                  onclick={() => propose(row)}>{label('ui.coverage.traffic.propose')}</button>
              {/if}
            </td>
          {/if}
        </tr>
        {#if !compact && row.kind === 'undocumented' && shown === `${row.api} ${row.operation}`}
          <tr class="addition">
            <td colspan="6">
              <pre id="addition-snippet" tabindex="-1" bind:this={snippet}><code>{additionSnippet(row)}</code></pre>
              <p class="hint">{label('ui.coverage.traffic.additionHint', row.api)}</p>
            </td>
          </tr>
        {/if}
      {/each}
    </tbody>
  </table>
  {#each omitted as line (line.key)}
    <p class="omitted">{line.text}</p>
  {/each}
{:else if coverage}
  <p class="empty">{label('ui.coverage.traffic.none')}</p>
{/if}

<style>
  table {
    width: 100%;
    border-collapse: collapse;
  }
  th {
    text-align: left;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0.6em 0.75em;
    border-bottom: 1px solid var(--line);
  }
  td {
    padding: 0.7em 0.75em;
    border-bottom: 1px solid var(--line);
    vertical-align: top;
  }
  code, pre {
    font-family: var(--mono);
    font-size: 0.9em;
  }
  .operation {
    overflow-wrap: break-word;
  }
  .impact {
    white-space: nowrap;
  }
  .api {
    font-family: var(--mono);
    font-size: 0.85em;
    background: var(--soft);
    border: 1px solid var(--line);
    border-radius: 4px;
    padding: 0.15em 0.45em;
    white-space: nowrap;
  }
  .impact.non-breaking {
    color: var(--ai);
    font-weight: 600;
  }
  .impact.non-breaking::before {
    content: '! ';
  }
  .impact.quiet, .status, .omitted, .empty, .hint {
    color: var(--muted);
  }
  .omitted, .hint {
    font-size: 0.85em;
    margin: 0.5em 0 0;
  }
  .actions {
    text-align: right;
    white-space: nowrap;
  }
  button.link {
    font: inherit;
    font-weight: 600;
    font-size: 0.85em;
    color: var(--primary);
    background: none;
    border: none;
    padding: 0.35em 0.5em;
    cursor: pointer;
    text-decoration: underline;
  }
  .addition pre {
    background: var(--soft);
    border: 1px solid var(--line);
    border-radius: 4px;
    padding: 0.75em 1em;
    margin: 0 0 0.4em;
    overflow-x: auto;
  }
  .hidden {
    position: absolute;
    width: 1px;
    height: 1px;
    overflow: hidden;
    clip: rect(0 0 0 0);
  }
</style>
