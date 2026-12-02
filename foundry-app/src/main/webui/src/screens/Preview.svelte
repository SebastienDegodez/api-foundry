<script>
  // The preview before delivery (PRD §19, Prévisualisation avant PR; E1.10):
  // the files that would leave (zone 2) with their diff and why each change
  // was made (zone 3), the pull request title and description, which can still
  // be rewritten (zone 4), and the checks (zone 5). Opening it produces nothing.
  import { onMount } from 'svelte';
  import { proposalPath } from '../lib/foundry.js';
  import { techniqueLabel } from '../lib/labels.js';
  import { checkLines, fileStatus, noAi, operationCount } from '../lib/preview.js';

  let { api, label, labels, proposalId, approved, download, onBack, onApprove, onRefusal, onClear } = $props();

  let preview = $state(null);
  let selectedFile = $state(0);
  let title = $state('');
  let body = $state('');

  let file = $derived(preview?.files[selectedFile] ?? { path: '', diff: [] });
  let algorithms = $derived([...new Set((preview?.changes ?? []).map(change => change.algorithm).filter(Boolean))]);

  function describe(description) {
    title = description.title;
    body = description.body;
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

  function why(change) {
    const technique = techniqueLabel(labels, change.reason);
    const reason = change.algorithm ? `${technique}, ${change.algorithm}` : technique;
    return label('ui.preview.change', change.operation, change.itemName, reason);
  }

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
        <a class="button" href={download}>{label('ui.download')}</a>
      {:else}
        <button type="button" class="primary" onclick={onApprove}>{label('ui.approve')}</button>
      {/if}
    </div>
  </div>
  {#if preview}
    <div class="chips">
      <span class="chip">{label('ui.preview.proposedBy')} <code>{algorithms.join(' · ') || '—'}</code></span>
      {#if noAi(preview.checks.checks)}<span class="chip">{label('ui.preview.noAi')}</span>{/if}
      <span class="chip decision">{label('ui.preview.decision')}</span>
    </div>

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
            {#each checkLines(preview.checks.checks) as check (check.name)}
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
    font-size: 0.85rem;
    color: var(--muted);
    margin-bottom: 0.75rem;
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
    gap: 1rem;
  }
  .zone-header h2 {
    font-size: 1.3rem;
  }
  .zone-header p {
    margin: 0.2rem 0 0;
  }
  .actions {
    display: flex;
    gap: 0.5rem;
    align-items: flex-start;
  }
  button, .button {
    font: inherit;
    font-weight: 600;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--muted);
    border-radius: 4px;
    padding: 0.5rem 1rem;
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
    gap: 0.5rem;
    margin: 0.75rem 0 1rem;
  }
  .chip.decision {
    border-color: var(--primary);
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
  .bottom {
    display: grid;
    grid-template-columns: minmax(0, 1.4fr) minmax(0, 1fr);
    gap: 1rem;
    margin-top: 1rem;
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
    font-size: 0.75rem;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    margin: 1rem 0 0.5rem;
  }
  ul {
    list-style: none;
    margin: 0;
    padding: 0;
    display: grid;
    gap: 0.5rem;
  }
  .file {
    width: 100%;
    text-align: left;
    font-weight: 400;
    background: var(--soft);
    border: 1px solid transparent;
    display: grid;
    gap: 0.3rem;
    overflow-wrap: anywhere;
  }
  .file[aria-pressed='true'] {
    background: var(--selected);
    border-color: var(--primary);
  }
  .file-line {
    display: flex;
    gap: 0.5rem;
    align-items: baseline;
    font-size: 0.85rem;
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
    max-height: 28rem;
    overflow: auto;
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.5rem 0;
    font-family: var(--mono);
    font-size: 0.8rem;
    margin: 0;
  }
  #preview-diff div {
    padding: 0 0.75rem;
    white-space: pre;
  }
  #preview-diff .added {
    background: #e6f4e3;
    color: var(--accepted);
  }
  #preview-diff .removed {
    background: #fbe5e6;
    color: var(--rejected);
  }
  #preview-changes {
    list-style: disc;
    padding-left: 1.2rem;
    font-size: 0.9rem;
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
    font-size: 0.75rem;
    font-weight: 600;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    margin: 0.75rem 0 0.3rem;
  }
  input, textarea {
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
  #preview-save {
    margin-top: 0.75rem;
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
    padding: 0.6rem 0.75rem;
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
    margin: 0.2rem 0 0;
    font-size: 0.8rem;
  }
  .hint {
    font-size: 0.8rem;
    color: var(--muted);
    margin: 0.75rem 0 0;
  }
  @media (max-width: 960px) {
    .top, .bottom {
      grid-template-columns: 1fr;
    }
  }
</style>
