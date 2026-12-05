Feature: Open the examples pull request from the review
  Lina, QA, opens the pull request of the examples she accepted without opening git:
  the pull request carries the title and description she reviewed, and its link is
  traced in her team's journal. A failed check or a repository her team does not
  reach opens nothing (E1.5, E1.13, PRD §11 Audit, §11 Isolation).

  Background:
    Given the proposal of Claims API 0.9 holds 6 examples Lina accepted
    And Lina reviewed the pull request title "foundry: examples for Claims API 0.9" and description "Six examples reviewed by Lina."

  @AC-02 @walking-skeleton @happy-path
  Scenario: S1_Lina opens the pull request and its link is traced in the journal
    When Lina opens the pull request onto "main" of "claims/claims-api"
    Then the forge opened the pull request titled "foundry: examples for Claims API 0.9" described "Six examples reviewed by Lina."
    And the journal traces 6 openings of "https://github.com/claims/claims-api/pull/1" by "Lina"

  @AC-03 @error-case
  Scenario: S2_Lina's opening is refused while a check fails, naming the check
    Given the check "APIExamples valid against the v1alpha1 schema" fails on "operations.POST /claims"
    When Lina opens the pull request onto "main" of "claims/claims-api"
    Then nothing is opened and the refusal names the failed check "APIExamples valid against the v1alpha1 schema"
    And the journal traces no opening

  @AC-03 @error-case
  Scenario: S3_Lina's opening onto a repository bound to another team is refused
    Given an administrator bound "payments/order-api" to the team "payments-team"
    When Lina opens the pull request onto "main" of "payments/order-api"
    Then nothing is opened and the refusal names the repository "payments/order-api" of the team "payments-team"
    And the journal traces no opening

  @AC-03 @error-case
  Scenario: S4_Lina's opening onto a repository her team does not reach is refused
    When Lina opens the pull request onto "main" of "claims/legacy-claims"
    Then nothing is opened and the refusal says Foundry does not reach "main" of "claims/legacy-claims"
    And the journal traces no opening
