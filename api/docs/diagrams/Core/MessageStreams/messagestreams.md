# Core / MessageStreams

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Application
  IMessageStreamListener(["IMessageStreamListener"])
  MessageStreamSource["MessageStreamSource"]
  end
  subgraph Infrastructure
  NetMqMessageStreamListener["NetMqMessageStreamListener"]
  end
  subgraph Autre
  MessageStreamsModule["MessageStreamsModule"]
  end
  NetMqMessageStreamListener -.-> IMessageStreamListener
```
