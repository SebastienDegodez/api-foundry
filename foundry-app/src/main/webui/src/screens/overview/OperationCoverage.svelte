<script>
  // Coverage by operation (E5.2): each operation of the contract with the
  // techniques of its examples that would leave, flagged « no error case » when
  // no error example covers it; the summary reads as the CLI report's (E1.6).
  import { techniqueLabel } from '../../lib/labels.js';

  let { label, labels, coverage, empty = undefined } = $props();
</script>

<section class="zone operations" aria-labelledby="operations-coverage-title">
  <header>
    <h3 id="operations-coverage-title">{label('ui.coverage.byOperation')}</h3>
    {#if coverage}
      <p id="coverage-summary" class="summary">
        {label('ui.coverage.summary', coverage.withNominal, coverage.operationCount, coverage.withError)}
      </p>
    {/if}
  </header>
  {#if coverage}
    <table>
      <thead>
        <tr>
          <th scope="col">{label('ui.coverage.operation')}</th>
          <th scope="col">{label('ui.coverage.techniques')}</th>
          <th scope="col">{label('ui.coverage.errorCase')}</th>
        </tr>
      </thead>
      <tbody>
        {#each coverage.operations as operation (operation.operation)}
          <tr>
            <td class="operation">{operation.operation}</td>
            <td>
              {#each operation.techniques as technique (technique)}
                <span class="technique">{techniqueLabel(labels, technique)}</span>
              {:else}
                <span class="none">{label('ui.coverage.noExample')}</span>
              {/each}
            </td>
            <td>
              {#if operation.errorCase}
                <span class="covered">✓ {label('ui.coverage.withErrorCase')}</span>
              {:else}
                <span class="flag">{label('ui.coverage.noErrorCase')}</span>
              {/if}
            </td>
          </tr>
        {/each}
      </tbody>
    </table>
  {:else if empty}
    <p class="hint">{empty}</p>
  {/if}
</section>

<style>
  .hint {
    margin: 0;
    color: var(--muted);
    font-size: 0.85em;
  }
  .operations {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 1.25em;
    overflow-x: auto;
  }
  header {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5em 1em;
    align-items: baseline;
    justify-content: space-between;
    margin-bottom: 1em;
  }
  h3 {
    margin: 0;
    font-size: 1.3em;
    font-weight: 600;
  }
  .summary {
    margin: 0;
    font-size: 0.8em;
    color: var(--muted);
    border: 1px solid var(--line);
    border-radius: 999px;
    padding: 0.15em 0.7em;
  }
  table {
    width: 100%;
    border-collapse: collapse;
  }
  th {
    text-align: left;
    font-size: 0.72em;
    font-weight: 600;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0 0.75em 0.6em 0;
    border-bottom: 1px solid var(--line);
  }
  td {
    padding: 0.85em 0.75em 0.85em 0;
    border-bottom: 1px solid var(--line);
    vertical-align: middle;
  }
  tbody tr:last-child td {
    border-bottom: none;
  }
  .operation {
    font-family: var(--mono);
    font-size: 0.85em;
    white-space: nowrap;
  }
  .technique {
    display: inline-block;
    margin: 0.1em 0.3em 0.1em 0;
    padding: 0.05em 0.45em;
    font-size: 0.78em;
    background: var(--soft);
    border-radius: 4px;
  }
  .none {
    color: var(--muted);
    font-size: 0.85em;
  }
  .flag {
    color: var(--rejected);
    font-weight: 600;
    white-space: nowrap;
  }
  .flag::before {
    content: '✕ ';
  }
  .covered {
    color: var(--accepted);
    white-space: nowrap;
  }
</style>
