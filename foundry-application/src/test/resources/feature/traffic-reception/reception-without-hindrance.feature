@traffic-reception
Feature: Recevoir l'OTLP en gRPC et en JSON sans gêner l'émetteur

  Nadia, ingénieure plateforme, branche le Collector de chaque équipe tel qu'il est : gRPC, HTTP/protobuf ou HTTP/JSON
  donnent les mêmes spans (E2.1). Une file bornée de spans sépare la réception de la conservation des échanges
  (§11 Scalabilité) : Foundry répond dès qu'un export est mis en file et, la file pleine, refuse temporairement avec un
  délai de reprise pour que le Collector rejoue. Une équipe coupe sa réception sans effet sur l'application observée
  (E2.5, §11 Innocuité). Les décodages gRPC et JSON, le port 4317, un Collector standard et une application
  instrumentée sont prouvés par les tests de foundry-infrastructure et de foundry-app.

  Background:
    Given l'administrateur a délivré le jeton « fdy_5b0e9c71d4a2e83f2a » à payments-team et « fdy_c1a1m5c1a1m5c1a1m5 » à claims-team
    And une file de réception de 2000 spans

  @AC-01 @happy-path
  Scenario: S11_La même lecture d'Eclair exportée en protobuf puis en JSON donne deux fois le même échange
    When le Collector de payments-team exporte une lecture d'Eclair en protobuf, puis la même en JSON
    And Foundry garde les exports de la file
    Then payments-team voit 2 échanges identiques « GET /pastry/Eclair », statut 200, corps de réponse « {"name":"Eclair","price":3.2} »

  @AC-01 @error-case
  Scenario: S12_Un export JSON lu comme du protobuf est refusé comme illisible et rien n'est mis en file
    When le Collector de payments-team exporte une lecture d'Eclair en JSON annoncée comme du protobuf
    Then l'export est refusé comme illisible
    And la file de réception ne tient aucun span

  @AC-02 @happy-path
  Scenario: S13_La file pleine refuse l'export avec un délai de reprise, puis le Collector le rejoue sans perte
    Given la file de réception tient déjà 2000 spans de claims-team
    When le Collector de payments-team exporte 500 lectures d'Eclair
    Then l'export est refusé temporairement, avec un délai de reprise de 1 seconde
    And payments-team ne voit aucun échange reçu
    When Foundry garde les exports de la file
    And le Collector de payments-team rejoue le même export
    And Foundry garde les exports de la file
    Then payments-team voit 500 échanges reçus
    And claims-team voit 2000 échanges reçus

  @AC-02 @edge-case
  Scenario: S14_Une équipe ne tient pas plus de la moitié de la file, une autre y entre encore
    Given la file de réception tient déjà 1000 spans de payments-team
    When le Collector de payments-team exporte 1 lecture d'Eclair
    Then l'export est refusé temporairement, avec un délai de reprise de 1 seconde
    When le Collector de claims-team exporte 1000 lectures d'Eclair
    Then l'export est mis en file
    And la file de réception tient 2000 spans

  @AC-02 @edge-case
  Scenario: S15_Une file vide prend un export plus grand qu'elle, pour qu'aucun export n'attende sans fin
    When le Collector de payments-team exporte 2500 lectures d'Eclair
    Then l'export est mis en file
    When Foundry garde les exports de la file
    Then payments-team voit 2500 échanges reçus
    And la file de réception ne tient aucun span

  @AC-03 @error-case
  Scenario: S16_La réception coupée pour payments-team refuse ses exports sans les lire et ne garde rien
    Given payments-team, dont la configuration coupe la réception
    When le Collector de payments-team exporte une lecture d'Eclair en protobuf
    Then l'export est refusé : la réception de payments-team est coupée, avec un délai de reprise de 3600 secondes
    And l'export n'a pas été lu
    And la file de réception ne tient aucun span
    And payments-team ne voit aucun échange reçu
    And le récepteur de payments-team se montre coupé
    When le Collector de claims-team exporte 1 lecture d'Eclair
    Then l'export est mis en file

  @AC-02 @edge-case
  Scenario: S17_Dès que la file n'est pas vide, le premier export d'une équipe ne dépasse pas non plus la moitié de la file
    Given la file de réception tient déjà 100 spans de claims-team
    When le Collector de payments-team exporte 1001 lectures d'Eclair
    Then l'export est refusé temporairement, avec un délai de reprise de 1 seconde
    When le Collector de payments-team exporte 1000 lectures d'Eclair
    Then l'export est mis en file
    And la file de réception tient 1100 spans
