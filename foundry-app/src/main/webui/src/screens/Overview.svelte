<script>
  // The overview Microcks shows (PRD §19, Vue d'ensemble intégrée à Microcks;
  // E5.6), zone by zone: waiting for a decision (1), traffic listener (2),
  // contracts (3), open divergences (4), how proposals were built (5),
  // contract vs traffic (6) with the coverage by operation, coverage by technique (7), deliveries (8) and the
  // decision log (9). Zones 1 and 5 count every proposal of the team space not
  // yet approved (SummarizeOpenProposals), so they hold after a reload. Read
  // only, from the HTTP resources; a zone whose feature
  // is not built yet shows its empty state, never an invented figure.
  import { onMount } from 'svelte';
  import { COVERAGE } from '../lib/contractCoverage.js';
  import { coveragePath } from '../lib/coverage.js';
  import { automaticallyAccepted, automaticallyMerged, builtBy, byTeamRule, deliveries, latestEntries, pullRequests } from '../lib/overview.js';
  import { forgeName } from '../lib/context.js';
  import { clockTime } from '../lib/review.js';
  import ContractCoverage from './divergences/ContractCoverage.svelte';
  import Coverage from './overview/Coverage.svelte';
  import OperationCoverage from './overview/OperationCoverage.svelte';

  let { api, label, labels, proposal, open, language, onRefusal } = $props();

  let journal = $state([]);
  let contracts = $state(null);
  let traffic = $state(null);
  let pending = $derived(open?.pendingItems ?? 0);
  let share = $derived(builtBy(open));
  let delivered = $derived(deliveries(journal));
  let changes = $state([]);
  let opened = $derived(pullRequests(journal, changes));
  let latest = $derived(latestEntries(journal));
  // Zone 9: what the team's rule accepted on its own (E4.3), and whether it is on.
  let teamRule = $state(false);
  let autoAccepted = $derived(automaticallyAccepted(journal));
  // And the pull requests it merged on its own, when the team allows it.
  let mergeRule = $state(false);
  let autoMerged = $derived(automaticallyMerged(journal));
  let coverage = $state(null);
  // Coverage belongs to the proposal open in this page; without one, the zones
  // say so, in step with the team-space figures of zones 1 and 5.
  let noCoverage = $derived(!proposal && open?.openProposals
    ? label('ui.overview.coverage.elsewhere', open.openProposals) : label('ui.coverage.empty'));

  $effect(() => {
    const shown = proposal;
    if (!shown) {
      coverage = null;
      return;
    }
    api.ask(coveragePath(shown.proposalId))
      .then(answer => {
        if (proposal === shown) {
          coverage = answer;
        }
      })
      .catch(error => onRefusal(error.message));
  });

  onMount(async () => {
    await Promise.all([
      api.ask('/api/decisions').then(body => {
        journal = body.entries;
        teamRule = body.automaticAcceptance === true;
        mergeRule = body.automaticMerge === true;
      }).catch(() => { journal = []; }),
      api.ask('/api/contract-changes').then(body => { changes = body.changes; }).catch(() => { changes = []; }),
      api.ask('/api/microcks/apis').then(apis => { contracts = apis.length; }).catch(() => { contracts = null; }),
      api.ask(COVERAGE).then(body => { traffic = body; }).catch(() => { traffic = null; })
    ]);
  });
</script>

<section class="overview" aria-label={label('ui.tab.overview')}>
  <section class="zone waiting" aria-labelledby="waiting-title">
    <div class="waiting-text">
      <h2 id="waiting-title">{label('ui.overview.waiting')}</h2>
      <p>{label('ui.overview.waiting.intro')}</p>
    </div>
    <p class="tile"><strong id="pending-count">{pending}</strong><span>{label('ui.overview.toReview')}</span></p>
  </section>

  <div class="cards">
    <section class="zone card" aria-labelledby="traffic-title">
      <h3 id="traffic-title" class="eyebrow">{label('ui.overview.traffic')}</h3>
      <p class="status"><span class="dot" aria-hidden="true"></span>{label('ui.overview.traffic.off')}</p>
      <p class="hint">{label('ui.overview.traffic.hint')}</p>
    </section>
    <section class="zone card" aria-labelledby="contracts-title">
      <h3 id="contracts-title" class="eyebrow">{label('ui.overview.contracts')}</h3>
      <p id="contracts-count" class="figure">{contracts ?? '—'}</p>
      <p class="hint">{contracts === null ? label('ui.microcks.unavailable')
        : label('ui.overview.contracts.microcks', contracts)}</p>
    </section>
    <section class="zone card" aria-labelledby="divergences-title">
      <h3 id="divergences-title" class="eyebrow">{label('ui.overview.divergences')}</h3>
      <p class="figure">—</p>
      <p class="hint">{label('ui.overview.divergences.none')}</p>
    </section>
    <section class="zone card" aria-labelledby="built-title">
      <h3 id="built-title" class="eyebrow">{label('ui.overview.builtBy')}</h3>
      {#if share}
        <p class="figure">{share.algorithms}%</p>
        <p class="hint">{label('ui.overview.builtBy.share', share.ai)}</p>
      {:else}
        <p class="figure">—</p>
        <p class="hint">{label('ui.overview.builtBy.none')}</p>
      {/if}
    </section>
  </div>

  <div class="columns">
    <div class="main">
      <section class="zone panel contract-traffic" aria-labelledby="contract-traffic-title">
        <h3 id="contract-traffic-title">{label('ui.overview.contractVsTraffic')}</h3>
        {#if traffic}
          <ContractCoverage coverage={traffic} {label} compact empty={label('ui.overview.contractVsTraffic.none')} />
        {:else}
          <table>
            <thead>
              <tr>
                <th scope="col">{label('ui.overview.column.api')}</th>
                <th scope="col">{label('ui.overview.column.operation')}</th>
                <th scope="col">{label('ui.overview.column.finding')}</th>
                <th scope="col">{label('ui.overview.column.impact')}</th>
              </tr>
            </thead>
            <tbody>
              <tr><td colspan="4" class="empty">{label('ui.overview.contractVsTraffic.none')}</td></tr>
            </tbody>
          </table>
        {/if}
      </section>
      <OperationCoverage {label} {labels} {coverage} empty={noCoverage} />
    </div>

    <div class="side">
      <Coverage {label} {labels} {coverage} empty={noCoverage} />

      <section class="zone panel" aria-labelledby="deliveries-title">
        <h3 id="deliveries-title">{label('ui.overview.deliveries')}</h3>
        {#if opened.length}
          <ul id="delivered-pull-requests" class="rows">
            {#each opened as pullRequest (pullRequest.address)}
              <li><span><span class="muted">{forgeName(pullRequest.forge)}</span>
                <a class="mono" href={pullRequest.address} target="_blank" rel="noopener">#{pullRequest.number}</a>
                <span class="muted">{label(`ui.overview.deliveries.kind.${pullRequest.kind}`)}{#if pullRequest.file}
                  <code>{pullRequest.file}</code>{/if}</span></span>
                <span class="done">{pullRequest.merged ? `✓ ${label('ui.overview.deliveries.merged')}`
                  : label('ui.overview.deliveries.opened')}</span></li>
            {/each}
          </ul>
        {/if}
        {#if delivered.length}
          <ul class="rows">
            {#each delivered as delivery (delivery.archiveName)}
              <li><span><span class="muted">{label('ui.overview.deliveries.zip')}</span>
                <a class="mono" href={api.url(delivery.href)} data-download>{delivery.archiveName}</a></span>
                <span class="done">✓ {label('ui.overview.deliveries.ready')}</span></li>
            {/each}
          </ul>
        {:else if !opened.length}
          <p class="empty">{label('ui.overview.deliveries.none')}</p>
        {/if}
      </section>

      <section id="decision-log" class="zone panel" aria-labelledby="log-title">
        <h3 id="log-title">{label('ui.overview.log')}</h3>
        {#if latest.length}
          <ul class="log">
            {#each latest as entry, index (index)}
              <li><strong>{byTeamRule(entry) ? label('ui.overview.log.teamRule')
                : entry.reviewer}</strong> {label(`ui.overview.log.${entry.decision}`, entry.itemName)}
                <span class="muted">· {entry.operation} · {clockTime(entry.decidedAt, language)}</span></li>
            {/each}
          </ul>
        {:else}
          <p class="empty">{label('ui.overview.log.none')}</p>
        {/if}
        <p id="team-rule" class="team-rule"><strong>{label('ui.overview.log.teamRule')}</strong>
          {label('ui.overview.log.teamRuleSummary', autoAccepted)}
          <span class="muted">· {label(teamRule ? 'ui.overview.log.teamRuleOn' : 'ui.overview.log.teamRuleOff')}</span></p>
        <p id="merge-rule" class="team-rule"><strong>{label('ui.overview.log.teamRule')}</strong>
          {label('ui.overview.log.mergeRuleSummary', autoMerged)}
          <span class="muted">· {label(mergeRule ? 'ui.overview.log.mergeRuleOn' : 'ui.overview.log.mergeRuleOff')}</span></p>
      </section>
    </div>
  </div>
</section>

<style>
  .overview {
    display: grid;
    gap: 1em;
  }
  h2, h3 {
    margin: 0;
    color: var(--ink);
  }
  p {
    margin: 0;
  }
  .zone {
    border: 1px solid var(--line);
    border-radius: 8px;
    background: var(--surface);
  }
  .waiting {
    display: flex;
    flex-wrap: wrap;
    gap: 1em;
    align-items: center;
    justify-content: space-between;
    padding: 1em 1.25em;
    background: var(--banner);
    border-color: var(--banner-line);
  }
  .waiting-text {
    flex: 1 1 22em;
  }
  .waiting h2 {
    font-size: 1.2em;
    font-weight: 600;
  }
  .tile {
    display: grid;
    min-width: 9em;
    padding: 0.75em 1em;
    border: 1px solid var(--line);
    border-radius: 8px;
    background: var(--surface);
  }
  .tile strong {
    font-size: 1.5em;
    line-height: 1.2;
  }
  .tile span, .hint, .muted, .empty {
    color: var(--muted);
    font-size: 0.85em;
  }
  .cards {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(14em, 1fr));
    gap: 1em;
  }
  .card {
    padding: 1em 1.25em;
    display: grid;
    align-content: start;
    gap: 0.35em;
  }
  .eyebrow {
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
  }
  .figure {
    font-size: 1.9em;
    font-weight: 700;
    line-height: 1.2;
  }
  .status {
    display: flex;
    gap: 0.4em;
    align-items: center;
    font-weight: 600;
    color: var(--muted);
  }
  .dot {
    width: 0.55em;
    height: 0.55em;
    border-radius: 50%;
    background: var(--line);
  }
  .columns {
    display: grid;
    grid-template-columns: minmax(0, 1.8fr) minmax(0, 1fr);
    gap: 1em;
    align-items: start;
  }
  .main, .side {
    display: grid;
    gap: 1em;
  }
  .panel {
    padding: 1em 1.25em;
    display: grid;
    gap: 0.75em;
  }
  .panel h3 {
    font-size: 1.1em;
    font-weight: 600;
  }
  table {
    width: 100%;
    border-collapse: collapse;
  }
  th {
    text-align: left;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0.5em 0.5em 0.5em 0;
    border-bottom: 1px solid var(--line);
  }
  td.empty {
    padding: 1.25em 0;
  }
  ul {
    list-style: none;
    margin: 0;
    padding: 0;
    display: grid;
    gap: 0.6em;
  }
  .team-rule {
    margin-top: 0.6em;
    color: var(--ink);
  }
  .rows li {
    display: flex;
    justify-content: space-between;
    gap: 0.5em;
    flex-wrap: wrap;
  }
  .mono {
    font-family: var(--mono);
    font-size: 0.85em;
    color: var(--primary);
  }
  .done {
    color: var(--accepted);
    font-weight: 600;
    font-size: 0.85em;
  }
  @media (max-width: 900px) {
    .columns {
      grid-template-columns: 1fr;
    }
  }
</style>
