@arazzo-examples
Feature: Compléter les exemples d'un Arazzo existant

  Claire, QA de l'équipe paiements, obtient un exemple cohérent pour chaque étape d'un workflow Arazzo déjà écrit
  (E3.8), afin de réutiliser ses Arazzo existants : l'identifiant qu'une étape crée est celui que les suivantes lisent
  (E3.4), un exemple accepté du contrat qui couvre une étape lui est donné tel quel, et seules les étapes qu'aucun
  exemple ne couvre reçoivent un exemple nouveau, proposé en revue (technique « arazzo »). Une étape dont le contrat
  ne tient pas l'opération est signalée. La lecture bornée du document Arazzo, sa validation par le contrôle
  arazzo-1.1 et la lecture du contrat par swagger-parser sont prouvées par les tests de foundry-infrastructure et de
  foundry-app.

  Background:
    Given le contrat Order API 1.3 de l'équipe de Claire, avec ses opérations :
      | opération                       | operationId | succès |
      | POST /orders                    | createOrder | 201    |
      | POST /orders/{orderId}/payments | payOrder    | 201    |
      | GET /orders/{orderId}           | getOrder    | 200    |
      | GET /payments/{paymentId}       | getPayment  | 200    |
    And le statut d'une commande d'Order API 1.3 est l'un de CREATED, PAID, CANCELLED
    And l'exemple accepté « commande-creee » de createOrder renvoie l'id ORD-104233 au statut CREATED
    And l'Arazzo « place-and-pay-an-order.arazzo.yaml » décrit le workflow « place-and-pay-an-order » :
      | étape       | opération   | paramètres                                  | sorties                      | critères                         |
      | createOrder | createOrder |                                             | orderId=$response.body#/id   |                                  |
      | payOrder    | payOrder    | orderId=$steps.createOrder.outputs.orderId  | paymentId=$response.body#/id |                                  |
      | getOrder    | getOrder    | orderId=$steps.createOrder.outputs.orderId  |                              | $response.body#/status == 'PAID' |
      | getPayment  | getPayment  | paymentId=$steps.payOrder.outputs.paymentId |                              |                                  |

  @AC-01 @walking-skeleton @happy-path
  Scenario: S1_Chaque étape de « Place and pay an order » reçoit un exemple, ORD-104233 propagé de la création aux relectures
    When Claire génère les exemples du workflow
    Then chaque étape reçoit un exemple :
      | étape       | opération                       | exemple                                  | origine  |
      | createOrder | POST /orders                    | commande-creee                           | reused   |
      | payOrder    | POST /orders/{orderId}/payments | arazzo place-and-pay-an-order payOrder   | designed |
      | getOrder    | GET /orders/{orderId}           | arazzo place-and-pay-an-order getOrder   | designed |
      | getPayment  | GET /payments/{paymentId}       | arazzo place-and-pay-an-order getPayment | designed |
    And les étapes « payOrder » et « getOrder » prennent orderId = ORD-104233 de « $steps.createOrder.outputs.orderId »
    And l'étape « getPayment » prend en paymentId l'id que renvoie l'exemple de « payOrder »
    And l'exemple de « getOrder » renvoie le statut PAID
    And 3 exemples nouveaux sont proposés en revue, technique « arazzo »

  @AC-02 @error-path
  Scenario: S2_Une étape vers cancelOrder, absente d'Order API 1.3, est signalée
    Given l'Arazzo « cancel-an-order.arazzo.yaml » décrit le workflow « cancel-an-order » :
      | étape       | opération   | paramètres                                 | sorties                    | critères |
      | createOrder | createOrder |                                            | orderId=$response.body#/id |          |
      | cancelOrder | cancelOrder | orderId=$steps.createOrder.outputs.orderId |                            |          |
      | getOrder    | getOrder    | orderId=$steps.createOrder.outputs.orderId |                            |          |
    When Claire génère les exemples du workflow
    Then l'étape « cancelOrder » est signalée NoOperation, sur « cancelOrder »
    And l'étape « cancelOrder » ne montre ni opération, ni exemple, ni origine
    And l'étape « getOrder » reçoit tout de même un exemple qui relit ORD-104233

  @AC-03 @happy-path
  Scenario: S3_Une étape déjà couverte par un exemple accepté le réutilise, sans le dupliquer
    Given l'exemple accepté « commande-payee » de getOrder relit ORD-104233 au statut PAID
    When Claire génère les exemples du workflow
    Then l'étape « getOrder » reçoit l'exemple « commande-payee », reused
    And aucun exemple nouveau n'est proposé pour « GET /orders/{orderId} »
    And 2 exemples nouveaux sont proposés en revue, technique « arazzo »

  @AC-03 @edge-case
  Scenario: S4_Un exemple accepté qui relit la même commande à un autre statut n'est pas réutilisé et l'étape est signalée
    Given l'exemple accepté « commande-en-attente » de getOrder relit ORD-104233 au statut CREATED
    When Claire génère les exemples du workflow
    Then l'étape « getOrder » est signalée NoCoherentExample, sur « GET /orders/{orderId} »
    And aucun exemple nouveau n'est proposé pour « GET /orders/{orderId} »

  @bounds
  Scenario: S5_Au-delà de 20 workflows, les suivants ne sont pas complétés mais comptés comme non lus
    Given l'Arazzo « place-and-pay-an-order.arazzo.yaml » répète ce workflow 22 fois, de « flow-1 » à « flow-22 »
    When Claire génère les exemples du workflow
    Then 20 workflows sont complétés, de « flow-1 » à « flow-20 », et 2 sont comptés comme non lus
    And chaque étape des workflows complétés reçoit un exemple, sans signalement

  @AC-03 @edge-case
  Scenario: S6_Un exemple accepté qui relit la même commande mais répond un autre paiement n'est pas réutilisé, et aucun n'est inventé à sa place
    Given Order API 1.3 retrouve aussi le paiement d'une commande, « GET /payments » d'operationId findPayment, par le paramètre de requête orderId
    And l'exemple accepté « paiement-commande » de findPayment relit ORD-104233 et renvoie le paiement PAY-5531
    And l'Arazzo « find-a-payment.arazzo.yaml » décrit le workflow « find-a-payment » :
      | étape       | opération   | paramètres                                 | sorties                    | critères                         |
      | createOrder | createOrder |                                            | orderId=$response.body#/id |                                  |
      | findPayment | findPayment | orderId=$steps.createOrder.outputs.orderId |                            | $response.body#/id == 'PAY-7781' |
    When Claire génère les exemples du workflow
    Then l'étape « findPayment » est signalée NoCoherentExample, sur « GET /payments »
    And aucun exemple nouveau n'est proposé pour « GET /payments »

  @rules @error-path
  Scenario: S7_Une équipe qui ne possède pas le contrat n'en génère pas les exemples Arazzo, et rien n'est proposé
    Given Order API 1.3 est importée dans Microcks depuis le dépôt de l'équipe des commandes, qui la possède
    When Claire génère les exemples du workflow
    Then la génération est refusée : Order API 1.3 appartient à l'équipe des commandes
    And aucune proposition n'est soumise

  @AC-02 @edge-case
  Scenario: S8_Un Arazzo dont aucune étape ne reçoit d'exemple nouveau ne propose rien en revue
    Given l'Arazzo « cancel-an-order.arazzo.yaml » décrit le workflow « cancel-an-order » :
      | étape       | opération   | paramètres | sorties | critères |
      | cancelOrder | cancelOrder |            |         |          |
    When Claire génère les exemples du workflow
    Then l'étape « cancelOrder » est signalée NoOperation, sur « cancelOrder »
    And rien n'est proposé en revue
