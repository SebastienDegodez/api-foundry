@grpc-examples
Feature: Générer les exemples d'un service gRPC depuis son fichier .proto

  Inès, QA de l'équipe paiements, obtient les exemples des méthodes de « RefundService » : le message envoyé et le message reçu,
  avec l'origine de chaque valeur, puis les relit et les livre comme ceux d'une API REST, pour que le mock réponde à toutes ses
  méthodes (PRD E1.11, E1.2, E1.8).

  Background:
    Given le fichier .proto de « RefundService », dont la méthode « CreateRefund » prend une raison
    And le dictionnaire de l'équipe donne la ville « Lyon »

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Inès obtient un exemple nominal et un par valeur de l'énumération, chacun avec sa technique et l'origine de ses valeurs
    When Inès génère les exemples du fichier
    Then « CreateRefund » a les exemples :
      | exemple                                                 | technique              | reason                    |
      | nominal                                                 | nominal                | REFUND_REASON_DUPLICATE   |
      | equivalence.partitions reason REFUND_REASON_UNSPECIFIED | equivalence-partitions | REFUND_REASON_UNSPECIFIED |
      | equivalence.partitions reason REFUND_REASON_DAMAGED     | equivalence-partitions | REFUND_REASON_DAMAGED     |
    And la raison des exemples par valeur vient de « technique equivalence.partitions v1 »
    And la ville de la réponse, « Lyon », vient du dictionnaire
    And chaque valeur de chaque exemple dit son origine
    And aucun dictionnaire n'est dit sans champ
    And le fichier APIExamples porte le nom « acme.payments.v1.RefundService », la version « v1 » et la seule opération « CreateRefund »

  @AC-01 @edge-case
  Scenario Outline: S2_Une méthode qui échange un flux ne reçoit aucun exemple, et l'écran dit pourquoi
    Given le service a aussi la méthode « <méthode> »
    When Inès génère les exemples du fichier
    Then aucun exemple n'est produit pour « <nom> »
    And l'écran en donne la raison « flux : aucun exemple n'est généré, car un exemple porte un seul message dans chaque sens et le mock de Microcks ne sert pas un flux en entier »
    And « CreateRefund » garde ses 3 exemples

    Examples:
      | méthode                                                 | nom          |
      | rpc FollowRefund (WatchRequest) returns (stream Refund) | FollowRefund |
      | rpc SendRefunds (stream Refund) returns (Refund)        | SendRefunds  |
      | rpc Exchange (stream Refund) returns (stream Refund)    | Exchange     |

  @AC-01 @edge-case
  Scenario: S24_Un service qui n'échange que des flux se lit, et l'écran dit pourquoi il n'a aucun exemple
    Given le service n'échange que des flux
    When Inès génère les exemples du fichier
    Then aucun exemple n'est produit pour « WatchRefunds »
    And le rapport donne la raison « stream-not-generated » pour « WatchRefunds »
    And la raison « stream-not-generated » n'accuse aucun champ de « WatchRefunds »
    And il range ce manque sous la technique « nominal »

  @AC-01 @edge-case
  Scenario Outline: S3_Chaque type du fichier s'écrit en JSON comme le mock le lit
    Given le message envoyé porte aussi « <champ> »
    When Inès génère les exemples du fichier
    Then la demande nominale écrit « <nom> » comme « <forme> »
    And aucun contrôle ne signale les exemples
    And le rapport n'annonce aucune valeur invalide laissée de côté pour « CreateRefund »

    Examples:
      | champ                                                          | nom         | forme                                 |
      | double rate = 9;                                               | rate        | [0-9]+(\.[0-9]+)?                     |
      | float rate = 9;                                                | rate        | [0-9]+(\.[0-9]+)?                     |
      | int32 quantity = 9;                                            | quantity    | [0-9]+                                |
      | sint32 quantity = 9;                                           | quantity    | [0-9]+                                |
      | sfixed32 quantity = 9;                                         | quantity    | [0-9]+                                |
      | uint32 quantity = 9;                                           | quantity    | [0-9]+                                |
      | fixed32 quantity = 9;                                          | quantity    | [0-9]+                                |
      | int64 amount_cents = 9;                                        | amountCents | "[1-9][0-9]{0,2}"                     |
      | sint64 amount_cents = 9;                                       | amountCents | "[1-9][0-9]{0,2}"                     |
      | sfixed64 amount_cents = 9;                                     | amountCents | "[1-9][0-9]{0,2}"                     |
      | uint64 amount_cents = 9;                                       | amountCents | "[1-9][0-9]{0,2}"                     |
      | fixed64 amount_cents = 9;                                      | amountCents | "[1-9][0-9]{0,2}"                     |
      | bool partial = 9;                                              | partial     | true\|false                           |
      | google.protobuf.Timestamp asked_at = 9;                        | askedAt     | "2026-[0-9-]+T[0-9:]+Z"               |
      | google.protobuf.Duration delay = 9;                            | delay       | "[1-9][0-9]{0,2}s"                    |
      | google.protobuf.Int64Value total = 9;                          | total       | "[1-9][0-9]{0,2}"                     |
      | google.protobuf.UInt64Value total = 9;                         | total       | "[1-9][0-9]{0,2}"                     |
      | google.protobuf.Int32Value total = 9;                          | total       | [0-9]+                                |
      | google.protobuf.UInt32Value total = 9;                         | total       | [0-9]+                                |
      | google.protobuf.DoubleValue total = 9;                         | total       | [0-9]+(\.[0-9]+)?                     |
      | google.protobuf.FloatValue total = 9;                          | total       | [0-9]+(\.[0-9]+)?                     |
      | google.protobuf.BoolValue total = 9;                           | total       | true\|false                           |
      | google.protobuf.StringValue city = 9;                          | city        | "Lyon"                                |
      | google.protobuf.Empty nothing = 9;                             | nothing     | \{\}                                  |
      | google.protobuf.Struct details = 9;                            | details     | \{\}                                  |
      | map<string, int32> labels = 9;                                 | labels      | \{\}                                  |
      | map<string, bytes> blobs = 9;                                  | blobs       | \{\}                                  |
      | repeated int32 lines = 9;                                      | lines       | \[[0-9]+\]                            |
      | repeated google.protobuf.Any others = 9;                       | others      | \[\]                                  |
      | Line line = 9; message Line { int32 rank = 1; }                | line        | \{"rank":[0-9]+\}                     |
      | repeated Line lines = 9; message Line { int32 rank = 1; }      | lines       | \[\{"rank":[0-9]+\}\]                 |
      | int32 rank = 9 [json_name = "place", deprecated = true];       | place       | [0-9]+                                |
      | int32 rank = 9 [deprecated = true, json_name = "place"];       | place       | [0-9]+                                |

  @AC-01 @edge-case
  Scenario Outline: S4_Une valeur que rien ne donne n'est jamais inventée : elle est signalée à compléter
    Given le message envoyé porte aussi « <champ> »
    When Inès génère les exemples du fichier
    Then la demande nominale ne porte pas « <nom> »
    And la valeur « request.body.<nom> » est signalée à compléter
    And aucun contrôle ne signale les exemples

    Examples:
      | champ                                    | nom        |
      | string motto = 9;                        | motto      |
      | bytes proof = 9;                         | proof      |
      | google.protobuf.BytesValue proof = 9;    | proof      |
      | google.protobuf.Any other = 9;           | other      |
      | google.protobuf.Value other = 9;         | other      |

  @AC-01 @edge-case
  Scenario: S5_Un champ facultatif sans valeur connue est laissé de côté sans rien signaler
    Given le message envoyé porte aussi « optional string motto = 9; »
    When Inès génère les exemples du fichier
    Then la demande nominale ne porte pas « motto »
    And rien n'est signalé à compléter

  @AC-01 @edge-case
  Scenario: S6_Un choix exclusif ne porte qu'un membre
    Given le message envoyé porte aussi « oneof destination { int32 card = 7; int32 wallet = 8; } oneof channel { int32 desk = 9; } »
    When Inès génère les exemples du fichier
    Then la demande nominale écrit « card » comme « [0-9]+ »
    And la demande nominale écrit « desk » comme « [0-9]+ »
    And la demande nominale ne porte pas « wallet »
    And aucun contrôle ne signale les exemples

  @AC-01 @edge-case
  Scenario Outline: S7_Un message qui se contient lui-même s'arrête
    Given le message envoyé porte aussi « <champ> »
    When Inès génère les exemples du fichier
    Then la demande nominale écrit « card » comme « <forme> »
    And aucun contrôle ne signale les exemples
    And le rapport n'annonce aucune valeur invalide laissée de côté pour « CreateRefund »

    Examples:
      | champ                                                                                    | forme                                    |
      | Card card = 9; message Card { int32 rank = 1; Card replaced_by = 2; }                    | \{"rank":[0-9]+,"replacedBy":\{\}\}      |
      | Card card = 9; message Card { int32 rank = 1; repeated Card others = 2; }                | \{"rank":[0-9]+,"others":\[(\{\})?\]\}   |

  @AC-01 @edge-case
  Scenario Outline: S8_Un type qu'aucun fichier ne déclare n'est jamais deviné : la méthode n'a pas d'exemple, et l'écran le dit
    Given le service a aussi la méthode « <méthode> »
    When Inès génère les exemples du fichier
    Then aucun exemple n'est produit pour « PayBack »
    And l'écran en donne la raison « un type de ses messages n'est pas dans le contrat lu : choisissez l'API dans Microcks, qui tient aussi les fichiers importés »
    And « CreateRefund » garde ses 3 exemples

    Examples:
      | méthode                                                                                                        |
      | rpc PayBack (acme.common.v1.Money) returns (Refund)                                                            |
      | rpc PayBack (Refund) returns (acme.common.v1.Money)                                                            |
      | rpc PayBack (Refund) returns (Paid); message Paid { Part part = 1; } message Part { acme.common.v1.Money m = 1; } |

  @AC-03 @error-case
  Scenario Outline: S9_Un fichier que Microcks n'importerait pas est refusé avant toute génération, et l'écran dit pourquoi
    Given le fichier porte la ligne de syntaxe « <ligne> »
    When Inès génère les exemples du fichier
    Then le fichier est refusé car Microcks n'importe que la ligne « syntax = "proto3"; »
    And aucun exemple n'est proposé

    Examples:
      | ligne                                    |
      | syntax = "proto2";                       |
      | syntax = 'proto3';                       |
      | syntax  =  "proto3" ;                    |
      | syntax = "proto3" ;                      |
      | syntax = "proto2"; // syntax = "proto3"; |

  @AC-03 @edge-case
  Scenario Outline: S34_Une ligne de syntaxe que Microcks lit est lue
    Given le fichier porte la ligne de syntaxe « <ligne> »
    When Inès génère les exemples du fichier
    Then « CreateRefund » garde ses 3 exemples

    Examples:
      | ligne                        |
      | syntax = "proto3";           |
      | syntax="proto3";             |
      | syntax = "proto3"; // proto3 |

  @AC-02 @error-case
  Scenario Outline: S10_Une correction hors du contrat est signalée comme pour le REST
    Given le message envoyé porte aussi « <champ> »
    When Inès génère les exemples du fichier
    And elle vérifie la valeur « <valeur> » pour « request.body.<nom> » dans « nominal » de « CreateRefund »
    Then Foundry répond « <raison> », en précisant « <précision> »

    Examples:
      | champ                                                         | nom         | valeur        | raison          | précision                                                                   |
      | bool partial = 9;                                             | reason      | PERDU         | OutOfEnum       | REFUND_REASON_UNSPECIFIED, REFUND_REASON_DUPLICATE, REFUND_REASON_DAMAGED   |
      | bool partial = 9;                                             | partial     | oui           | WrongType       | boolean                                                                     |
      | bool partial = 9;                                             | paymentId   | 12            | WrongType       | string                                                                      |
      | bool partial = 9;                                             | paymentId   |               | EmptyValue      |                                                                             |
      | int32 quantity = 9;                                           | quantity    | 2147483648    | AboveMaximum    | 2147483647                                                                  |
      | int32 quantity = 9;                                           | quantity    | -2147483649   | BelowMinimum    | -2147483648                                                                 |
      | uint32 quantity = 9;                                          | quantity    | 4294967296    | AboveMaximum    | 4294967295                                                                  |
      | uint32 quantity = 9;                                          | quantity    | -1            | BelowMinimum    | 0                                                                           |
      | int64 amount_cents = 9;                                       | amountCents | 12a           | PatternMismatch | ^-?[0-9]{1,19}$                                                             |
      | uint64 amount_cents = 9;                                      | amountCents | "-1"          | PatternMismatch | ^[0-9]{1,20}$                                                               |
      | google.protobuf.Duration delay = 9;                           | delay       | 5             | WrongType       | string                                                                      |
      | google.protobuf.Duration delay = 9;                           | delay       | 5 min         | PatternMismatch | ^-?[0-9]{1,12}(\.[0-9]{1,9})?s$                                             |
      | google.protobuf.Timestamp asked_at = 9;                       | askedAt     | hier          | FormatMismatch  | date-time                                                                   |

  @AC-02 @edge-case
  Scenario Outline: S11_Une correction que le contrat admet ne signale rien
    Given le message envoyé porte aussi « <champ> »
    When Inès génère les exemples du fichier
    And elle vérifie la valeur « <valeur> » pour « request.body.<nom> » dans « nominal » de « CreateRefund »
    Then Foundry ne signale rien

    Examples:
      | champ                                   | nom         | valeur                |
      | int32 quantity = 9;                     | quantity    | 2147483647            |
      | int32 quantity = 9;                     | quantity    | -2147483648           |
      | uint32 quantity = 9;                    | quantity    | 4294967295            |
      | uint32 quantity = 9;                    | quantity    | 0                     |
      | int64 amount_cents = 9;                 | amountCents | 1500                  |
      | int64 amount_cents = 9;                 | amountCents | "-9223372036854775808" |
      | uint64 amount_cents = 9;                | amountCents | "18446744073709551615" |
      | google.protobuf.Duration delay = 9;     | delay       | -1.5s                 |

  @AC-02 @happy-path
  Scenario: S12_Inès corrige un exemple, en refuse un, accepte les autres et livre un seul fichier
    When Inès génère les exemples du fichier
    Then la revue annonce les exemples d'un service gRPC
    When elle corrige « response.body.city » en « Metz » dans « nominal » de « CreateRefund »
    And elle refuse « equivalence.partitions reason REFUND_REASON_DAMAGED » de « CreateRefund »
    And elle accepte les autres exemples
    And elle ouvre la pull request
    Then les contrôles de la livraison sont passés
    And la pull request porte le fichier des exemples et celui des dispatchers
    And elle prévient que le fichier des dispatchers remplace celui que le dépôt aurait déjà, avec tout ce qu'il porte
    And l'écran le dit avant l'ouverture, et dit de fusionner à la main le fichier du ZIP
    And le fichier livré donne la ville « Metz » à « nominal » de « CreateRefund »
    And le fichier livré ne garde pas « equivalence.partitions reason REFUND_REASON_DAMAGED » de « CreateRefund »
    And le dispatcher livré de « CreateRefund » choisit entre « equivalence.partitions reason REFUND_REASON_UNSPECIFIED, nominal »
    And l'archive ZIP porte les mêmes fichiers

  @AC-02 @happy-path
  Scenario: S13_La ligne de commande produit les mêmes exemples que l'écran, et le dispatcher qui les distingue
    When Inès génère les exemples du fichier
    And le pipeline génère les exemples du même fichier
    Then le pipeline produit les mêmes exemples, octet pour octet
    And les mêmes dispatchers, octet pour octet

  @AC-03 @happy-path
  Scenario: S35_Quand un seul champ varie et que sa valeur zéro est la nominale, la règle se lit d'un coup d'œil
    Given le service a aussi la méthode « rpc Pay (Paid) returns (Paid); message Paid { Means paid_by = 1; } enum Means { CARD = 0; CASH = 1; WALLET = 2; } »
    When le pipeline génère les exemples du même fichier
    Then il écrit pour « Pay » le dispatcher « JSON_BODY », avec la règle :
      """
      {"exp":"/paidBy","operator":"equals","cases":{"CASH":"equivalence.partitions paidBy CASH","WALLET":"equivalence.partitions paidBy WALLET","default":"nominal"}}
      """

  @AC-03 @edge-case
  Scenario: S25_Une valeur zéro n'est jamais envoyée : le dispatcher, une fonction entière pour gRPC, la reconnaît à son absence
    Given le message envoyé porte aussi « Way way = 9; enum Way { WAY_UNSPECIFIED = 0; WAY_DESK = 1; } »
    When Inès génère les exemples du fichier
    And le pipeline génère les exemples du même fichier
    Then il écrit pour « CreateRefund » le dispatcher « JS », avec le script :
      """
      function process() {
      const at = (doc, pointer) => pointer.split('/').slice(1)
        .map((key) => key.replace(/~1/g, '/').replace(/~0/g, '~'))
        .reduce((node, key) => (node == null ? undefined : node[key]), doc);
      const raw = mockRequest.requestContent();
      let body;
      try { body = raw ? JSON.parse(raw) : undefined; } catch (e) { body = raw; }
      if (at(body, "/reason") === undefined) return "equivalence.partitions reason REFUND_REASON_UNSPECIFIED";
      if (["REFUND_REASON_DAMAGED"].includes(String(at(body, "/reason")))) return "equivalence.partitions reason REFUND_REASON_DAMAGED";
      if (at(body, "/way") === undefined) return "equivalence.partitions way WAY_UNSPECIFIED";
      return "nominal";
      }
      """

  @AC-02 @edge-case
  Scenario: S26_Le dispatcher que le dossier de l'API fixe déjà est gardé, comme pour le REST
    Given le dossier de l'API fixe déjà le dispatcher de « CreateRefund »
    When le pipeline génère les exemples du même fichier
    Then il garde ce dispatcher et n'en écrit aucun

  @AC-02 @error-case
  Scenario Outline: S14_Une technique sans objet pour un service gRPC est refusée, avec la raison
    When Inès demande la technique « <technique> » pour le fichier
    Then la génération est refusée par « la technique <technique> ne s'applique pas aux méthodes d'un service gRPC : un fichier .proto n'écrit ni borne, ni réponse d'erreur, ni état. Choisissez nominal ou equivalence-partitions »

    Examples:
      | technique           |
      | boundary-values     |
      | declared-error      |
      | constraint-negative |
      | state-transitions   |

  @AC-01 @happy-path
  Scenario: S15_Seule la technique demandée est appliquée
    When Inès demande la technique « equivalence-partitions » pour le fichier
    Then « CreateRefund » a 3 exemples, tous de cette technique
    And les fichiers de l'écran portent un dispatcher pour « CreateRefund »

  @AC-03 @edge-case
  Scenario Outline: S16_Le mock distingue les exemples, quels que soient les champs du message, avec les seuls fichiers de l'écran
    Given le message envoyé porte aussi « <champ> »
    When Inès génère les exemples du fichier
    Then les fichiers de l'écran portent un dispatcher pour « CreateRefund »
    And la revue n'annonce rien que le mock ne ferait pas

    Examples:
      | champ                                                       |
      | int32 quantity = 9;                                         |
      | RefundReason refund_reason = 9;                             |
      | RefundReason other = 9 [json_name = "ref"];                 |
      | repeated int32 lines = 9;                                   |
      | Line line = 9; message Line { RefundReason line_reason = 1; } |
      | bool partial = 9;                                           |

  @AC-03 @edge-case
  Scenario: S17_Une méthode à un seul exemple n'a besoin d'aucun dispatcher
    Given le service a aussi la méthode « rpc Pay (Paid) returns (Paid); message Paid { Line line = 1; } message Line { int32 rank = 1; } »
    When Inès génère les exemples du fichier
    Then les fichiers de l'écran ne portent pas de dispatcher pour « Pay »

  @AC-03 @edge-case
  Scenario: S27_Sans exemple nominal, le mock distingue encore les autres
    When Inès génère les exemples du fichier
    And elle refuse « nominal » de « CreateRefund »
    And elle accepte les autres exemples
    And elle ouvre la pull request
    Then le dispatcher livré de « CreateRefund » choisit entre « equivalence.partitions reason REFUND_REASON_DAMAGED, equivalence.partitions reason REFUND_REASON_UNSPECIFIED »

  @AC-03 @edge-case
  Scenario: S28_Le dispatcher suit la demande qu'Inès corrige, valeurs par défaut comprises
    Given le message envoyé porte aussi « int32 quantity = 9; bool partial = 10; int64 cents = 11; optional int32 rank = 13; google.protobuf.Int32Value total = 14; Line line = 16; oneof by { int32 desk = 17; } message Line { int32 rank = 1; } »
    When Inès génère les exemples du fichier
    And elle met à zéro dans « equivalence.partitions reason REFUND_REASON_DAMAGED » : « quantity, cents, rank, total, line.rank, desk », et « partial » à faux
    And elle accepte les autres exemples
    And elle ouvre la pull request
    Then le dispatcher livré de « CreateRefund » reconnaît « equivalence.partitions reason REFUND_REASON_DAMAGED » à :
      | valeur     | attendue              |
      | /reason    | REFUND_REASON_DAMAGED |
      | /quantity  |                       |
      | /partial   |                       |
      | /cents     |                       |
      | /rank      | 0                     |
      | /total     | 0                     |
      | /line/rank |                       |
      | /desk      | 0                     |

  @AC-03 @error-case
  Scenario: S29_Deux exemples de même demande bloquent la livraison : le mock ne rendrait jamais le second
    When Inès génère les exemples du fichier
    And elle corrige « request.body.reason » en « REFUND_REASON_DUPLICATE » dans « equivalence.partitions reason REFUND_REASON_DAMAGED » de « CreateRefund »
    And elle accepte les autres exemples
    Then la livraison est bloquée pour « equivalence.partitions reason REFUND_REASON_DAMAGED » de « CreateRefund », avec la cause « SameArgumentsAsBefore » et « nominal »

  @AC-03 @error-case
  Scenario: S36_Deux noms d'un même numéro sont la même demande pour le mock
    Given le service a aussi la méthode « rpc Pay (Paid) returns (Paid); message Paid { Means means = 1; } enum Means { option allow_alias = true; NONE = 0; CARD = 1; DEBIT = 1; CASH = 2; } »
    When Inès génère les exemples du fichier
    And elle corrige « request.body.means » en « DEBIT » dans « equivalence.partitions means CASH » de « Pay »
    And elle accepte les autres exemples
    Then la livraison est bloquée pour « equivalence.partitions means CASH » de « Pay », avec la cause « SameArgumentsAsBefore » et « equivalence.partitions means CARD »

  @AC-02 @edge-case
  Scenario: S30_Le dispatcher de la ligne de commande suit l'exemple que l'équipe a déjà corrigé dans son fichier
    Given le message envoyé porte aussi « map<string, int32> labels = 9; repeated google.protobuf.Any others = 10; int32 quantity = 11; »
    And le fichier de l'équipe garde « equivalence.partitions reason REFUND_REASON_DAMAGED » de « CreateRefund » avec la demande « {"paymentId":"p-7","reason":"REFUND_REASON_DUPLICATE"} »
    When le pipeline génère les exemples du même fichier
    Then il écrit pour « CreateRefund » un dispatcher qui lit « "p-7" »
    And il n'y lit ni « labels » ni « others », vides et donc jamais envoyés

  @AC-02 @edge-case
  Scenario: S37_Un exemple que l'équipe a écrit sans demande est celui du message vide
    Given le fichier de l'équipe garde « equivalence.partitions reason REFUND_REASON_UNSPECIFIED » de « CreateRefund », sans demande
    When le pipeline génère les exemples du même fichier
    Then il écrit pour « CreateRefund » un dispatcher qui lit « at(body, "/reason") === undefined »

  @AC-01 @error-case
  Scenario Outline: S31_Une méthode dont un message n'a pas de champ n'a pas d'exemple, et l'écran le dit ; les autres en ont
    Given le service a aussi la méthode « <méthode> »
    When Inès génère les exemples du fichier
    Then aucun exemple n'est produit pour « Say »
    And l'écran en donne la raison « un de ses messages est une valeur sans champ (StringValue, BoolValue, Any…) : aucun exemple n'est généré, car le fichier d'exemples de Microcks n'en porte pas seule »
    And « CreateRefund » garde ses 3 exemples
    And aucun contrôle ne signale les exemples

    Examples:
      | méthode                                             |
      | rpc Say (Refund) returns (google.protobuf.StringValue) |
      | rpc Say (Refund) returns (google.protobuf.BoolValue)   |
      | rpc Say (Refund) returns (google.protobuf.Int32Value)  |
      | rpc Say (Refund) returns (google.protobuf.BytesValue)  |
      | rpc Say (Refund) returns (google.protobuf.Any)         |
      | rpc Say (Refund) returns (google.protobuf.Value)       |
      | rpc Say (Refund) returns (google.protobuf.ListValue)   |
      | rpc Say (Refund) returns (google.protobuf.FieldMask)   |
      | rpc Say (Refund) returns (google.protobuf.Timestamp)   |
      | rpc Say (google.protobuf.StringValue) returns (Refund) |

  @AC-01 @edge-case
  Scenario Outline: S32_L'exemple nominal porte une vraie valeur, et chaque numéro un seul exemple
    Given le service a aussi la méthode « rpc Pay (Paid) returns (Paid); message Paid { Means means = 1; } enum Means { <valeurs> } »
    When Inès génère les exemples du fichier
    Then « Pay » a pour « means » les valeurs « <exemples> »

    Examples:
      | valeurs                                                            | exemples                  |
      | M_UNSPECIFIED = 0; CARD = 1; CASH = 2;                             | CARD, M_UNSPECIFIED, CASH |
      | M_UNKNOWN = 0; CARD = 1; CASH = 2;                                 | CARD, M_UNKNOWN, CASH     |
      | UNKNOWN = 0; CARD = 1;                                             | CARD, UNKNOWN             |
      | UNSPECIFIED = 0; CARD = 1;                                         | CARD, UNSPECIFIED         |
      | M_NONE = 0; CARD = 1;                                              | M_NONE, CARD              |
      | NOTUNKNOWN = 0; CARD = 1;                                          | NOTUNKNOWN, CARD          |
      | M_UNSPECIFIED = 0;                                                 | M_UNSPECIFIED             |
      | CARD = 0; M_UNKNOWN = 1;                                           | CARD, M_UNKNOWN           |
      | option allow_alias = true; NONE = 0; CARD = 1; DEBIT = 1; CASH = 2; | NONE, CARD, CASH          |
      | option allow_alias = true; M_UNKNOWN = 0; NONE = 0; CARD = 1;      | CARD, M_UNKNOWN           |

  @AC-03 @edge-case
  Scenario: S18_Une réponse que Microcks évaluerait au lieu de la donner n'est pas livrée
    Given le dictionnaire de l'équipe donne la devise « {{ now() }} »
    And le service a aussi la méthode « rpc Pay (RefundRequest) returns (Paid); message Paid { string motto = 1; } »
    When Inès génère les exemples du fichier
    Then aucun exemple n'est produit pour « Pay »
    And le rapport donne la raison « answer-read-by-microcks » pour « Pay »
    And la raison « answer-read-by-microcks » n'accuse aucun champ de « Pay »
    And il dit la technique de chaque exemple écarté de « Pay » : « nominal, equivalence-partitions »
    And « CreateRefund » garde ses 3 exemples

  @AC-03 @error-case
  Scenario: S19_Une correction que Microcks ne rendrait pas bloque la livraison
    When Inès génère les exemples du fichier
    And elle corrige « response.body.city » en « {{ now() }} » dans « nominal » de « CreateRefund »
    And elle accepte les autres exemples
    Then la livraison est bloquée pour « nominal » de « CreateRefund », avec la cause « NotAnsweredAsWritten » et « response »

  @AC-03 @edge-case
  Scenario Outline: S20_Une génération trop grande s'arrête à sa borne, et dit ce qu'elle laisse
    Given le service a aussi une méthode « Many » dont l'énumération a <valeurs> valeurs
    When Inès génère les exemples du fichier
    Then <exemples> exemples par valeur sont proposés
    And le rapport <annonce> des exemples laissés de côté pour « Many »

    Examples:
      | valeurs | exemples | annonce       |
      | 4997    | 4998     | n'annonce pas |
      | 4998    | 4998     | annonce       |

  @AC-01 @happy-path
  Scenario: S21_Foundry dit qu'un contrat est un service gRPC, et nomme ses méthodes
    When Inès charge le fichier
    Then Foundry annonce le service gRPC « acme.payments.v1.RefundService », version « v1 », avec les méthodes « CreateRefund, WatchRefunds »

  @AC-01 @error-case
  Scenario Outline: S22_Un fichier dont Microcks ne tirerait pas un service nommé est refusé
    Given le fichier <cas>
    When Inès charge le fichier
    Then le fichier est refusé par « et le fichier .proto d'un seul service gRPC, dans un package »

    Examples:
      | cas                              |
      | ne déclare aucun service         |
      | déclare un second service        |
      | déclare un service vide          |
      | n'a pas de package               |
      | ne se lit pas                    |
      | donne deux fois le même nom JSON |

  @AC-04 @happy-path
  Scenario: S23_L'écran « Générer » dit que rien ne vient du trafic
    Then l'écran « Générer » dit d'un service gRPC : « Ces exemples viennent du contrat, pas du trafic : les messages ne sont pas dans les traces que Foundry lit. »

  @AC-01 @edge-case
  Scenario Outline: S38_Une méthode qui prend ou rend un objet libre de Google ou un message vide a son exemple
    Given le service a aussi la méthode « <méthode> »
    When Inès génère les exemples du fichier
    Then « Say » garde ses 1 exemples
    And aucun contrôle ne signale les exemples

    Examples:
      | méthode                                                          |
      | rpc Say (google.protobuf.Struct) returns (google.protobuf.Empty) |
      | rpc Say (google.protobuf.Empty) returns (google.protobuf.Struct) |

  @AC-02 @edge-case
  Scenario: S39_Quand un seul exemple reste, aucun dispatcher n'est livré
    When Inès génère les exemples du fichier
    And elle refuse « equivalence.partitions reason REFUND_REASON_DAMAGED » de « CreateRefund »
    And elle refuse « equivalence.partitions reason REFUND_REASON_UNSPECIFIED » de « CreateRefund »
    And elle accepte les autres exemples
    And elle ouvre la pull request
    Then la pull request porte le seul fichier des exemples

  @AC-02 @edge-case
  Scenario: S40_Le retrait d'un exemple accepté automatiquement propose un dispatcher qui ne le nomme plus
    Given le service a aussi la méthode « rpc Pay (Paid) returns (Paid); message Paid { Means paid_by = 1; } enum Means { CARD = 0; CASH = 1; WALLET = 2; } »
    When Inès génère les exemples du fichier
    And l'équipe laisse Foundry accepter les exemples
    And elle accepte les autres exemples
    And elle approuve la proposition
    And elle annule l'acceptation automatique de « equivalence.partitions paidBy WALLET » de « Pay »
    Then le dispatcher du retrait de « Pay » choisit entre « equivalence.partitions paidBy CASH, nominal »

  # Microcks 1.16.0 retire les blancs autour d'une ligne avant de la lire.
  @AC-03 @edge-case
  Scenario: S41_Une ligne de syntaxe en retrait est lue
    Given le fichier porte la ligne de syntaxe «   syntax = "proto3"; »
    When Inès génère les exemples du fichier
    Then « CreateRefund » garde ses 3 exemples
