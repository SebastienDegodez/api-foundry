# The team's scenarios for Claims API 1.0 (contracts/claims-api-1.0.yaml). Each scenario names its operation with a tag;
# each row of its Examples becomes one example. A cell gives the field of the same name its value, after the contract's
# own example or enumeration (PRD §9): kind, outcome and status are enumerated in the contract, so they are not here.
Feature: Sinistres

  Lina, gestionnaire de sinistres, déclare, consulte et clôt les sinistres des assurés.

  @operation:POST_/claims
  Scenario: Déclarer un sinistre
    When Lina déclare un sinistre sur le contrat <policyId>, survenu le <occurredOn> et estimé à <estimatedAmount> euros

    Examples:
      | id    | policyId | occurredOn | estimatedAmount | description                       |
      | CL-71 | POL-1042 | 2026-11-02 | 1850            | Dégât des eaux dans la cuisine    |
      | CL-72 | POL-2210 | 2026-11-14 | 640             | Rétroviseur arraché sur un parking |
      | CL-73 | POL-3305 | 2026-12-01 | 320             | Bagage perdu à l'aéroport         |

  @operation:GET_/claims/{claimId}
  Scenario: Consulter un sinistre
    When Lina consulte le sinistre <claimId>

    Examples:
      | claimId | policyId | occurredOn | estimatedAmount |
      | CL-71   | POL-1042 | 2026-11-02 | 1850            |

  @operation:POST_/claims/{claimId}/close
  Scenario: Clore un sinistre
    When Lina clôt le sinistre <claimId> en versant <paidAmount> euros

    Examples:
      | claimId | policyId | paidAmount |
      | CL-72   | POL-2210 | 610        |
