<script>
  // The preview before delivery (PRD §19, Prévisualisation avant PR; E1.10):
  // the files that would leave (zone 2) with their diff and why each change
  // was made (zone 3), the pull request title and description, which can still
  // be rewritten (zone 4), and the checks (zone 5). Opening it produces nothing.
  // Zone 1 opens the pull request (E1.5) onto the repository and base branch
  // the person picks among those their team space reaches: disabled while no
  // example is accepted, no repository is reached or a check fails (named);
  // a refusal is shown next to it in the person's language, the link of the
  // pull request opened once it is.
  import { onMount } from 'svelte';
  import { proposalPath, refusalText } from '../lib/foundry.js';
  import { techniqueLabel } from '../lib/labels.js';
  import { checkLines, descriptionEdited, failedCheckNames, fileStatus, noAi, operationCount, proposers } from '../lib/preview.js';
  import { chosenRepository, forgeName, repositoryOption } from '../lib/context.js';
  import { pullRequestUnavailable } from '../lib/review.js';

  let { api, label, labels, proposalId, approved, download, counts, targets = null, targetsRefused = '', onBack, onApprove, onOpened = () => {},
    onRefusal, onClear } = $props();

  let preview = $state(null);
  let selectedFile = $state(0);
  let title = $state('');
  let body = $state('');
  // The title and body Foundry holds, to tell an edit not saved yet.
  let saved = $state({ title: '', body: '' });
  let target = $state('');
  let base = $state('main');
  let opened = $state(null);
  // The refusal as it came, written again whenever the language changes.
  let refused = $state(null);
  let opening = $state(false);

  let file = $derived(preview?.files[selectedFile] ?? { path: '', diff: [] });
  let chosen = $derived(target ? chosenRepository(target) : null);
  let failed = $derived(preview ? failedCheckNames(label, labels, preview.checks.checks) : []);
  let unavailable = $derived(targets ? pullRequestUnavailable(counts, targets) : null);
  let closed = $derived(Boolean(targetsRefused) || Boolean(unavailable) || failed.length > 0 || !chosen || opening || Boolean(opened));
  let algorithms = $derived(proposers(labels, preview?.changes ?? []));

  function describe(description) {
    title = description.title;
    body = description.body;
    saved = { title: description.title, body: description.body };
  }

  async function load() {
    try {
      preview = await api.ask(proposalPath(proposalId, 'preview'));
      describe(await api.ask(proposalPath(proposalId, 'pull-request-description')));
      onClear();
    } catch (error) {
      onRefusal(error.message);
    }
  }

  async function save() {
    try {
      describe(await api.put(proposalPath(proposalId, 'pull-request-description'), { title, body }));
      onClear();
    } catch (error) {
      onRefusal(error.message);
    }
  }

  async function openPullRequest() {
    opening = true;
    refused = null;
    try {
      if (descriptionEdited(saved, { title, body })) {
        describe(await api.put(proposalPath(proposalId, 'pull-request-description'), { title, body }));
      }
      opened = await api.post(proposalPath(proposalId, 'pull-request'),
        { forge: chosen.forge, repository: chosen.name, base });
      onClear();
      onOpened();
    } catch (error) {
      // Shown next to the button only, not again by the shell.
      refused = error;
      onClear();
    } finally {
      opening = false;
    }
  }

  function why(change) {
    const technique = techniqueLabel(labels, change.reason);
    const reason = change.algorithm ? `${technique}, ${change.algorithm}` : technique;
    return label('ui.preview.change', change.operation, change.itemName, reason);
  }

  $effect(() => {
    if (!target && targets?.length) {
      target = repositoryOption(targets[0]);
    }
  });

  onMount(load);
</script>

<section id="preview" class="preview" aria-labelledby="preview-heading">
  <nav class="crumbs" aria-label={label('ui.preview.crumbs')}>
    <button type="button" class="link" onclick={onBack}>{label('ui.tab.review')}</button> / {label('ui.preview.proposed')}
  </nav>
  <div class="zone-header">
    <div>
      <h2 id="preview-heading">{label('ui.preview')}</h2>
      <p>{label('ui.preview.intro')}</p>
    </div>
    <div class="actions">
      <button type="button" onclick={onBack}>{label('ui.back')}</button>
      {#if approved}
        <a class="button" href={download} data-download>{label('ui.download')}</a>
      {:else}
        <button type="button" onclick={onApprove}>{label('ui.approve')}</button>
      {/if}
      <button id="preview-pull-request" type="button" class="primary" disabled={closed}
        onclick={openPullRequest}>{label('ui.review.pullRequest.open', forgeName(chosen?.forge ?? 'github'))}</button>
    </div>
  </div>
  {#if opened}
    <p id="pull-request-opened" class="opened" role="status">{label('ui.preview.opened')}
      <a href={opened.address} target="_blank" rel="noopener">{opened.address}</a></p>
  {/if}
  {#if refused}<p id="pull-request-refused" class="refused" role="alert">{refusalText(label, labels, refused)}</p>{/if}
  {#if targetsRefused}
    <p id="pull-request-unavailable-preview" class="refused" role="alert">{targetsRefused}</p>
  {:else if unavailable}
    <p id="pull-request-unavailable-preview" class="hint">{label(unavailable)}</p>
  {:else if failed.length}
    <p id="pull-request-blocked" class="blocked">{label('ui.preview.blocked', failed.join(' · '))}</p>
  {/if}
  {#if preview}
    <div class="chips">
      <span class="chip">{label('ui.preview.proposedBy')} <code>{algorithms.join(' · ') || '—'}</code></span>
      {#if noAi(preview.checks.checks)}<span class="chip">{label('ui.preview.noAi')}</span>{/if}
      <span class="chip decision">{label('ui.preview.decision')}</span>
    </div>
    {#if targets?.length}
      <div class="chips target">
        <label class="chip" for="pull-request-target">{label('ui.preview.target')}
          <select id="pull-request-target" bind:value={target} disabled={Boolean(opened)}>
            {#each targets as repository (repositoryOption(repository))}
              <option value={repositoryOption(repository)}>{repository.name}</option>
            {/each}
          </select></label>
        <label class="chip" for="pull-request-base">{label('ui.preview.base')}
          <input id="pull-request-base" type="text" bind:value={base} size="8" disabled={Boolean(opened)}></label>
        {#if opened}<span class="chip branch">{label('ui.preview.branch')} <code>{opened.branch}</code></span>{/if}
      </div>
    {/if}

    <div class="top">
      <section class="card files" aria-labelledby="preview-files-heading">
        <h3 id="preview-files-heading">{label('ui.preview.files', preview.files.length)}</h3>
        <ul id="preview-files" aria-labelledby="preview-files-heading">
          {#each preview.files as candidate, index (candidate.path)}
            <li>
              <button type="button" class="file" aria-pressed={index === selectedFile}
                onclick={() => (selectedFile = index)}>
                <code>{candidate.path}</code>
                <span class="file-line">
                  <span class="status {fileStatus(candidate)}">{label(`ui.preview.file.${fileStatus(candidate)}`)}</span>
                  <span class="lines"><span class="added-count">+{candidate.addedLines}</span> <span
                    class="removed-count">−{candidate.removedLines}</span></span>
                </span>
              </button>
            </li>
          {/each}
        </ul>
      </section>

      <section class="card diff" aria-labelledby="preview-diff-heading">
        <h3 id="preview-diff-heading"><code>{file.path}</code></h3>
        <pre id="preview-diff">{#each file.diff as line, index (index)}<div class={line.kind}>{({ added: '+', removed: '-', unchanged: ' ' })[line.kind]} {line.text}</div>{/each}</pre>
        <h4>{label('ui.preview.why')}</h4>
        <ul id="preview-changes">
          {#each preview.changes as change, index (index)}
            <li>{why(change)} <span class="severity {change.severity.toLowerCase()}">({label(`ui.preview.severity.${change.severity}`)})</span></li>
          {/each}
        </ul>
      </section>
    </div>

    <div class="bottom">
      <section class="card" aria-labelledby="preview-pull-request-heading">
        <h3 id="preview-pull-request-heading">{label('ui.preview.pullRequest')}</h3>
        <label for="preview-title">{label('ui.preview.title')}</label>
        <input id="preview-title" type="text" bind:value={title}>
        <label for="preview-body">{label('ui.preview.description')}</label>
        <textarea id="preview-body" rows="12" bind:value={body}></textarea>
        <button id="preview-save" type="button" onclick={save}>{label('ui.preview.save')}</button>
      </section>

      <section class="card" aria-labelledby="preview-checks-heading">
        <h3 id="preview-checks-heading">{label('ui.preview.checks')}</h3>
        <table id="preview-checks" aria-labelledby="preview-checks-heading">
          <thead>
            <tr><th scope="col">{label('ui.preview.check')}</th><th scope="col">{label('ui.preview.result')}</th></tr>
          </thead>
          <tbody>
            {#each checkLines(label, labels, preview.checks.checks) as check (check.check)}
              <tr class={check.outcome}>
                <td>{check.name}
                  {#each check.failing as finding, index (index)}<p class="finding failed">{finding}</p>{/each}
                  {#each check.flagging as finding, index (index)}<p class="finding flagged">{finding}</p>{/each}
                </td>
                <td class="outcome">{label(`ui.preview.outcome.${check.outcome}`)}{#if check.check === 'operation-keys' && check.outcome === 'passed'}<span
                  class="count">{' · '}{label('ui.preview.ofCount', operationCount(preview.changes), operationCount(preview.changes))}</span>{/if}</td>
              </tr>
            {/each}
          </tbody>
        </table>
        <p class="hint">{label('ui.preview.sameInCli')}</p>
      </section>
    </div>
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
  .crumbs {
    font-size: 0.85em;
    color: var(--muted);
    margin-bottom: 0.75em;
  }
  .link {
    font: inherit;
    background: none;
    border: none;
    padding: 0;
    color: var(--primary);
    text-decoration: underline;
    cursor: pointer;
  }
  .zone-header {
    display: flex;
    flex-wrap: wrap;
    justify-content: space-between;
    gap: 1em;
  }
  .zone-header h2 {
    font-size: 1.3em;
  }
  .zone-header p {
    margin: 0.2em 0 0;
  }
  .actions {
    display: flex;
    gap: 0.5em;
    align-items: flex-start;
  }
  button, .button {
    font: inherit;
    font-weight: 600;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--muted);
    border-radius: 4px;
    padding: 0.5em 1em;
    cursor: pointer;
    text-decoration: none;
  }
  .primary {
    color: var(--primary-ink);
    background: var(--primary);
    border-color: var(--primary);
  }
  .chips {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5em;
    margin: 0.75em 0 1em;
  }
  .chip.decision {
    border-color: var(--primary);
  }
  .chip {
    font-size: 0.8em;
    border: 1px solid var(--muted);
    border-radius: 999px;
    padding: 0.15em 0.7em;
    background: var(--surface);
  }
  .top {
    display: grid;
    grid-template-columns: minmax(14em, 1fr) minmax(0, 2.2fr);
    gap: 1em;
    align-items: start;
  }
  .bottom {
    display: grid;
    grid-template-columns: minmax(0, 1.4fr) minmax(0, 1fr);
    gap: 1em;
    margin-top: 1em;
    align-items: start;
  }
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1em 1.25em;
    min-width: 0;
  }
  .card h3 {
    font-size: 1.15em;
    margin-bottom: 0.75em;
  }
  .card h4 {
    font-size: 0.75em;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    margin: 1em 0 0.5em;
  }
  ul {
    list-style: none;
    margin: 0;
    padding: 0;
    display: grid;
    gap: 0.5em;
  }
  .file {
    width: 100%;
    text-align: left;
    font-weight: 400;
    background: var(--soft);
    border: 1px solid transparent;
    display: grid;
    gap: 0.3em;
    overflow-wrap: anywhere;
  }
  .file[aria-pressed='true'] {
    background: var(--selected);
    border-color: var(--primary);
  }
  .file-line {
    display: flex;
    gap: 0.5em;
    align-items: baseline;
    font-size: 0.85em;
  }
  .status {
    font-weight: 600;
  }
  .status.added {
    color: var(--accepted);
  }
  .status.added::before {
    content: '✓ ';
  }
  .status.modified {
    color: var(--ai);
  }
  .status.modified::before {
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
  #preview-diff {
    max-height: 28em;
    overflow: auto;
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.5em 0;
    font-family: var(--mono);
    font-size: 0.8em;
    margin: 0;
  }
  #preview-diff div {
    padding: 0 0.75em;
    white-space: pre;
  }
  #preview-diff .added {
    background: var(--added);
    color: var(--accepted);
  }
  #preview-diff .removed {
    background: var(--removed);
    color: var(--rejected);
  }
  #preview-changes {
    list-style: disc;
    padding-left: 1.2em;
    font-size: 0.9em;
  }
  .severity.breaking {
    color: var(--rejected);
    font-weight: 600;
  }
  .severity.compatible {
    color: var(--muted);
  }
  label {
    display: block;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    margin: 0.75em 0 0.3em;
  }
  input, textarea {
    display: block;
    width: 100%;
    box-sizing: border-box;
    font: inherit;
    padding: 0.5em 0.75em;
    border: 1px solid var(--line);
    border-radius: 4px;
    background: var(--soft);
  }
  textarea {
    font-family: var(--mono);
    font-size: 0.85em;
  }
  #preview-save {
    margin-top: 0.75em;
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
    padding: 0.6em 0.75em;
    border-bottom: 1px solid var(--line);
    vertical-align: top;
  }
  .outcome {
    font-weight: 600;
    white-space: nowrap;
  }
  .passed .outcome {
    color: var(--accepted);
  }
  .passed .outcome::before {
    content: '✓ ';
  }
  .flagged .outcome::before {
    content: '! ';
  }
  .failed .outcome::before {
    content: '✕ ';
  }
  .flagged .outcome, .finding.flagged {
    color: var(--ai);
  }
  .failed .outcome, .finding.failed {
    color: var(--rejected);
  }
  .finding {
    margin: 0.2em 0 0;
    font-size: 0.8em;
  }
  .hint {
    font-size: 0.8em;
    color: var(--muted);
    margin: 0.75em 0 0;
  }
  button:disabled {
    opacity: 0.55;
    cursor: not-allowed;
  }
  .chips.target {
    margin-top: -0.5em;
  }
  label.chip {
    display: inline-flex;
    align-items: center;
    gap: 0.4em;
    margin: 0;
    font-size: 0.8em;
    font-weight: 400;
    letter-spacing: normal;
    text-transform: none;
    color: var(--ink);
  }
  .chip select, .chip input {
    display: inline-block;
    width: auto;
    font-family: var(--mono);
    font-size: 1em;
    padding: 0 0.2em;
    border: none;
    border-radius: 0;
    background: transparent;
    color: inherit;
  }
  .opened, .refused, .blocked {
    margin: 0.75em 0 0;
    font-size: 0.9em;
  }
  .opened a {
    color: var(--primary);
    font-family: var(--mono);
  }
  .refused, .blocked {
    color: var(--rejected);
    font-weight: 600;
  }
  .zone-header + .hint {
    margin-top: 0.5em;
  }
  @media (max-width: 960px) {
    .top, .bottom {
      grid-template-columns: 1fr;
    }
  }
</style>
