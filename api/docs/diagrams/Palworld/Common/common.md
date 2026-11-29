# Palworld / Common

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Application
  IPalLookupRepository(["IPalLookupRepository"])
  end
  subgraph Infrastructure
  PalworldAssetUrlBuilder["PalworldAssetUrlBuilder"]
  PalworldAssetsReader["PalworldAssetsReader"]
  PalworldJson["PalworldJson"]
  PostgresPalLookupRepository["PostgresPalLookupRepository"]
  end
  PostgresPalLookupRepository -.-> IPalLookupRepository
```
