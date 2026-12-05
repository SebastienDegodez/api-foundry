<script>
  // Zone 1 of Foundry standalone (PRD §19): the search of the top bar. It finds
  // a screen or an API of Microcks by its name and opens it; ⌘K or Ctrl+K
  // reaches it from anywhere on the page. It decides nothing: the APIs are
  // those GET /api/microcks/apis answers, read once it is first used.
  import { onDestroy, onMount } from 'svelte';
  import { moved, searchResults } from '../../lib/navigation.js';

  let { api, label, page, disabled = {}, onScreen, onApi } = $props();

  let query = $state('');
  let apis = $state([]);
  let asked = false;
  let chosen = $state(-1);
  let field = $state(null);
  let focused = $state(false);
  let results = $derived(searchResults(label, query, apis, disabled));
  let open = $derived(focused && query.trim() !== '');
  const platform = navigator.userAgentData?.platform ?? navigator.userAgent ?? '';
  const keys = /mac|iphone|ipad/i.test(platform) ? '⌘K' : 'Ctrl K';

  function ask() {
    if (asked) {
      return;
    }
    asked = true;
    api.ask('/api/microcks/apis').then(answer => { apis = answer; }).catch(() => { apis = []; asked = false; });
  }

  function opened(result) {
    query = '';
    chosen = -1;
    if (result.kind === 'screen') {
      onScreen(result.screen);
    } else {
      onApi(result.api);
    }
  }

  function key(event) {
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      chosen = moved(chosen, event.key === 'ArrowDown' ? 1 : -1, results.length);
    } else if (event.key === 'Enter' && results.length > 0) {
      event.preventDefault();
      opened(results[Math.max(chosen, 0)]);
    } else if (event.key === 'Escape') {
      query = '';
      chosen = -1;
    }
  }

  function shortcut(event) {
    if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === 'k') {
      event.preventDefault();
      field?.focus();
    }
  }

  onMount(() => page.addEventListener('keydown', shortcut));
  onDestroy(() => page.removeEventListener('keydown', shortcut));
</script>

<div class="search" role="search">
  <label class="hidden" for="search">{label('ui.search.label')}</label>
  <input id="search" bind:this={field} bind:value={query} type="search" autocomplete="off"
    placeholder={label('ui.search.placeholder')} role="combobox" aria-autocomplete="list" aria-expanded={open} aria-controls="search-results"
    aria-activedescendant={chosen >= 0 ? `search-result-${chosen}` : undefined}
    onfocus={() => { focused = true; ask(); }} onblur={() => { focused = false; }} oninput={() => { ask(); chosen = -1; }} onkeydown={key}>
  {#if query.trim() === ''}<kbd aria-hidden="true">{keys}</kbd>{/if}
  {#if open}
    <ul id="search-results" class="results" role="listbox" aria-label={label('ui.search.label')}>
      {#each results as result, index (result.key)}
        <!-- svelte-ignore a11y_click_events_have_key_events -->
        <li id={`search-result-${index}`} role="option" aria-selected={index === chosen}
          onmousedown={event => event.preventDefault()} onclick={() => opened(result)}>
          <span>{result.text}</span>
          <span class="kind">{label(result.kind === 'screen' ? 'ui.search.screen' : 'ui.search.api')}</span>
        </li>
      {:else}
        <li class="none" role="option" aria-selected="false" aria-disabled="true">{label('ui.search.none')}</li>
      {/each}
    </ul>
  {/if}
</div>

<style>
  .search {
    position: relative;
    flex: 0 1 30em;
    min-width: 12em;
  }
  input {
    box-sizing: border-box;
    width: 100%;
    font: inherit;
    font-size: 0.9em;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.45em 3.5em 0.45em 0.75em;
  }
  input::placeholder {
    color: var(--muted);
  }
  input:focus-visible {
    outline: 2px solid var(--primary);
    outline-offset: 1px;
  }
  kbd {
    position: absolute;
    right: 0.6em;
    top: 50%;
    transform: translateY(-50%);
    font-family: var(--mono);
    font-size: 0.7em;
    color: var(--muted);
    border: 1px solid var(--line);
    border-radius: 4px;
    padding: 0.05em 0.35em;
    pointer-events: none;
  }
  .results {
    position: absolute;
    z-index: 10;
    left: 0;
    right: 0;
    top: calc(100% + 0.25em);
    margin: 0;
    padding: 0.25em 0;
    list-style: none;
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 6px;
    box-shadow: 0 6px 18px rgb(0 0 0 / 0.12);
  }
  li {
    display: flex;
    justify-content: space-between;
    gap: 1em;
    padding: 0.4em 0.75em;
    cursor: pointer;
  }
  li[aria-selected='true'],
  li:hover:not(.none) {
    background: var(--selected);
  }
  .kind,
  .none {
    color: var(--muted);
    font-size: 0.85em;
  }
  .none {
    cursor: default;
  }
  .hidden {
    position: absolute;
    width: 1px;
    height: 1px;
    overflow: hidden;
    clip: rect(0 0 0 0);
    white-space: nowrap;
  }
</style>
