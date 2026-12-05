<script>
  // The preview of a contract correction before its pull request (PRD §19,
  // Prévisualisation avant PR, zones 1 to 4; E1.9, E1.15): the header with
  // Back, the download of the corrected contract and « Open PR » (1), the one
  // file (2), its diff cut into hunks and why each change (3), the pull request
  // title and description (4). The compatibility of the corrected contract by
  // diff.classifier v1 (E1.14) is next to the file (2) and under the diff (3):
  // a breaking change is an alert, a risky one a warning, each with the
  // suggested version. The pull request opens only on the repository
  // the contract was read from, its primary source (E2.4); a contract read in
  // Microcks is downloaded instead. The actions stay at the top right, and the
  // pull request once opened is linked right under them. The checks of E1.10 on
  // the fixed contract and the pull request text sit next to the pull request
  // (zone 5), and the field-level differences of the compatibility open on a
  // page of their own (Détail d'un écart, zones 1 and 2). Every figure comes
  // from the HTTP resources.
  import { forgeName } from '../lib/context.js';
  import { refusalText } from '../lib/foundry.js';
  import { compatibilityChange, correctedFileName, correctionChecks, correctionPullRequestPath, hunkLine, hunks,
    proposedBy, reason, suggestedVersion } from '../lib/correction.js';
  import CompatibilityDifferences from './CompatibilityDifferences.svelte';

  // A contract updated to its traffic (E2.10, E2.13) opens here too: its crumb
  // names the screen it came from and its pull request has its own path.
  let { api, label, labels, preview, onBack, crumb = null, pullRequestPath = null } = $props();

  let opened = $state(null);
  let refused = $state(null);
  let opening = $state(false);
  let view = $state('changes');

  let cut = $derived(hunks(preview.diff));
  let reasons = $derived(preview.corrections.map(correction => reason(label, labels, correction)));
  let compatibility = $derived(preview.compatibility);
  let changes = $derived(compatibility.changes.map(change => compatibilityChange(label, change)));
  let version = $derived(suggestedVersion(label, compatibility));
  let checks = $derived(correctionChecks(label, preview.checks));
  let forge = $derived(preview.target.forge ? forgeName(preview.target.forge) : '');

  async function open() {
    opening = true;
    try {
      opened = await api.post(pullRequestPath ?? correctionPullRequestPath(preview.contract, preview.digest), {});
      refused = null;
    } catch (error) {
      refused = error;
    } finally {
      opening = false;
    }
  }

  function download() {
    const href = URL.createObjectURL(new Blob([preview.revised], { type: 'application/yaml' }));
    const link = document.createElement('a');
    link.href = href;
    link.download = correctedFileName(preview.path);
    link.click();
    URL.revokeObjectURL(href);
  }
</script>

{#if view === 'differences'}
<CompatibilityDifferences {label} {preview} onBack={() => (view = 'changes')} onAudit={onBack} />
{:else}
<section id="correction" class="correction" aria-labelledby="correction-heading">
  <nav class="crumbs" aria-label={label('ui.preview.crumbs')}>
    <button type="button" class="link" onclick={onBack}>{crumb ?? label('ui.tab.audit')}</button> / {label(
      'ui.preview.proposed')}
  </nav>
  <div class="zone-header">
    <div>
      <h2 id="correction-heading">{label('ui.correction.heading')}</h2>
      <p>{label('ui.correction.headingIntro')}</p>
    </div>
    <div class="actions">
      <button type="button" onclick={onBack}>{label('ui.back')}</button>
      <button type="button" onclick={download}>{label('ui.correction.download')}</button>
      {#if preview.deliverable}
        <button type="button" class="primary" onclick={open} disabled={opening || opened || !preview.checks?.deliverable}>
          {label('ui.correction.open', forge)}</button>
      {/if}
    </div>
  </div>
  {#if opened}
    <p class="opened" role="status">{label('ui.correction.opened')} <a href={opened.address}>{opened.address}</a></p>
  {/if}
  {#if refused}<p class="refused" role="alert">{refusalText(label, labels, refused)}</p>{/if}

  <div class="chips">
    <span class="chip">{label('ui.preview.proposedBy')} <code>{proposedBy(preview) || '—'}</code></span>
    <span class="chip">{label('ui.preview.noAi')}</span>
    <span class="chip decision">{label('ui.preview.decision')}</span>
  </div>
  <div class="chips">
    {#if preview.target.repository}
      <span class="chip">{label('ui.correction.target')} <code>{preview.target.repository}</code></span>
      <span class="chip">{label('ui.correction.base')} <code>{preview.target.base}</code></span>
      {#if preview.branch}<span class="chip">{label('ui.correction.branch')} <code>{preview.branch}</code></span>{/if}
    {:else}
      <span class="chip">{label('ui.correction.source')} <code>Microcks</code></span>
    {/if}
  </div>
  {#if compatibility.compatibility === 'breaking'}
    <p id="compatibility-alert" class="alert breaking" role="alert"><strong>✕ {label('ui.compatibility.verdict.breaking')}
      · {version}</strong> {label('ui.compatibility.alert.breaking')}</p>
  {:else if compatibility.compatibility === 'unavailable'}
    <p id="compatibility-alert" class="alert risky" role="status"><strong>! {label(
      'ui.compatibility.verdict.unavailable')}</strong> {version}</p>
  {:else if compatibility.compatibility === 'risky'}
    <p id="compatibility-alert" class="alert risky" role="status"><strong>! {label('ui.compatibility.verdict.risky')}
      · {version}</strong> {label('ui.compatibility.alert.risky')}</p>
  {/if}
  {#if !preview.deliverable}
    <p id="correction-not-deliverable" class="banner" role="status">{label(preview.source === 'microcks'
      ? 'ui.correction.microcksOnly' : 'ui.correction.notDeliverable')}</p>
  {/if}

  <div class="top">
    <section class="card files" aria-labelledby="correction-files-heading">
      <h3 id="correction-files-heading">{label('ui.preview.files', 1)}</h3>
      <div class="file">
        <code>{preview.path}</code>
        <span class="file-line">
          <span class="status">{label('ui.preview.file.modified')}</span>
          <span class="lines"><span class="added-count">+{preview.addedLines}</span> <span
            class="removed-count">−{preview.removedLines}</span></span>
        </span>
        <span id="file-compatibility" class="verdict {compatibility.compatibility}">{label(
          `ui.compatibility.verdict.${compatibility.compatibility}`)} · {version}</span>
        {#if changes.length}<button type="button" class="link small" onclick={() => (view = 'differences')}>{label(
          'ui.correction.differencesLink')}</button>{/if}
      </div>
    </section>

    <section class="card diff" aria-labelledby="correction-diff-heading">
      <h3 id="correction-diff-heading"><code>{preview.path}</code></h3>
      <pre id="correction-diff">{#each cut as hunk, at (at)}<div class="hunk">{hunk.header}</div>{#each hunk.lines as line, index (index)}<div
        class={line.kind.toLowerCase()}>{hunkLine(line)}</div>{/each}{/each}</pre>
      <h4>{label('ui.preview.why')}</h4>
      <ul id="correction-reasons">
        {#each reasons as why, index (index)}
          <li class:left={!why.corrected}><span class="message">{why.message}</span>
            <span class="where">· {why.place}{#if why.line > 0} · {label('ui.correction.line', why.line)}{/if}</span>
            <span class="outcome">{why.corrected ? '✓' : '!'} {why.outcome}</span></li>
        {/each}
      </ul>
      <h4 id="compatibility-heading">{label('ui.compatibility.title')} · <code>{compatibility.algorithm}</code></h4>
      <p id="compatibility-verdict" class="verdict {compatibility.compatibility}">{label(
        `ui.compatibility.verdict.${compatibility.compatibility}`)} · {version}
        {#if changes.length}<button id="differences-link" type="button" class="link" onclick={() => (view = 'differences')}
          >{label('ui.correction.differencesLink')}</button>{/if}</p>
      {#if changes.length}
        <ul id="compatibility-changes">
          {#each changes as change, index (index)}
            <li class={change.verdict}><span class="message">{change.text}</span>
              <span class="where">· {change.where}</span>
              <span class="change-verdict">{change.verdict === 'breaking' ? '✕' : change.verdict === 'risky' ? '!' : '✓'}
                {change.label}</span></li>
          {/each}
        </ul>
      {:else if compatibility.compatibility !== 'unavailable'}
        <p id="compatibility-none" class="where">{label('ui.compatibility.none')}</p>
      {/if}
    </section>
  </div>

  <div class="bottom" class:alone={!preview.deliverable}>
    <section class="card pull-request" aria-labelledby="correction-pull-request-heading">
      <h3 id="correction-pull-request-heading">{label('ui.preview.pullRequest')}</h3>
      <label for="correction-title">{label('ui.preview.title')}</label>
      <input id="correction-title" type="text" readonly value={preview.title}>
      <label for="correction-body">{label('ui.preview.description')}</label>
      <textarea id="correction-body" rows="12" readonly value={preview.body}></textarea>
    </section>

    {#if preview.deliverable}
    <section class="card checks" aria-labelledby="correction-checks-heading">
      <h3 id="correction-checks-heading">{label('ui.correction.checks')}</h3>
      <table id="correction-checks" aria-labelledby="correction-checks-heading">
        <thead>
          <tr><th scope="col">{label('ui.preview.check')}</th><th scope="col">{label('ui.preview.result')}</th></tr>
        </thead>
        <tbody>
          {#each checks as check (check.check)}
            <tr class={check.outcome}>
              <td>{check.name}
                {#each check.findings as finding, index (index)}<p class="finding">{finding}</p>{/each}</td>
              <td class="outcome">{check.mark} {check.result}</td>
            </tr>
          {/each}
        </tbody>
      </table>
      <p class="hint">{label('ui.correction.checks.hint')}</p>
    </section>
    {/if}
  </div>
</section>
{/if}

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
    display: grid;
    grid-template-columns: minmax(0, 1fr) auto;
    gap: 1em;
    align-items: start;
  }
  .zone-header h2 {
    font-size: 1.3em;
  }
  .zone-header p {
    margin: 0.2em 0 0;
  }
  .actions {
    display: flex;
    flex-wrap: wrap;
    justify-content: flex-end;
    gap: 0.5em;
    align-items: flex-start;
  }
  button {
    font: inherit;
    font-weight: 600;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--muted);
    border-radius: 4px;
    padding: 0.5em 1em;
    cursor: pointer;
  }
  .primary {
    color: var(--primary-ink);
    background: var(--primary);
    border-color: var(--primary);
  }
  .primary:disabled {
    opacity: 0.7;
    cursor: default;
  }
  .chips {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5em;
    margin: 0.75em 0 0;
  }
  .chips + .chips {
    margin-bottom: 1em;
  }
  .chip {
    font-size: 0.8em;
    border: 1px solid var(--muted);
    border-radius: 999px;
    padding: 0.15em 0.7em;
    background: var(--surface);
  }
  .chip.decision {
    border-color: var(--primary);
  }
  .banner {
    margin: 0 0 1em;
    padding: 0.5em 0.75em;
    background: var(--banner);
    border: 1px solid var(--banner-line);
    border-radius: 6px;
    font-size: 0.9em;
  }
  .top {
    display: grid;
    grid-template-columns: minmax(14em, 1fr) minmax(0, 2.2fr);
    gap: 1em;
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
  .file {
    display: grid;
    gap: 0.3em;
    padding: 0.6em 0.9em;
    border: 1px solid var(--primary);
    border-radius: 4px;
    background: var(--selected);
    overflow-wrap: anywhere;
  }
  .file-line {
    display: flex;
    gap: 0.5em;
    align-items: baseline;
    font-size: 0.85em;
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
  #correction-diff {
    max-height: 28em;
    overflow: auto;
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.5em 0;
    font-family: var(--mono);
    font-size: 0.8em;
    margin: 0;
  }
  #correction-diff div {
    padding: 0 0.75em;
    white-space: pre;
  }
  #correction-diff .hunk {
    color: var(--muted);
  }
  #correction-diff .added {
    background: var(--added);
    color: var(--accepted);
  }
  #correction-diff .removed {
    background: var(--removed);
    color: var(--rejected);
  }
  #correction-reasons {
    margin: 0;
    padding-left: 1.2em;
    display: grid;
    gap: 0.4em;
    font-size: 0.9em;
  }
  .where {
    color: var(--muted);
  }
  .outcome {
    display: block;
    color: var(--accepted);
  }
  .left .outcome {
    color: var(--ai);
  }
  .bottom {
    display: grid;
    grid-template-columns: minmax(0, 1.4fr) minmax(0, 1fr);
    gap: 1em;
    align-items: start;
    margin-top: 1em;
  }
  .small {
    font-size: 0.85em;
    justify-self: start;
  }
  #differences-link {
    margin-left: 0.5em;
    font-weight: 500;
  }
  table {
    width: 100%;
    border-collapse: collapse;
    font-size: 0.95em;
  }
  th {
    text-align: left;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0.5em 0.75em 0.75em 0;
    border-bottom: 1px solid var(--line);
  }
  td {
    padding: 0.75em 0.75em 0.75em 0;
    border-bottom: 1px solid var(--line);
    vertical-align: top;
  }
  .checks .outcome {
    font-weight: 600;
    white-space: nowrap;
    color: var(--accepted);
  }
  .checks .failed .outcome, .finding {
    color: var(--rejected);
  }
  .bottom.alone {
    grid-template-columns: minmax(0, 1fr);
  }
  .checks .not-applicable .outcome {
    color: var(--muted);
    font-weight: 400;
  }
  .checks .flagged .outcome {
    color: var(--ai);
  }
  .finding {
    margin: 0.2em 0 0;
    font-size: 0.85em;
  }
  .hint {
    margin: 0.75em 0 0;
    font-size: 0.85em;
    color: var(--muted);
  }
  .alert {
    margin: 0 0 1em;
    padding: 0.5em 0.75em;
    border-radius: 6px;
    font-size: 0.9em;
    border: 1px solid currentColor;
  }
  .alert.breaking {
    color: var(--rejected);
    background: var(--removed);
  }
  .alert.risky {
    color: var(--ai);
    background: var(--banner);
  }
  .verdict {
    font-size: 0.85em;
    font-weight: 600;
    color: var(--accepted);
  }
  .verdict.breaking {
    color: var(--rejected);
  }
  .verdict.risky {
    color: var(--ai);
  }
  .verdict.unavailable {
    color: var(--ai);
  }
  .verdict.unchanged {
    color: var(--muted);
  }
  #compatibility-verdict {
    margin: 0 0 0.5em;
  }
  #compatibility-changes {
    margin: 0;
    padding-left: 1.2em;
    display: grid;
    gap: 0.4em;
    font-size: 0.9em;
  }
  .change-verdict {
    font-weight: 600;
    color: var(--accepted);
  }
  .breaking .change-verdict {
    color: var(--rejected);
  }
  .risky .change-verdict {
    color: var(--ai);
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
  .refused {
    margin: 0.75em 0 0;
    font-weight: 600;
    color: var(--rejected);
  }
  .opened {
    margin: 0.75em 0 0;
    padding: 0.6em 0.9em;
    font-weight: 600;
    color: var(--accepted);
    background: var(--added);
    border: 1px solid currentColor;
    border-radius: 6px;
  }
  .opened a {
    color: var(--primary);
  }
  @media (max-width: 960px) {
    .top, .bottom, .zone-header {
      grid-template-columns: 1fr;
    }
  }
</style>
