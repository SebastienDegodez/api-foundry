Feature: Sinistres

  @operation:GET_/claims/{claimId}
  Scenario: Consulter un sinistre
    When Lina consulte le sinistre <claimId>

    Examples:
      | claimId |
      | CL-7    |

  @operation:POST_/claims
  Scenario: Déclarer un sinistre
    When Lina déclare un sinistre <kind>

    Examples:
      | id   | kind |
      | CL-8 | home |

  @operation:POST_/claims/{claimId}/close
  Scenario: Clore un sinistre
    When Lina clôt le sinistre CL-7
