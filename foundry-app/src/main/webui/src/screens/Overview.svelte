<script>
  // The Overview (PRD §19, Vue d'ensemble), with what is built: the coverage of
  // the proposal under review (zone 7, and its operations in the main column),
  // asked again after each decision since a rejected example no longer covers.
  import { coveragePath } from '../lib/coverage.js';
  import Coverage from './overview/Coverage.svelte';
  import OperationCoverage from './overview/OperationCoverage.svelte';

  let { api, label, labels, proposal, onRefusal } = $props();

  let coverage = $state(null);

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
</script>

<section class="overview" aria-label={label('ui.tab.overview')}>
  <div class="main">
    <OperationCoverage {label} {labels} {coverage} />
  </div>
  <div class="side">
    <Coverage {label} {labels} {coverage} />
  </div>
</section>

<style>
  .overview {
    display: grid;
    grid-template-columns: minmax(0, 1.75fr) minmax(0, 1fr);
    gap: 1rem;
    align-items: start;
  }
  @media (max-width: 860px) {
    .overview {
      grid-template-columns: minmax(0, 1fr);
    }
  }
</style>
