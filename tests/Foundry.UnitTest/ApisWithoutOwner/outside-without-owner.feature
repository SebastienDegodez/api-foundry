# language: fr
@outside-without-owner
Fonctionnalité: Une API sans propriétaire n'existe plus hors de l'entreprise
  Aucune équipe ne répond d'une API sans propriétaire : ni ses partenaires ni les personnes non connectées ne la voient,
  dès la requête suivante et partout comme une API inconnue. Rien n'est perdu : son ouverture, ses masques, sa visibilité
  et ses guides comptent à nouveau dès qu'un espace la possède, sans nouvelle ouverture.

  Contexte:
    Étant donné les espaces paiements et checkout
    Et acme/checkout-api, rattaché à checkout par les réglages de l'instance
    Et Léa, de l'entreprise partenaire Lumen Bank
    Et api-devis, importée de acme/checkout-api, ouverte à Lumen Bank, avec un guide de migration qui cite api-facture
    Et api-facture, importée sans dépôt rattaché, ouverte à Lumen Bank, avec un guide de migration qui cite api-facture
    Et api-facture est affectée à checkout

  Scénario: AC-01 Privée de son propriétaire, elle répond à ses partenaires comme une API inconnue
    Étant donné api-facture est publique
    Et une passe du catalogue
    Et Léa voit api-devis, api-facture
    Quand Nadia retire l'affectation d'api-facture
    Alors Léa voit api-devis
    Et la page, l'opération, les changements et le contrat de client d'api-facture répondent à Léa comme ceux d'api-inconnue
    Et Léa ne trouve rien en cherchant « api-facture » ni « facture.lire »
    Et aucun avis ni aucune ligne de l'index de Léa ne cite api-facture
    Et l'Administration compte 1 API pour Lumen Bank

  Scénario: AC-02 Sans connexion, elle n'est plus lisible
    Étant donné api-facture est publique
    Et api-devis est publique
    Et une passe du catalogue
    Et /llms.txt cite api-devis, api-facture sans connexion
    Quand Nadia retire l'affectation d'api-facture
    Alors /llms.txt cite api-devis sans connexion
    Et le Markdown d'api-facture répond sans connexion comme celui d'api-inconnue

  Scénario: AC-04 Tout revient avec un propriétaire, sans nouvelle ouverture
    Étant donné api-facture est publique
    Et l'opération facture.purger d'api-facture est masquée aux partenaires
    Et une passe du catalogue
    Et Nadia retire l'affectation d'api-facture
    Et une passe du catalogue
    Quand Nadia affecte api-facture à paiements
    Alors Léa voit api-devis, api-facture
    Et Léa lit facture.lire et jamais facture.purger, et le guide d'api-facture en entier
    Et /llms.txt cite api-facture sans connexion
    Et le journal des ouvertures n'a que ses 2 premières décisions

  Scénario: Le guide d'une autre API ne la cite plus tant qu'elle est sans propriétaire
    Étant donné une passe du catalogue
    Et Léa lit le guide d'api-devis en entier
    Quand Nadia retire l'affectation d'api-facture
    Et une passe du catalogue
    Alors Léa ne lit plus l'explication du guide d'api-devis
    Et l'équipe d'api-devis lit qu'un guide n'est pas montré en entier
    Quand Nadia affecte api-facture à paiements
    Et une passe du catalogue
    Alors Léa lit le guide d'api-devis en entier

  Scénario: Le dernier dépôt détaché la retire aussi, le dépôt rattaché la rend
    Étant donné api-stock, importée de acme/stock-api, ouverte à Lumen Bank, avec un guide de migration qui cite api-stock
    Et Nadia rattache acme/stock-api à paiements
    Et une passe du catalogue
    Et Léa voit api-devis, api-facture, api-stock
    Quand Nadia détache acme/stock-api de paiements
    Alors Léa voit api-devis, api-facture
    Quand Nadia rattache acme/stock-api à paiements
    Alors Léa voit api-devis, api-facture, api-stock

  Plan du Scénario: Un journal illisible ferme tout hors de l'entreprise, puisque rien ne dit plus quelle API a perdu son propriétaire
    Étant donné api-devis est publique
    Et une passe du catalogue
    Quand une ligne du journal <journal> ne se lit plus
    Alors Léa ne voit aucune API
    Et la page, l'opération, les changements et le contrat de client d'api-devis répondent à Léa comme ceux d'api-inconnue
    Et /llms.txt ne cite aucune API sans connexion
    Et le catalogue de l'entreprise montre encore api-devis

    Exemples:
      | journal          |
      | des affectations |
      | des dépôts       |

  Scénario: Une API dont l'importeur est en échec garde sa place, son propriétaire n'est qu'inconnu
    Étant donné api-perdue, dont l'importeur a perdu acme/checkout-api, ouverte à Lumen Bank, avec un guide de migration qui cite api-perdue
    Et api-perdue est publique
    Quand une passe du catalogue
    Alors Léa voit api-devis, api-facture, api-perdue
    Et /llms.txt cite api-perdue sans connexion

  Scénario: Avant la première passe, rien ne se lit hors de l'entreprise
    Alors Léa ne voit aucune API
    Et /llms.txt ne cite aucune API sans connexion

  Scénario: Une API que le catalogue ne tient plus répond aussitôt comme une API inconnue
    Étant donné api-facture est publique
    Et une passe du catalogue
    Quand api-facture disparaît du catalogue
    Alors Léa voit api-devis
    Et /llms.txt ne cite aucune API sans connexion
