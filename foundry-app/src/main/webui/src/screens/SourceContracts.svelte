<script>
  // Zone 2 of the Sources screen (PRD §19, Sources): each contract of the
  // space, its primary source, the only one Foundry proposes to change, its
  // secondary source, only compared, and the names that bind observed flows to
  // it with the flows bound (E2.4). Every source, name and figure comes from
  // the HTTP resources.
  import { onMount } from 'svelte';
  import { BINDINGS, CONTRACT_SOURCES, boundFlowText, comparisonText, contractRows, correspondenceText,
    sourceText } from '../lib/flows.js';

  let { api, label, onRefusal } = $props();

  let sources = $state(null);
  let bindings = $state(null);
  let rows = $derived(contractRows(sources, bindings));

  async function load() {
    [sources, bindings] = await Promise.all([api.ask(CONTRACT_SOURCES), api.ask(BINDINGS)]);
  }

  onMount(() => load().catch(error => onRefusal(error.message)));
</script>

<section id="source-contracts" class="zone card" aria-labelledby="source-contracts-title">
  <h3 id="source-contracts-title">{label('ui.flows.contracts')}</h3>
  <p class="intro">{label('ui.flows.contracts.intro')}</p>
  {#each sources?.unreached ?? [] as source (source)}
    <p class="unreached" role="status">{label('ui.flows.unreached', source)}</p>
  {/each}
  {#if rows.length > 0}
    <div class="scroll">
      <table>
        <thead>
          <tr>
            <th scope="col">{label('ui.flows.api')}</th>
            <th scope="col">{label('ui.flows.primary')}</th>
            <th scope="col">{label('ui.flows.secondary')}</th>
            <th scope="col">{label('ui.flows.mapping')}</th>
          </tr>
        </thead>
        <tbody>
          {#each rows as row (row.primary.key)}
            <tr data-api={row.api}>
              <th scope="row" class="api">{row.api}</th>
              <td class="primary-source"><span class="chip primary">{sourceText(row.primary)}</span></td>
              <td class="secondary-source">
                {#if row.secondary}
                  <span class="chip">{sourceText(row.secondary)}</span>
                  <span class="comparison {row.comparison}">{comparisonText(label, row)}</span>
                {:else}
                  <span class="muted">{label('ui.flows.none')}</span>
                {/if}
              </td>
              <td class="mapping">
                <ul>
                  {#each row.correspondences as correspondence (`${correspondence.rule} ${correspondence.name}`)}
                    <li><code>{correspondenceText(label, correspondence)}</code></li>
                  {/each}
                </ul>
                {#if row.flows.length > 0}
                  <ul class="bound">
                    {#each row.flows as flow (flow.service)}
                      <li>{boundFlowText(label, flow)}</li>
                    {/each}
                    {#if row.unlisted > 0}
                      <li class="unlisted">{label('ui.flows.unlisted', row.unlisted)}</li>
                    {/if}
                  </ul>
                {/if}
              </td>
            </tr>
          {/each}
        </tbody>
      </table>
    </div>
  {:else if sources}
    <p class="muted">{label('ui.flows.noContract')}</p>
  {/if}
</section>

<style>
  h3 {
    margin: 0;
    font-size: 1.25em;
  }
  code {
    font-family: var(--mono);
    font-size: 0.85em;
  }
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1.25em 1.25em 1.5em;
    margin-bottom: 1em;
    min-width: 0;
  }
  .intro {
    margin: 0.35em 0 0.75em;
    color: var(--muted);
    font-size: 0.9em;
  }
  .scroll {
    overflow-x: auto;
  }
  table {
    width: 100%;
    border-collapse: collapse;
  }
  th[scope='col'] {
    text-align: left;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0.6em 0.75em;
    border-bottom: 1px solid var(--line);
  }
  th[scope='row'] {
    text-align: left;
    font-weight: 600;
  }
  td, th[scope='row'] {
    padding: 0.7em 0.75em;
    border-bottom: 1px solid var(--line);
    vertical-align: top;
  }
  ul {
    list-style: none;
    margin: 0;
    padding: 0;
    display: grid;
    gap: 0.2em;
  }
  .bound {
    margin-top: 0.35em;
    color: var(--muted);
    font-size: 0.9em;
  }
  .chip {
    display: inline-block;
    font-family: var(--mono);
    font-size: 0.8em;
    border: 1px solid var(--line);
    border-radius: 999px;
    padding: 0.1em 0.6em;
    white-space: nowrap;
  }
  .chip.primary {
    color: var(--primary);
    border-color: var(--primary);
  }
  .comparison {
    display: block;
    margin-top: 0.3em;
    font-size: 0.85em;
  }
  .comparison.differs {
    color: var(--ai);
  }
  .comparison.in-sync {
    color: var(--accepted);
  }
  .muted, .comparison.not-compared {
    color: var(--muted);
  }
  .unreached {
    color: var(--muted);
    font-size: 0.9em;
  }
</style>
