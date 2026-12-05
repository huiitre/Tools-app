# Llm

Point d'entrée IA de la plateforme, compatible OpenAI : tout client muni d'une clé d'API Tools
(scope `core.llm:chat`) y appelle des modèles sans connaître aucun fournisseur. Tools relaie vers la
passerelle du NAS (LiteLLM), qui détient les clés des fournisseurs (Gemini, Groq, OpenRouter,
Cloudflare) et bascule de l'un à l'autre quand un quota est atteint. En dev, la passerelle est
LM Studio sur le poste.

## État (05/12/2026)

| Chantier | État |
|---|---|
| Lecture de la clé en Bearer et dans le chemin, masquage (module ApiKeys) | livrée |
| US-1 Relais chat + liste des modèles | livrée en local (tests d'intégration, LM Studio réel, Bruno) ; QA/prod au déploiement |
| Variable `Llm__ApiKey` dans les composes QA/prod | à faire au déploiement |
| Méthode métier du port (chat du site, ajout Dofus depuis un texte) | à faire |

## Routes

Servies sous `/api/core`. Un client compatible OpenAI reçoit l'URL de base `…/llm/v1`, ou
`…/llm/<clé>/v1` s'il ne peut envoyer aucun en-tête.

| Route | Use case |
|---|---|
| `POST /llm/v1/chat/completions`, `POST /llm/{apiKey}/v1/chat/completions` | `ForwardChatCompletionUseCase` |
| `GET /llm/v1/models`, `GET /llm/{apiKey}/v1/models` | `ListLlmModelsUseCase` |

Chaque action porte deux modèles d'URL : un seul use case, une seule lecture de la clé (voir le
README d'ApiKeys, « Appel »). Liste fermée : on n'expose pas tout `/v1/*` de LiteLLM, appelé avec sa
clé maître ; une nouvelle route (embeddings…) s'ajoute explicitement.

## User stories

### US-1 — Appeler un modèle avec une clé

**En tant que** client d'un service ou d'une application (Elite Intel, Elite Nexus, toute appli à
venir), **je veux** envoyer une requête OpenAI avec ma clé Tools **afin d'**utiliser l'IA sans gérer
les clés des fournisseurs.

Critères d'acceptation :
- [x] Clé `core.llm:chat` en `X-Api-Key`, en `Authorization: Bearer` ou dans le chemin : le corps
  arrive intact à la passerelle (messages, outils), sa réponse revient telle quelle.
- [x] La clé dans le chemin n'apparaît dans aucun journal de l'API (`***`).
- [x] Statut d'erreur de la passerelle (429 quotas, 400) rendu tel quel, corps compris.
- [x] Passerelle injoignable : `503 LLM_UNAVAILABLE` ; trop lente : `503 LLM_TIMEOUT`.
- [x] Sans identifiant : `401`. Clé sans le scope : `403 INSUFFICIENT_SCOPE`.
- [x] Utilisateur connecté non propriétaire : `403 INSUFFICIENT_ROLE`.

Droits : clé portant `core.llm:chat`, ou rôle global OWNER.

## Règles métier

- Tools ne connaît aucun fournisseur ni aucune clé de fournisseur : seulement l'URL et la clé de la
  passerelle. Changer de passerelle = changer `Llm:BaseUrl`.
- Le corps n'est jamais interprété ni modélisé : relais transparent.
- Côté utilisateur, réservé à OWNER (décision du 05/12/2026), en attendant une règle « clé
  seulement » dans `UseCaseAuthorizer`.
- Une clé par usage (une pour Elite Intel, une pour Elite Nexus…), toutes avec ce scope : on révoque
  celle qui fuit sans toucher aux autres. Une clé passée dans le chemin reste visible dans le
  journal d'accès du reverse proxy (NPM) : clé dédiée, ce seul scope.

## Configuration

Section `Llm` (`Infrastructure/LlmOptions.cs`).

| Clé | Défaut | Rôle |
|---|---|---|
| `Llm:BaseUrl` | `http://litellm:4000/v1` (dev : `http://localhost:1234/v1`, LM Studio) | passerelle, `/v1` compris |
| `Llm:ApiKey` | vide | clé de la passerelle (`LITELLM_MASTER_KEY`), compose : `Llm__ApiKey`. Obligatoire en production |
| `Llm:TimeoutSeconds` | 300 | un petit modèle local peut être lent |

## Décisions

- 05/12/2026 : relais brut plutôt que DTO OpenAI dans le domaine ; adaptateur nommé
  « compatible OpenAI » (`OpenAiCompatibleLlmGateway`), pas « LiteLLM ». Quotas et bascule restent
  dans LiteLLM ; Tools ne gère que qui a le droit d'appeler.
- 05/12/2026 : pas de flux continu (streaming) : Elite Intel et Elite Nexus envoient
  `stream: false`. À ajouter si un client l'exige.
