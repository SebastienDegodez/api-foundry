@grpc-method
Feature: Karim trouve un service gRPC au catalogue et lit ses méthodes

  Le catalogue range un service gRPC à côté des autres API. La page d'une méthode dit le message envoyé et le message reçu : le nom,
  le numéro et le type de chaque champ, s'il est une liste, s'il fait partie d'un choix exclusif. Elle dit le sens d'un flux, ce que
  le mock en rend, et donne le fichier .proto et une commande à copier. Ce que Foundry ne sait pas lire se dit, sans champ inventé
  (PRD du portail, FR-101, FR-103 et FR-105).

  Background:
    Given acme.payments.v1.RefundService v1, service gRPC de payments-team, dont Microcks tient le fichier :
      """
      syntax = "proto3";

      package acme.payments.v1;

      import "acme/common/v1/money.proto";
      import "google/protobuf/duration.proto";
      import "google/protobuf/empty.proto";
      import "google/protobuf/timestamp.proto";

      // Les remboursements d'un paiement
      service RefundService {
        // Rembourse un paiement
        rpc CreateRefund (RefundRequest) returns (RefundReply);
        // Suit les remboursements d'un paiement
        rpc WatchRefunds (WatchRequest) returns (stream RefundReply);
        rpc SendReceipts (stream Receipt) returns (google.protobuf.Empty);
        rpc Reconcile (stream Receipt) returns (stream RefundReply) {
          option deprecated = true;
        }
      }

      /* Le remboursement
       * demandé */
      message RefundRequest {
        reserved 4, 10 to 12;
        reserved "currency";
        // Le paiement remboursé
        string payment_id = 1;
        acme.common.v1.Money amount = 2;
        repeated string reasons = 3;
        map<string, string> labels = 5;
        optional string note = 6;
        oneof destination {
          Card card = 7;
          string iban = 8; // Le compte du client
        }
        string comment = 9 [deprecated = true];

        message Card {
          string last_digits = 1;
          // La carte qui la remplace
          Card replaced_by = 2;
        }
      }

      message RefundReply {
        string refund_id = 1;
        Status status = 2;
        google.protobuf.Timestamp created_at = 3;
      }

      // L'état d'un remboursement
      enum Status {
        STATUS_UNSPECIFIED = 0;
        STATUS_PENDING = 1; // Le remboursement attend la banque
        STATUS_DONE = 2;
        STATUS_LOST = 3 [deprecated = true];
      }

      message WatchRequest {
        string payment_id = 1;
        google.protobuf.Duration during = 2;
      }

      message Receipt {
        string refund_id = 1;
        bytes document = 2;
        int64 size = 3;
      }
      """
    And le fichier importé acme/common/v1/money.proto :
      """
      syntax = "proto3";

      package acme.common.v1;

      // Un montant dans une devise
      message Money {
        // La devise, sur trois lettres
        string currency_code = 1;
        int64 units = 2;
      }
      """

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Karim trouve le service au catalogue, par le filtre gRPC
    When Karim filtre le catalogue sur gRPC
    Then il lit le service acme.payments.v1.RefundService, version v1
    And le filtre offre « REST, EVENT, GRAPHQL, GRPC »

  @AC-01 @AC-03 @happy-path
  Scenario: S2_Karim lit les méthodes du service, avec leur description et le sens de leurs flux
    When Karim ouvre la page du service
    Then le service dit « Les remboursements d'un paiement »
    And il lit les méthodes :
      | méthode      | description                           | envoyé en flux | reçu en flux | dépréciée |
      | CreateRefund | Rembourse un paiement                 | non            | non          | non       |
      | WatchRefunds | Suit les remboursements d'un paiement | non            | oui          | non       |
      | SendReceipts |                                       | oui            | non          | non       |
      | Reconcile    |                                       | oui            | oui          | oui       |

  @AC-02 @happy-path
  Scenario: S3_Karim lit chaque champ du message qu'il envoie
    When Karim ouvre la méthode CreateRefund
    Then la méthode dit « Rembourse un paiement »
    And il envoie le message RefundRequest, « Le remboursement demandé »
    And le message envoyé RefundRequest a les champs :
      | numéro | nom        | type                 | présence   | choix       | sens                  | déprécié |
      | 1      | payment_id | string               | simple     |             | Le paiement remboursé | non      |
      | 2      | amount     | acme.common.v1.Money | simple     |             |                       | non      |
      | 3      | reasons    | string               | liste      |             |                       | non      |
      | 5      | labels     | map<string, string>  | table      |             |                       | non      |
      | 6      | note       | string               | facultatif |             |                       | non      |
      | 7      | card       | RefundRequest.Card   | choix      | destination |                       | non      |
      | 8      | iban       | string               | choix      | destination | Le compte du client   | non      |
      | 9      | comment    | string               | simple     |             |                       | oui      |
    And le message envoyé RefundRequest réserve « 4, 10 to 12, currency »

  @AC-02 @happy-path
  Scenario: S4_Les messages que d'autres nomment se lisent chacun une fois, même un message qui se contient
    When Karim ouvre la méthode CreateRefund
    Then il lit les messages envoyés « RefundRequest, acme.common.v1.Money, RefundRequest.Card »
    And le message envoyé acme.common.v1.Money a les champs :
      | numéro | nom           | type   | présence | choix | sens                         | déprécié |
      | 1      | currency_code | string | simple   |       | La devise, sur trois lettres | non      |
      | 2      | units         | int64  | simple   |       |                              | non      |
    And le message envoyé RefundRequest.Card a les champs :
      | numéro | nom         | type               | présence | choix | sens                     | déprécié |
      | 1      | last_digits | string             | simple   |       |                          | non      |
      | 2      | replaced_by | RefundRequest.Card | simple   |       | La carte qui la remplace | non      |

  @AC-02 @happy-path
  Scenario: S5_Karim lit le message qu'il reçoit et les valeurs d'une énumération
    When Karim ouvre la méthode CreateRefund
    Then il lit les messages reçus « RefundReply »
    And l'énumération Status, « L'état d'un remboursement », a les valeurs :
      | numéro | valeur             | sens                             | déprécié |
      | 0      | STATUS_UNSPECIFIED |                                  | non      |
      | 1      | STATUS_PENDING     | Le remboursement attend la banque | non      |
      | 2      | STATUS_DONE        |                                  | non      |
      | 3      | STATUS_LOST        |                                  | oui      |

  @AC-02 @edge
  Scenario: S6_Un type de Google garde son nom, et sa page n'ouvre pas ses champs
    When Karim ouvre la méthode WatchRefunds
    Then il lit les messages envoyés « WatchRequest »
    And le champ envoyé during a le type google.protobuf.Duration, connu de tous

  @AC-03 @happy-path
  Scenario Outline: S7_Une méthode dit le sens de son flux, et ce que le mock en rend
    When Karim ouvre la méthode <méthode>
    Then les messages envoyés arrivent <envoi>, ceux reçus <réception>
    And la page dit que le mock <mock>

    Examples:
      | méthode      | envoi    | réception | mock                                                 |
      | CreateRefund | seuls    | seuls     | sert la méthode entière                              |
      | WatchRefunds | seuls    | en flux   | ne rend qu'un message, puis ferme le flux            |
      | SendReceipts | en flux  | seuls     | n'accepte qu'un message                              |
      | Reconcile    | en flux  | en flux   | n'accepte qu'un message et n'en rend qu'un           |

  @AC-04 @happy-path
  Scenario: S8_Karim télécharge le fichier .proto tel que Microcks le tient
    When Karim télécharge le contrat du service
    Then il reçoit « acme.payments.v1.RefundService-v1.proto », identique au fichier que Microcks tient
    And la page du service propose de le télécharger, et nomme le fichier importé « acme/common/v1/money.proto »

  @AC-04 @happy-path
  Scenario: S9_Karim copie une commande grpcurl, dont il donne l'adresse
    When Karim ouvre la méthode CreateRefund
    Then il copie le message :
      """
      {
        "payment_id": "string",
        "amount": {
          "currency_code": "string",
          "units": "1"
        },
        "reasons": [
          "string"
        ],
        "labels": {
          "string": "string"
        },
        "note": "string",
        "card": {
          "last_digits": "string"
        }
      }
      """
    And il copie la commande :
      """
      grpcurl -plaintext \
        -d '{"payment_id":"string","amount":{"currency_code":"string","units":"1"},"reasons":["string"],"labels":{"string":"string"},"note":"string","card":{"last_digits":"string"}}' \
        "$MOCK_GRPC" 'acme.payments.v1.RefundService/CreateRefund'
      """
    And la page du service ne donne aucune adresse de mock

  @AC-04 @error
  Scenario: S10_Un nom écrit pour sortir de la commande reste du texte
    Given un champ de RefundRequest nommé « x'; echo INJECTED; echo '$(echo INJECTED) »
    When Karim ouvre la méthode CreateRefund
    Then la commande, lue par un shell, n'est qu'un grpcurl avec le même message

  @AC-02 @error
  Scenario: S11_Un fichier importé que Microcks ne tient pas est nommé, sans champ inventé
    Given Microcks ne tient pas le fichier acme/common/v1/money.proto
    When Karim ouvre la méthode CreateRefund
    Then la page dit qu'il manque le fichier « acme/common/v1/money.proto »
    And le champ envoyé amount a le type acme.common.v1.Money, introuvable
    And il lit les messages envoyés « RefundRequest, RefundRequest.Card »
    And le message à copier ne donne pas amount

  @AC-02 @error
  Scenario Outline: S12_Un contrat que Foundry ne lit pas se dit, et les méthodes restent
    Given Microcks tient pour le service <contrat>
    When Karim ouvre la méthode CreateRefund
    Then la page dit que le contrat est illisible, sans message ni commande
    And le service garde ses méthodes, sans description

    Examples:
      | contrat                                  |
      | un descripteur illisible                 |
      | un fichier en proto2                     |
      | aucun descripteur                        |
      | un descripteur sans ce service           |
      | un message imbriqué sur 200 niveaux      |

  @AC-02 @error
  Scenario: S13_Une méthode que le contrat ne décrit pas se dit
    Given Microcks sert aussi la méthode Cancel
    When Karim ouvre la méthode Cancel
    Then la page dit que le contrat ne décrit pas cette méthode

  @AC-02 @edge
  Scenario: S14_Avant la première lecture du contrat, la page dit qu'elle attend la prochaine passe
    Given une passe faite avant que Foundry lise les services gRPC
    When Karim ouvre la méthode CreateRefund
    Then la page dit que la prochaine passe lira la méthode

  @AC-02 @error
  Scenario: S15_Microcks ne répond plus, la page garde la dernière lecture
    Given Microcks ne répond plus après une passe
    When Karim ouvre la méthode CreateRefund
    Then la méthode dit « Rembourse un paiement »

  @AC-02 @error
  Scenario: S16_Une méthode inconnue est introuvable, et la page nomme celles du service
    When Karim ouvre la méthode Inconnue
    Then il lit que la méthode est introuvable, et celles que le service sert

  @AC-05 @error
  Scenario: S17_Un service privé à une autre équipe répond comme un service inconnu
    Given le service est privé à payments-team
    When Karim ouvre la méthode CreateRefund
    Then il reçoit la même réponse que pour une API qui n'existe pas

  @AC-05 @error
  Scenario: S18_Un service sans propriétaire ne se lit pas
    Given le service n'a pas de propriétaire
    When Karim ouvre la méthode CreateRefund
    Then il lit qu'aucune équipe ne possède l'API

  @AC-05 @error
  Scenario: S19_Un partenaire n'ouvre pas la page interne, et ses vues ne disent rien du contrat
    Given le service est public, et ouvert à Lumen Bank
    When Léa, de Lumen Bank, ouvre la méthode CreateRefund
    Then elle est refusée
    And ni la page de Léa ni la page publique ne disent un champ ou une description du contrat
