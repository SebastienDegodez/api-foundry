<script>
  // Zone 2 of the Sources screen (PRD §19, Sources): the path patterns of the
  // space's traffic, their parameters named by path.naming v1 after the
  // contract, the team's dictionary or the segment before (E2.8), each
  // confirmed or corrected once by a person, and the journal of these
  // decisions (E2.12). Every pattern, name and status comes from the HTTP
  // resources.
  import { onMount } from 'svelte';
  import { PATTERNS, confirm, confirmable, correct, decisionText, origin, status } from '../lib/patterns.js';

  let { api, label, onRefusal, onClear } = $props();

  let list = $state(null);
  let editing = $state(null);
  let corrected = $state('');
  let busy = $state(false);

  async function load() {
    list = await api.ask(PATTERNS);
  }

  async function decide(action) {
    busy = true;
    try {
      list = await action();
      editing = null;
      onClear();
    } catch (error) {
      onRefusal(error.message);
    } finally {
      busy = false;
    }
  }

  function edit(pattern) {
    editing = pattern.pattern;
    corrected = pattern.pattern;
  }

  function save(event, pattern) {
    event.preventDefault();
    decide(() => correct(api, pattern, corrected));
  }

  onMount(() => load().catch(error => onRefusal(error.message)));
</script>

<section id="path-patterns" class="zone card" aria-labelledby="path-patterns-title">
  <div class="title-row">
    <h3 id="path-patterns-title">{label('ui.sources.patterns')}</h3>
    {#if list}<span class="algorithm">{label('ui.sources.patterns.algorithm', list.algorithm)}</span>{/if}
  </div>
  <p class="intro">{label('ui.sources.patterns.intro')}</p>
  {#if list && list.patterns.length > 0}
    <table>
      <thead>
        <tr>
          <th scope="col">{label('ui.sources.patterns.pattern')}</th>
          <th scope="col">{label('ui.sources.patterns.namedFrom')}</th>
          <th scope="col" class="number">{label('ui.sources.patterns.calls')}</th>
          <th scope="col">{label('ui.sources.patterns.observed')}</th>
          <th scope="col">{label('ui.sources.patterns.status')}</th>
          <th scope="col"><span class="hidden">{label('ui.sources.patterns.correct')}</span></th>
        </tr>
      </thead>
      <tbody>
        {#each list.patterns as pattern (pattern.pattern)}
          {@const shown = status(label, pattern)}
          <tr class="pattern" data-pattern={pattern.pattern}>
            <td><code class="path">{pattern.pattern}</code></td>
            <td><div class="stack">
              {#each pattern.parameters as parameter (parameter.name)}
                <span class="origin"><code>{`{${parameter.name}}`}</code> {origin(label, parameter)}</span>
              {:else}
                <span class="origin muted">{label('ui.sources.patterns.fixed')}</span>
              {/each}
            </div></td>
            <td class="number calls">{pattern.calls}</td>
            <td><div class="stack observed">
              {#each pattern.observed as path (path)}<code>{path}</code>{/each}
            </div></td>
            <td><span class="status {shown.kind}">{shown.text}</span></td>
            <td class="actions">
              {#if confirmable(pattern)}
                <button type="button" class="secondary" disabled={busy}
                  aria-label={label('ui.sources.patterns.confirmOf', pattern.pattern)}
                  onclick={() => decide(() => confirm(api, pattern))}>{label('ui.sources.patterns.confirm')}</button>
              {/if}
              <button type="button" class="link" disabled={busy}
                aria-label={label('ui.sources.patterns.correctOf', pattern.pattern)}
                onclick={() => edit(pattern)}>{label('ui.sources.patterns.correct')}</button>
            </td>
          </tr>
          {#if editing === pattern.pattern}
            <tr class="correction">
              <td colspan="6">
                <form onsubmit={event => save(event, pattern)}>
                  <label for="corrected-pattern">{label('ui.sources.patterns.corrected', pattern.pattern)}</label>
                  <input id="corrected-pattern" type="text" spellcheck="false" autocomplete="off"
                    bind:value={corrected} />
                  <button type="submit" class="primary" disabled={busy}>{label('ui.sources.patterns.save')}</button>
                  <button type="button" class="secondary" onclick={() => (editing = null)}>
                    {label('ui.sources.patterns.cancel')}</button>
                  <p class="hint">{label('ui.sources.patterns.correctHint')}</p>
                </form>
              </td>
            </tr>
          {/if}
        {/each}
      </tbody>
    </table>
  {:else if list}
    <p class="muted">{label('ui.sources.patterns.none')}</p>
  {/if}

  {#if list}
    <h4>{label('ui.sources.patterns.journal')}</h4>
    <ul id="path-decisions" class="journal">
      {#each list.decisions as decision (`${decision.decidedAt} ${decision.pattern}`)}
        <li><span>{decisionText(label, decision)}</span>
          <time datetime={decision.decidedAt}>{decision.decidedAt.replace('T', ' ').replace(/(:\d\d)(\.\d+)?Z$/, '$1 UTC')}</time></li>
      {:else}
        <li class="muted">{label('ui.sources.patterns.journal.none')}</li>
      {/each}
    </ul>
  {/if}
</section>

<style>
  h3, h4 {
    margin: 0;
  }
  code {
    font-family: var(--mono);
    font-size: 0.9em;
  }
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1.25em 1.25em 1.5em;
    margin-bottom: 1em;
    min-width: 0;
  }
  .title-row {
    display: flex;
    flex-wrap: wrap;
    align-items: baseline;
    gap: 0.4em 0.9em;
  }
  .card h3 {
    font-size: 1.25em;
  }
  .card h4 {
    margin: 1.25em 0 0.4em;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    color: var(--muted);
  }
  .algorithm {
    font-family: var(--mono);
    font-size: 0.8em;
    color: var(--muted);
    border: 1px solid var(--line);
    border-radius: 999px;
    padding: 0.1em 0.6em;
  }
  .intro {
    margin: 0.35em 0 0.75em;
    color: var(--muted);
    font-size: 0.9em;
  }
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
  .number {
    text-align: right;
  }
  .path {
    white-space: nowrap;
  }
  .stack {
    display: grid;
    gap: 0.2em;
  }
  .origin {
    font-size: 0.9em;
  }
  .observed code {
    color: var(--muted);
  }
  .muted {
    color: var(--muted);
  }
  .status {
    display: inline-block;
    font-size: 0.8em;
    border-radius: 999px;
    padding: 0.1em 0.6em;
    white-space: nowrap;
  }
  .status.proposed {
    color: var(--ai);
    border: 1px dashed var(--ai);
  }
  .status.confirmed {
    color: var(--accepted);
    border: 1px solid var(--accepted);
  }
  .status.corrected {
    color: var(--primary);
    border: 1px solid var(--primary);
  }
  .actions {
    white-space: nowrap;
    text-align: right;
  }
  button {
    font: inherit;
    font-weight: 600;
    border-radius: 4px;
    padding: 0.35em 0.8em;
    cursor: pointer;
    font-size: 0.85em;
  }
  .secondary {
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--line);
  }
  .primary {
    color: var(--primary-ink);
    background: var(--primary);
    border: 1px solid var(--primary);
  }
  .link {
    color: var(--primary);
    background: none;
    border: none;
    text-decoration: underline;
  }
  button:disabled {
    opacity: 0.7;
    cursor: default;
  }
  .correction form {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5em 0.75em;
  }
  .correction label {
    font-size: 0.9em;
  }
  .correction input {
    font-family: var(--mono);
    font-size: 0.9em;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 4px;
    padding: 0.35em 0.5em;
    min-width: 18em;
  }
  .hint {
    flex-basis: 100%;
    margin: 0;
    font-size: 0.85em;
    color: var(--muted);
  }
  .hidden {
    position: absolute;
    width: 1px;
    height: 1px;
    overflow: hidden;
    clip: rect(0 0 0 0);
  }
  .journal {
    list-style: none;
    margin: 0;
    padding: 0;
    display: grid;
    gap: 0.35em;
    font-size: 0.9em;
  }
  .journal li {
    display: flex;
    flex-wrap: wrap;
    gap: 0.3em 0.75em;
  }
  .journal time {
    color: var(--muted);
  }
  @media (max-width: 760px) {
    table, thead, tbody, tr, th, td {
      display: block;
    }
    thead {
      display: none;
    }
    .number, .actions {
      text-align: left;
    }
  }
</style>
