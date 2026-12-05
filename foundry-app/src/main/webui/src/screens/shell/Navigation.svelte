<script>
  // Zone 2 of Foundry standalone (PRD §19): the navigation, Overview first,
  // then the screens grouped by what they are for, each with the figure the
  // page already knows, and the Connections panel at its foot. Inside a host
  // page the same entries are its tabs, without groups nor panel.
  import { GROUPS, HOME, current, screenLabel } from '../../lib/navigation.js';

  let { label, screen, counts = {}, disabled = {}, links, grouped = true, onScreen, onConnect } = $props();
</script>

{#snippet entry(name)}
  <button type="button" class="tab" aria-current={current(screen, name) ? 'page' : undefined}
    disabled={disabled[name] === true} onclick={() => onScreen(name)}>
    <span>{screenLabel(label, name)}</span>{#if counts[name] !== undefined}<span class="count">{counts[name]}</span>{/if}
  </button>
{/snippet}

<nav class="navigation" class:grouped aria-label={label('ui.screens')}>
  <div class="entries">
    {@render entry(HOME)}
    {#each GROUPS as group (group.key)}
      {#if grouped}
        <section class="group" aria-labelledby={`group-${group.key}`}>
          <h2 id={`group-${group.key}`} class="eyebrow">{label(`ui.nav.${group.key}`)}</h2>
          {#each group.screens as name (name)}{@render entry(name)}{/each}
        </section>
      {:else}
        {#each group.screens.filter(name => name !== 'admin') as name (name)}{@render entry(name)}{/each}
      {/if}
    {/each}
  </div>

  {#if grouped}
    <section id="connections" class="connections" aria-labelledby="connections-title">
      <h2 id="connections-title" class="eyebrow">{label('ui.connections')}</h2>
      <p id="connection-microcks">
        {#if links.microcks === 'connected'}
          <span class="ok" aria-hidden="true">✓</span> {label('ui.connections.microcks.connected')}
        {:else if links.microcks === 'none'}
          {label('ui.connections.microcks.none')}
          <a href="#connect-microcks" onclick={event => { event.preventDefault(); onConnect(); }}>
            {label('ui.connections.connect')}</a>
        {:else if links.microcks === 'unavailable'}
          <span class="off" aria-hidden="true">●</span> {label('ui.connections.microcks.unavailable')}
        {:else}
          {label('ui.connections.microcks.unknown')}
        {/if}
      </p>
      <p id="connection-repository">
        {#if links.repository}
          <span class="ok" aria-hidden="true">✓</span> {label('ui.connections.repository', label(`ui.setup.forge.${links.forge}`), links.repository)}
        {:else}
          {label('ui.connections.repository.none')}
        {/if}
      </p>
      <p id="connection-traffic">
        {#if links.traffic === 'receiving'}
          <span class="live" aria-hidden="true">●</span> {label('ui.connections.traffic.receiving')}
        {:else if links.traffic === 'silent'}
          {label('ui.connections.traffic.silent')}
        {:else}
          {label('ui.connections.traffic.unknown')}
        {/if}
      </p>
    </section>
  {/if}
</nav>

<style>
  .navigation:not(.grouped) .entries {
    display: flex;
    flex-wrap: wrap;
    gap: 0.25em;
    border-bottom: 1px solid var(--line);
    margin: 1em 0 1.25em;
  }
  .navigation:not(.grouped) .tab {
    border-bottom: 3px solid transparent;
    padding: 0.6em 1em;
  }
  .navigation:not(.grouped) .tab[aria-current='page'] {
    font-weight: 600;
    border-bottom-color: var(--primary);
  }
  .grouped {
    display: flex;
    flex-direction: column;
    justify-content: space-between;
    gap: 1.5em;
    height: 100%;
    box-sizing: border-box;
    padding: 1em 0.75em;
  }
  .grouped .entries {
    display: grid;
    gap: 0.1em;
  }
  .group {
    display: grid;
    gap: 0.1em;
    margin-top: 1em;
  }
  .eyebrow {
    margin: 0 0 0.35em;
    padding: 0 0.75em;
    font-size: 0.72em;
    font-weight: 600;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    color: var(--muted);
  }
  .tab {
    font: inherit;
    color: var(--ink);
    background: none;
    border: none;
    cursor: pointer;
    text-align: left;
  }
  .grouped .tab {
    display: flex;
    justify-content: space-between;
    align-items: baseline;
    gap: 0.5em;
    padding: 0.5em 0.75em;
    border-radius: 6px;
  }
  .grouped .tab:hover:not(:disabled) {
    background: var(--soft);
  }
  .grouped .tab[aria-current='page'] {
    font-weight: 600;
    background: var(--selected);
  }
  .tab:focus-visible {
    outline: 2px solid var(--primary);
    outline-offset: -2px;
  }
  .tab:disabled {
    color: var(--muted);
    cursor: default;
  }
  .count {
    margin-left: 0.3em;
    font-size: 0.8em;
    color: var(--muted);
    font-weight: 400;
    font-variant-numeric: tabular-nums;
  }
  .connections {
    border: 1px solid var(--line);
    border-radius: 8px;
    background: var(--surface);
    padding: 0.75em 0;
    font-size: 0.85em;
  }
  .connections .eyebrow {
    font-size: 0.8em;
  }
  .connections p {
    margin: 0.35em 0 0;
    padding: 0 0.9em;
    overflow-wrap: anywhere;
  }
  .connections a {
    color: var(--primary);
  }
  .ok {
    color: var(--accepted);
  }
  .off {
    color: var(--muted);
  }
  .live {
    color: var(--accepted);
  }
  /* On a phone, the entries are one row that scrolls sideways, without their
     groups; the Overview says what the Connections panel says. */
  @media (max-width: 760px) {
    .grouped {
      padding: 0.5em 0.75em;
      gap: 0;
    }
    .grouped .entries {
      display: flex;
      gap: 0.25em;
      overflow-x: auto;
      scrollbar-width: thin;
    }
    .group {
      display: contents;
    }
    .group .eyebrow,
    .connections {
      display: none;
    }
    .grouped .tab {
      flex: none;
      white-space: nowrap;
    }
  }
</style>
