<script>
  // The Administration screen of the AI providers (PRD §19, Administration :
  // fournisseurs IA; E4.5, §11 Audit): its header (zone 1), the providers
  // Foundry's settings enable with their connection and the spaces each serves
  // (zone 2), the data rules Foundry applies to every AI call (zone 3) and the
  // calls of the last thirty days (zone 4), then the latest calls with their
  // input, skill, score and model. Read only: providers are set in Foundry's
  // settings by the instance administrator; only an administrator reads it.
  import { onMount } from 'svelte';
  import { PROVIDERS, USAGE, callTime, credentialText, enabledFor, providerRows } from '../lib/admin.js';
  import { engineName } from '../lib/context.js';

  let { api, label, language = 'en', teamSpace = '', onBack, onRefusal } = $props();

  let providers = $state(null);
  let usage = $state(null);

  onMount(async () => {
    try {
      [providers, usage] = await Promise.all([api.ask(PROVIDERS), api.ask(USAGE)]);
    } catch (error) {
      onRefusal(error.message);
    }
  });
</script>

<section id="administration" class="administration">
  <p class="crumbs">{label('ui.admin.crumbs')}{#if teamSpace} · <a href="#context"
    onclick={event => { event.preventDefault(); onBack(); }}>{label('ui.admin.back', teamSpace)}</a>{/if}</p>

  <section class="zone-header" aria-labelledby="admin-heading">
    <h2 id="admin-heading">{label('ui.admin.title')}</h2>
    <p>{label('ui.admin.intro')}</p>
  </section>

  {#if providers}
    <section class="card" aria-label={label('ui.admin.providers')}>
      <table id="ai-providers">
        <thead>
          <tr>
            <th scope="col">{label('ui.admin.providers.provider')}</th>
            <th scope="col">{label('ui.admin.providers.connection')}</th>
            <th scope="col">{label('ui.admin.providers.status')}</th>
            <th scope="col">{label('ui.admin.providers.enabledFor')}</th>
          </tr>
        </thead>
        <tbody>
          {#each providerRows(providers) as row (row.provider)}
            <tr class:configured={row.configured}>
              <td>{engineName(label, row.provider)}{#if row.model}<br><code class="model">{row.model}</code>{/if}</td>
              <td>
                {#if row.configured}
                  <code class="endpoint">{row.endpoint}</code>
                  <span class="secret">{credentialText(label, row)}</span>
                {:else}
                  <span class="secret">{label(`ui.admin.providers.how.${row.provider}`)}</span>
                {/if}
              </td>
              <td>
                {#if row.configured}<span class="status enabled">✓ {label('ui.admin.providers.enabled')}</span>
                {:else}<span class="status">{label('ui.admin.providers.notConfigured')}</span>{/if}
              </td>
              <td>{enabledFor(label, row)}</td>
            </tr>
          {/each}
        </tbody>
      </table>
      <p class="hint">{label('ui.admin.providers.settings')}</p>
    </section>
  {/if}

  <div class="columns">
    <section class="card rules" aria-labelledby="rules-heading">
      <h3 id="rules-heading">{label('ui.admin.rules')}</h3>
      <label class="rule"><input type="checkbox" checked disabled> {label('ui.admin.rules.synthetic')}</label>
      <label class="rule"><input type="checkbox" checked disabled> {label('ui.admin.rules.journal')}</label>
      <label class="rule"><input type="checkbox" disabled> {label('ui.admin.rules.network')}</label>
      <p class="hint">{label('ui.admin.rules.hint')}</p>
    </section>

    <section class="card" aria-labelledby="usage-heading">
      <h3 id="usage-heading">{label('ui.admin.usage')}</h3>
      {#if usage}
        <table id="ai-usage">
          <thead>
            <tr>
              <th scope="col">{label('ui.admin.providers.provider')}</th>
              <th scope="col">{label('ui.admin.usage.calls', usage.days)}</th>
            </tr>
          </thead>
          <tbody>
            {#each usage.providers as row (row.provider)}
              <tr><td>{engineName(label, row.provider)}</td><td class="count">{row.calls}</td></tr>
            {:else}
              <tr><td colspan="2" class="empty">{label('ui.admin.usage.none', usage.days)}</td></tr>
            {/each}
          </tbody>
        </table>
        {#if usage.listed === false}
          <p class="hint unreadable" role="status">{label('ui.admin.usage.unlisted')}</p>
        {/if}
        {#if usage.unreadable?.length}
          <p class="hint unreadable" role="status">{label('ui.admin.usage.unreadable', usage.unreadable.join(', '))}</p>
        {/if}
        <p class="hint">{label('ui.admin.usage.premium')}</p>
      {/if}
    </section>
  </div>

  {#if usage}
    <section class="card calls" aria-labelledby="calls-heading">
      <h3 id="calls-heading">{label('ui.admin.calls')}</h3>
      <p class="hint">{label('ui.admin.calls.intro')}</p>
      <div class="scroll">
        <table id="ai-calls">
          <thead>
            <tr>
              <th scope="col">{label('ui.admin.calls.space')}</th>
              <th scope="col">{label('ui.admin.calls.when')}</th>
              <th scope="col">{label('ui.admin.providers.provider')}</th>
              <th scope="col">{label('ui.admin.calls.skill')}</th>
              <th scope="col">{label('ui.admin.calls.score')}</th>
              <th scope="col">{label('ui.admin.calls.input')}</th>
            </tr>
          </thead>
          <tbody>
            {#each usage.latest as call, index (index)}
              <tr>
                <td>{call.teamSpace}</td>
                <td class="when">{callTime(call.at, language)}</td>
                <td>{engineName(label, call.provider)}<br><code class="model">{call.model}</code></td>
                <td><code>{call.skill}</code></td>
                <td class="count">{call.score}</td>
                <td><pre class="input">{call.input}</pre></td>
              </tr>
            {:else}
              <tr><td colspan="6" class="empty">{label('ui.admin.usage.none', usage.days)}</td></tr>
            {/each}
          </tbody>
        </table>
      </div>
    </section>
  {/if}
</section>

<style>
  h2, h3 {
    margin: 0;
  }
  code, pre {
    font-family: var(--mono);
    font-size: 0.85em;
  }
  .crumbs {
    margin: 0 0 1em;
    font-size: 0.85em;
    color: var(--muted);
  }
  .crumbs a {
    color: var(--primary);
  }
  .zone-header {
    margin-bottom: 1em;
  }
  .zone-header h2 {
    font-size: 1.3em;
  }
  .zone-header p {
    margin: 0.2em 0 0;
  }
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1em 1.25em;
    min-width: 0;
    margin-bottom: 1em;
  }
  .card h3 {
    font-size: 1.15em;
    margin-bottom: 0.75em;
  }
  .columns {
    display: grid;
    grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
    gap: 1em;
    align-items: start;
  }
  .columns .card {
    margin-bottom: 0;
  }
  .calls {
    margin-top: 1em;
  }
  table {
    width: 100%;
    border-collapse: collapse;
    font-size: 0.9em;
  }
  th {
    text-align: left;
    font-size: 0.75em;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0.4em 0.75em;
    border-bottom: 1px solid var(--line);
  }
  td {
    padding: 0.7em 0.75em;
    border-bottom: 1px solid var(--line);
    vertical-align: top;
  }
  .endpoint {
    display: block;
    overflow-wrap: anywhere;
  }
  .secret, .model {
    font-size: 0.85em;
    color: var(--muted);
  }
  .status {
    color: var(--muted);
    white-space: nowrap;
  }
  .status.enabled {
    font-weight: 600;
    color: var(--accepted);
  }
  #ai-providers tr:not(.configured) td:first-child {
    color: var(--muted);
  }
  label.rule {
    display: flex;
    gap: 0.6em;
    align-items: baseline;
    margin: 0.5em 0;
  }
  label.rule input {
    accent-color: var(--primary);
  }
  .count {
    font-family: var(--mono);
    white-space: nowrap;
  }
  .when {
    white-space: nowrap;
  }
  .input {
    margin: 0;
    white-space: pre-wrap;
    overflow-wrap: anywhere;
    max-height: 8em;
    overflow: auto;
  }
  .empty {
    color: var(--muted);
  }
  .hint.unreadable {
    color: var(--rejected, var(--muted));
    font-weight: 600;
  }
  .scroll {
    overflow-x: auto;
  }
  .hint {
    font-size: 0.8em;
    color: var(--muted);
    margin: 0.75em 0 0;
  }
  @media (max-width: 960px) {
    .columns {
      grid-template-columns: 1fr;
    }
  }
</style>
