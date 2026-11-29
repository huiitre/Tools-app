# Palworld / Catalog

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  PalworldCatalogController["PalworldCatalogController"]
  end
  subgraph Application
  ActiveSkillSummaryView["ActiveSkillSummaryView"]
  DropSummaryView["DropSummaryView"]
  ElementSummaryView["ElementSummaryView"]
  IItemCatalogRepository(["IItemCatalogRepository"])
  IMerchantCatalogRepository(["IMerchantCatalogRepository"])
  IPalCatalogRepository(["IPalCatalogRepository"])
  IPassiveSkillCatalogRepository(["IPassiveSkillCatalogRepository"])
  ItemCatalogView["ItemCatalogView"]
  ListItemsUseCase["ListItemsUseCase"]
  ListMerchantsUseCase["ListMerchantsUseCase"]
  ListPalsUseCase["ListPalsUseCase"]
  ListPassiveSkillsUseCase["ListPassiveSkillsUseCase"]
  MerchantOfferView["MerchantOfferView"]
  MerchantView["MerchantView"]
  PalListItemView["PalListItemView"]
  PartnerSkillRankSummaryView["PartnerSkillRankSummaryView"]
  PartnerSkillSummaryView["PartnerSkillSummaryView"]
  PassiveSkillCatalogItemView["PassiveSkillCatalogItemView"]
  PassiveSkillSummaryView["PassiveSkillSummaryView"]
  ShopCurrencyView["ShopCurrencyView"]
  WorkSuitabilitySummaryView["WorkSuitabilitySummaryView"]
  end
  subgraph Infrastructure
  PostgresItemCatalogRepository["PostgresItemCatalogRepository"]
  PostgresMerchantCatalogRepository["PostgresMerchantCatalogRepository"]
  PostgresPalCatalogRepository["PostgresPalCatalogRepository"]
  PostgresPassiveSkillCatalogRepository["PostgresPassiveSkillCatalogRepository"]
  end
  ListItemsUseCase --> IItemCatalogRepository
  ListMerchantsUseCase --> IMerchantCatalogRepository
  ListPalsUseCase --> IPalCatalogRepository
  ListPassiveSkillsUseCase --> IPassiveSkillCatalogRepository
  MerchantView --> ShopCurrencyView
  PalworldCatalogController --> ListItemsUseCase
  PalworldCatalogController --> ListMerchantsUseCase
  PalworldCatalogController --> ListPalsUseCase
  PalworldCatalogController --> ListPassiveSkillsUseCase
  PostgresItemCatalogRepository -.-> IItemCatalogRepository
  PostgresMerchantCatalogRepository -.-> IMerchantCatalogRepository
  PostgresPalCatalogRepository -.-> IPalCatalogRepository
  PostgresPassiveSkillCatalogRepository -.-> IPassiveSkillCatalogRepository
```
