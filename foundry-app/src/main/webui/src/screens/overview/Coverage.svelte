<script>
  // Zone 7 of the Overview (PRD §19, Vue d'ensemble): coverage by technique,
  // operations covered on the contract's, and the Gherkin scenarios traced
  // (E5.2), and the state transitions covered on those possible, each declared
  // transition no example describes named (E3.5). Artefact coverage, never the
  // tests of an implementation.
  import { techniqueLabel } from '../../lib/labels.js';
  import { share, techniqueRows, transitionRow } from '../../lib/coverage.js';

  let { label, labels, coverage, empty = undefined } = $props();

  let rows = $derived(coverage ? techniqueRows(coverage) : []);
  let transitions = $derived(transitionRow(coverage));
</script>

<section class="zone coverage" aria-labelledby="coverage-title">
  <h3 id="coverage-title">{label('ui.coverage.byTechnique')}</h3>
  {#if coverage}
    <ul class="bars">
      {#each rows as row (row.technique)}
        <li>
          <span class="technique-name">{techniqueLabel(labels, row.technique)}</span>
          <span class="figure">{label('ui.coverage.figure', row.covered, row.total)}</span>
          <span class="bar" aria-hidden="true"><span class="fill" style:width={`${row.share * 100}%`}></span></span>
        </li>
      {/each}
      <li id="state-transitions">
        <span class="technique-name">{label('ui.coverage.stateTransitions')}</span>
        <span class="figure">{label('ui.coverage.transitionFigure', transitions.covered, transitions.possible)}</span>
        <span class="bar" aria-hidden="true"><span class="fill" style:width={`${transitions.share * 100}%`}></span></span>
        {#each transitions.missing as missing}
          <span class="missing">{label('ui.coverage.missingTransition', missing.field, missing.from, missing.to)}</span>
        {/each}
      </li>
      <li>
        <span class="technique-name">{label('ui.coverage.gherkin')}</span>
        <span class="figure">{label('ui.coverage.scenarioFigure', coverage.scenarios.traced, coverage.scenarios.total)}</span>
        <span class="bar" aria-hidden="true">
          <span class="fill" style:width={`${share(coverage.scenarios.traced, coverage.scenarios.total) * 100}%`}></span>
        </span>
      </li>
    </ul>
    <p class="hint">{label('ui.coverage.artefacts')}</p>
  {:else}
    <p class="hint">{empty ?? label('ui.coverage.empty')}</p>
  {/if}
</section>

<style>
  .coverage {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 1.25em 1.25em 1em;
  }
  h3 {
    margin: 0 0 1em;
    font-size: 1.3em;
    font-weight: 600;
  }
  .bars {
    list-style: none;
    margin: 0;
    padding: 0;
    display: grid;
    gap: 1.05em;
  }
  li {
    display: grid;
    grid-template-columns: 1fr auto;
    row-gap: 0.35em;
    align-items: baseline;
  }
  .technique-name {
    font-size: 0.95em;
  }
  .figure {
    font-family: var(--mono);
    font-size: 0.85em;
    color: var(--ink);
    white-space: pre;
    word-spacing: 0.15em;
  }
  .bar {
    grid-column: 1 / -1;
    height: 6px;
    border-radius: 3px;
    background: var(--soft);
    overflow: hidden;
  }
  .fill {
    display: block;
    height: 100%;
    border-radius: 3px;
    background: var(--primary);
  }
  .missing {
    grid-column: 1 / -1;
    font-size: 0.8em;
    color: var(--rejected);
  }
  .hint {
    margin: 1em 0 0;
    font-size: 0.8em;
    color: var(--muted);
  }
</style>
