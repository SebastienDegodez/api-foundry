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
      | exemple                                               | technique              | reason                    |
      | nominal                                               | nominal                | REFUND_REASON_UNSPECIFIED |
      | equivalence.partitions reason REFUND_REASON_DUPLICATE | equivalence-partitions | REFUND_REASON_DUPLICATE   |
      | equivalence.partitions reason REFUND_REASON_DAMAGED   | equivalence-partitions | REFUND_REASON_DAMAGED     |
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

  @AC-01 @edge-case
  Scenario: S9_En proto2, un champ obligatoire est toujours présent, et sa suppression est refusée
    Given le fichier est écrit en proto2, où chaque champ est obligatoire
    When Inès génère les exemples du fichier
    Then la demande nominale écrit « paymentId » comme « ".+" »
    And aucun contrôle ne signale les exemples
    When elle vérifie la valeur « » pour « request.body.paymentId » dans « nominal » de « CreateRefund »
    Then Foundry répond « RequiredField », en précisant « »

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
    And la pull request porte un seul fichier APIExamples
    And le fichier livré donne la ville « Metz » à « nominal » de « CreateRefund »
    And le fichier livré ne garde pas « equivalence.partitions reason REFUND_REASON_DAMAGED » de « CreateRefund »
    And l'archive ZIP porte le même fichier

  @AC-02 @happy-path
  Scenario: S13_La ligne de commande produit les mêmes exemples que l'écran, et le dispatcher qui les distingue
    When Inès génère les exemples du fichier
    And le pipeline génère les exemples du même fichier
    Then le pipeline produit les mêmes exemples, octet pour octet
    And il écrit pour « CreateRefund » le dispatcher « JSON_BODY », avec la règle :
      """
      {"exp":"/reason","operator":"equals","cases":{"REFUND_REASON_DUPLICATE":"equivalence.partitions reason REFUND_REASON_DUPLICATE","REFUND_REASON_DAMAGED":"equivalence.partitions reason REFUND_REASON_DAMAGED","default":"nominal"}}
      """

  @AC-03 @edge-case
  Scenario: S25_Quand deux champs varient, le dispatcher est une fonction entière, comme Microcks la lit pour gRPC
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
      if (["REFUND_REASON_DUPLICATE"].includes(String(at(body, "/reason")))) return "equivalence.partitions reason REFUND_REASON_DUPLICATE";
      if (["REFUND_REASON_DAMAGED"].includes(String(at(body, "/reason")))) return "equivalence.partitions reason REFUND_REASON_DAMAGED";
      if (["WAY_DESK"].includes(String(at(body, "/way")))) return "equivalence.partitions way WAY_DESK";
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

  @AC-03 @edge-case
  Scenario Outline: S16_L'écran prévient quand le fichier d'exemples seul ne suffit pas au mock pour les distinguer
    Given le message envoyé porte aussi « <champ> »
    When Inès génère les exemples du fichier
    Then la revue <avis> pour « CreateRefund » que le mock a besoin d'un dispatcher

    Examples:
      | champ                                            | avis              |
      | int32 quantity = 9;                              | ne prévient pas   |
      | optional string city = 9;                        | ne prévient pas   |
      | oneof destination { string city = 9; }           | ne prévient pas   |
      | repeated int32 lines = 9;                        | prévient          |
      | map<string, int32> labels = 9;                   | prévient          |
      | google.protobuf.Timestamp asked_at = 9;          | prévient          |
      | Line line = 9; message Line { int32 rank = 1; }  | prévient          |
      | bool partial = 9;                                | prévient          |
      | RefundReason other = 9;                          | prévient          |

  @AC-03 @edge-case
  Scenario: S17_Une méthode à un seul exemple n'a besoin d'aucun dispatcher
    Given le service a aussi la méthode « rpc Pay (Paid) returns (Paid); message Paid { Line line = 1; } message Line { int32 rank = 1; } »
    When Inès génère les exemples du fichier
    Then la revue ne prévient pas pour « Pay » que le mock a besoin d'un dispatcher

  @AC-03 @edge-case
  Scenario: S18_Une réponse que Microcks évaluerait au lieu de la donner n'est pas livrée
    Given le dictionnaire de l'équipe donne la devise « {{ now() }} »
    And le service a aussi la méthode « rpc Pay (RefundRequest) returns (Paid); message Paid { string motto = 1; } »
    When Inès génère les exemples du fichier
    Then aucun exemple n'est produit pour « Pay »
    And le rapport donne la raison « answer-read-by-microcks » pour « Pay »
    And il dit la technique de chaque exemple écarté de « Pay » : « nominal, equivalence-partitions »
    And « CreateRefund » garde ses 3 exemples

  @AC-03 @error-case
  Scenario: S19_Une correction que Microcks ne rendrait pas bloque la livraison
    When Inès génère les exemples du fichier
    And elle corrige « response.body.city » en « {{ now() }} » dans « nominal » de « CreateRefund »
    And elle accepte les autres exemples
    Then la livraison est bloquée pour « nominal » de « CreateRefund », avec la cause « NotAnsweredAsWritten »

  @AC-03 @edge-case
  Scenario Outline: S20_Une génération trop grande s'arrête à sa borne, et dit ce qu'elle laisse
    Given le service a aussi une méthode « Many » dont l'énumération a <valeurs> valeurs
    When Inès génère les exemples du fichier
    Then <exemples> exemples par valeur sont proposés
    And le rapport <annonce> des exemples laissés de côté pour « Many »

    Examples:
      | valeurs | exemples | annonce       |
      | 4996    | 4997     | n'annonce pas |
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
      | cas                       |
      | ne déclare aucun service  |
      | déclare un second service |
      | déclare un service vide   |
      | n'a pas de package        |
      | ne se lit pas             |

  @AC-04 @happy-path
  Scenario: S23_L'écran « Générer » dit que rien ne vient du trafic
    Then l'écran « Générer » dit d'un service gRPC : « Ces exemples viennent du contrat, pas du trafic : les messages ne sont pas dans les traces que Foundry lit. »
