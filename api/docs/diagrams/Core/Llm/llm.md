# Core / Llm

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  LlmController["LlmController"]
  end
  subgraph Application
  ForwardChatCompletionUseCase["ForwardChatCompletionUseCase"]
  ILlmGateway(["ILlmGateway"])
  ListLlmModelsUseCase["ListLlmModelsUseCase"]
  LlmRelayResponse["LlmRelayResponse"]
  end
  subgraph Infrastructure
  LlmOptions["LlmOptions"]
  OpenAiCompatibleLlmGateway["OpenAiCompatibleLlmGateway"]
  end
  subgraph Autre
  LlmModule["LlmModule"]
  end
  ForwardChatCompletionUseCase --> ILlmGateway
  ListLlmModelsUseCase --> ILlmGateway
  LlmController --> ForwardChatCompletionUseCase
  LlmController --> ListLlmModelsUseCase
  OpenAiCompatibleLlmGateway -.-> ILlmGateway
```
