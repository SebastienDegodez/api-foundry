<script>
  // The Context screen (PRD §19, Contexte; E5.3): the header (zone 1), the
  // dictionaries of the team (zone 3) and its confidence threshold (zone 6).
  // An edit is never written by Foundry: it is previewed as the pull request
  // it would open (the zones 2 to 4 of Prévisualisation avant PR), then opened
  // by the person onto a repository their team space allows. Foundry refuses
  // an edit a generation could not read; the screen shows its refusal.
  import { onMount } from 'svelte';
  import { chosenRepository, diffKind, diffLine, forgeName, repositoryOption, thresholdText, valueCount }
    from '../lib/context.js';

  let { api, label, onRefusal, onClear } = $props();

  let folder = $state(null);
  let editing = $state(null);
  let text = $state('');
  let threshold = $state('0.80');
  let change = $state(null);
  let preview = $state(null);
  let target = $state('');
  let base = $state('main');
  let opened = $state(null);
  let refused = $state(null);

  let chosen = $derived(target ? chosenRepository(target) : null);

  async function load() {
    try {
      folder = await api.ask('/api/team-folder');
      threshold = folder.confidenceThresholdValid ? folder.confidenceThreshold : '0.80';
      target = folder.repositories.length ? repositoryOption(folder.repositories[0]) : '';
      onClear();
    } catch (error) {
      onRefusal(error.message);
    }
  }

  function edit(dictionary) {
    editing = dictionary.name;
    text = dictionary.text;
    forget();
  }

  function cancel() {
    editing = null;
    forget();
  }

  function forget() {
    change = null;
    preview = null;
    opened = null;
    refused = null;
  }

  // The refusal is shown by the shell, and again next to what was refused.
  function refuse(where, error) {
    refused = { where, message: error.message };
    onRefusal(error.message);
  }

  function dictionaryPath(name, action) {
    return `/api/team-folder/dictionaries/${encodeURIComponent(name)}/${action}`;
  }

  async function previewChange(where, path, body) {
    forget();
    try {
      preview = await api.post(path.preview, body);
      change = { path: path.open, body };
      onClear();
    } catch (error) {
      refuse(where, error);
    }
  }

  function previewDictionary() {
    return previewChange('dictionary', { preview: dictionaryPath(editing, 'preview'), open: dictionaryPath(editing, 'pull-request') },
      { text });
  }

  function previewThreshold() {
    return previewChange('threshold', { preview: '/api/team-folder/confidence-threshold/preview',
      open: '/api/team-folder/confidence-threshold/pull-request' }, { threshold: thresholdText(threshold) });
  }

  async function open() {
    try {
      refused = null;
      opened = await api.post(change.path, { ...change.body, forge: chosen.forge, repository: chosen.name, base });
      onClear();
    } catch (error) {
      refuse('open', error);
    }
  }

  onMount(load);
</script>

<section id="context" class="context" aria-labelledby="context-heading">
  <div class="zone-header">
    <h2 id="context-heading">{label('ui.context')}</h2>
    <p>{label('ui.context.intro')}</p>
  </div>

  {#if folder}
    <div class="columns">
      <section class="card" aria-labelledby="dictionaries-heading">
        <h3 id="dictionaries-heading">{label('ui.context.dictionaries')}</h3>
        <table id="dictionaries" aria-labelledby="dictionaries-heading">
          <thead>
            <tr>
              <th scope="col">{label('ui.context.dictionary')}</th>
              <th scope="col">{label('ui.context.fields')}</th>
              <th scope="col">{label('ui.context.values')}</th>
              <th scope="col"><span class="hidden">{label('ui.context.edit')}</span></th>
            </tr>
          </thead>
          <tbody>
            {#each folder.dictionaries as dictionary (dictionary.name)}
              <tr class:selected={editing === dictionary.name}>
                <td class="name"><code>{dictionary.name}</code></td>
                <td class="field"><code>{dictionary.field}</code></td>
                <td class="values">{valueCount(label, dictionary.values)}</td>
                <td class="edit">
                  <button type="button" aria-label={label('ui.context.editDictionary', dictionary.name)}
                    aria-pressed={editing === dictionary.name} onclick={() => edit(dictionary)}>{label('ui.context.edit')}</button>
                </td>
              </tr>
            {/each}
          </tbody>
        </table>
        {#if editing}
          <div class="editor">
            <label for="dictionary-text">{label('ui.context.content', editing)}</label>
            <textarea id="dictionary-text" rows="10" spellcheck="false" bind:value={text}></textarea>
            <p class="hint">{label('ui.context.contentHint')}</p>
            <div class="buttons">
              <button type="button" class="primary" onclick={previewDictionary}>{label('ui.context.previewPullRequest')}</button>
              <button type="button" onclick={cancel}>{label('ui.context.cancel')}</button>
            </div>
            {#if refused?.where === 'dictionary'}<p class="refused" role="alert">{refused.message}</p>{/if}
          </div>
        {/if}
      </section>

      <section class="card" aria-labelledby="threshold-heading">
        <h3 id="threshold-heading">{label('ui.context.threshold')}</h3>
        <div class="slider">
          <label class="hidden" for="threshold">{label('ui.context.threshold')}</label>
          <input id="threshold" type="range" min="0" max="1" step="0.01" bind:value={threshold}>
          <output for="threshold">{thresholdText(threshold)}</output>
        </div>
        {#if !folder.confidenceThresholdValid}
          <p class="refused" role="alert">{label('ui.context.thresholdInvalid', folder.confidenceThreshold)}</p>
        {/if}
        <p class="hint">{label('ui.context.thresholdHint')}</p>
        <button type="button" class="primary" onclick={previewThreshold}>{label('ui.context.previewPullRequest')}</button>
        {#if refused?.where === 'threshold'}<p class="refused" role="alert">{refused.message}</p>{/if}
      </section>
    </div>
  {/if}

  {#if preview}
    <section class="change" aria-labelledby="change-heading">
      <div class="zone-header">
        <h3 id="change-heading">{label('ui.context.preview')}</h3>
        <p>{label('ui.context.previewIntro')}</p>
      </div>
      <div class="chips">
        {#if chosen}<span class="chip">{label('ui.context.target')} <code>{chosen.name}</code></span>{/if}
        <span class="chip">{label('ui.context.base')} <code>{base}</code></span>
        <span class="chip">{label('ui.context.branch')} <code>{preview.branch}</code></span>
      </div>
      <div class="top">
        <section class="card" aria-labelledby="change-files-heading">
          <h4 id="change-files-heading">{label('ui.preview.files', 1)}</h4>
          <div class="file">
            <code>{preview.path}</code>
            <span class="file-line">
              <span class="status">{label('ui.preview.file.modified')}</span>
              <span class="lines"><span class="added-count">+{preview.addedLines}</span> <span
                class="removed-count">−{preview.removedLines}</span></span>
            </span>
          </div>
        </section>
        <section class="card diff" aria-labelledby="change-diff-heading">
          <h4 id="change-diff-heading"><code>{preview.path}</code></h4>
          <pre id="change-diff">{#each preview.diff as line, index (index)}<div class={diffKind(line)}>{diffLine(line)}</div>{/each}</pre>
        </section>
      </div>
      <section class="card pull-request" aria-labelledby="change-pull-request-heading">
        <h4 id="change-pull-request-heading">{label('ui.preview.pullRequest')}</h4>
        <label for="change-title">{label('ui.preview.title')}</label>
        <input id="change-title" type="text" readonly value={preview.title}>
        <label for="change-body">{label('ui.preview.description')}</label>
        <textarea id="change-body" rows="3" readonly value={preview.body}></textarea>
        {#if folder.repositories.length}
          <div class="target">
            <div>
              <label for="change-target">{label('ui.context.target')}</label>
              <select id="change-target" bind:value={target}>
                {#each folder.repositories as repository (repositoryOption(repository))}
                  <option value={repositoryOption(repository)}>{repository.name}</option>
                {/each}
              </select>
            </div>
            <div>
              <label for="change-base">{label('ui.context.base')}</label>
              <input id="change-base" type="text" bind:value={base}>
            </div>
            <button type="button" class="primary" onclick={open}>{label('ui.context.open', forgeName(chosen.forge))}</button>
          </div>
        {:else}
          <p class="hint">{label('ui.context.noRepository')}</p>
        {/if}
        {#if refused?.where === 'open'}<p class="refused" role="alert">{refused.message}</p>{/if}
        {#if opened}
          <p class="opened" role="status">{label('ui.context.opened')} <a href={opened.address}>{opened.address}</a></p>
        {/if}
      </section>
    </section>
  {/if}
</section>

<style>
  h2, h3, h4 {
    margin: 0;
  }
  code {
    font-family: var(--mono);
    font-size: 0.85em;
  }
  .hidden {
    position: absolute;
    width: 1px;
    height: 1px;
    overflow: hidden;
    clip: rect(0 0 0 0);
    white-space: nowrap;
  }
  .zone-header {
    margin-bottom: 1rem;
  }
  .zone-header h2 {
    font-size: 1.3rem;
  }
  .zone-header h3 {
    font-size: 1.2rem;
  }
  .zone-header p {
    margin: 0.2rem 0 0;
  }
  .columns {
    display: grid;
    grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
    gap: 1rem;
    align-items: start;
  }
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1rem 1.25rem;
    min-width: 0;
  }
  .card h3 {
    font-size: 1.15rem;
    margin-bottom: 0.75rem;
  }
  .card h4 {
    font-size: 1.05rem;
    margin-bottom: 0.75rem;
  }
  table {
    width: 100%;
    border-collapse: collapse;
    font-size: 0.9rem;
  }
  th {
    text-align: left;
    font-size: 0.75rem;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0.4rem 0.75rem;
    border-bottom: 1px solid var(--line);
  }
  td {
    padding: 0.7rem 0.75rem;
    border-bottom: 1px solid var(--line);
    vertical-align: middle;
  }
  tr.selected td {
    background: var(--selected);
  }
  .field code {
    color: var(--primary);
  }
  .edit {
    text-align: right;
  }
  button {
    font: inherit;
    font-weight: 600;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--muted);
    border-radius: 4px;
    padding: 0.4rem 0.9rem;
    cursor: pointer;
  }
  .primary {
    color: var(--primary-ink);
    background: var(--primary);
    border-color: var(--primary);
  }
  .editor {
    margin-top: 1rem;
  }
  label {
    display: block;
    font-size: 0.75rem;
    font-weight: 600;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    margin: 0.75rem 0 0.3rem;
  }
  textarea, input[type='text'], select {
    display: block;
    width: 100%;
    box-sizing: border-box;
    font: inherit;
    padding: 0.5rem 0.75rem;
    border: 1px solid var(--line);
    border-radius: 4px;
    background: var(--soft);
  }
  textarea {
    font-family: var(--mono);
    font-size: 0.85rem;
  }
  .hint {
    font-size: 0.8rem;
    color: var(--muted);
    margin: 0.4rem 0 0.75rem;
  }
  .refused {
    font-size: 0.85rem;
    color: var(--rejected);
    margin: 0.6rem 0 0;
  }
  .buttons {
    display: flex;
    gap: 0.5rem;
  }
  .slider {
    display: flex;
    gap: 1rem;
    align-items: center;
  }
  .slider input {
    flex: 1;
    accent-color: var(--primary);
  }
  output {
    font-family: var(--mono);
    font-size: 0.9rem;
  }
  .change {
    margin-top: 1.5rem;
  }
  .chips {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5rem;
    margin: 0 0 1rem;
  }
  .chip {
    font-size: 0.8rem;
    border: 1px solid var(--muted);
    border-radius: 999px;
    padding: 0.15rem 0.7rem;
    background: var(--surface);
  }
  .top {
    display: grid;
    grid-template-columns: minmax(14rem, 1fr) minmax(0, 2.2fr);
    gap: 1rem;
    align-items: start;
  }
  .file {
    display: grid;
    gap: 0.3rem;
    padding: 0.6rem 0.9rem;
    border: 1px solid var(--primary);
    border-radius: 4px;
    background: var(--selected);
    overflow-wrap: anywhere;
  }
  .file-line {
    display: flex;
    gap: 0.5rem;
    font-size: 0.85rem;
  }
  .status {
    font-weight: 600;
    color: var(--ai);
  }
  .status::before {
    content: '! ';
  }
  .lines {
    font-family: var(--mono);
  }
  .added-count {
    color: var(--accepted);
  }
  .removed-count {
    color: var(--rejected);
  }
  #change-diff {
    max-height: 28rem;
    overflow: auto;
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.5rem 0;
    font-family: var(--mono);
    font-size: 0.8rem;
    margin: 0;
  }
  #change-diff div {
    padding: 0 0.75rem;
    white-space: pre;
  }
  #change-diff .added {
    background: #e6f4e3;
    color: var(--accepted);
  }
  #change-diff .removed {
    background: #fbe5e6;
    color: var(--rejected);
  }
  .pull-request {
    margin-top: 1rem;
  }
  .target {
    display: grid;
    grid-template-columns: minmax(0, 2fr) minmax(0, 1fr) auto;
    gap: 0.75rem;
    align-items: end;
    margin-top: 0.5rem;
  }
  .opened {
    margin: 0.75rem 0 0;
    font-weight: 600;
    color: var(--accepted);
  }
  .opened a {
    color: var(--primary);
  }
  @media (max-width: 960px) {
    .columns, .top, .target {
      grid-template-columns: 1fr;
    }
  }
</style>
