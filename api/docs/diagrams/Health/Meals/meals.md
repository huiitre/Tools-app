# Health / Meals

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  MealController["MealController"]
  end
  subgraph Application
  CreateMealCommand["CreateMealCommand"]
  CreateMealUseCase["CreateMealUseCase"]
  DeleteMealUseCase["DeleteMealUseCase"]
  IMealRepository(["IMealRepository"])
  ListMyMealsUseCase["ListMyMealsUseCase"]
  MealErrors["MealErrors"]
  MealView["MealView"]
  UpdateMealCommand["UpdateMealCommand"]
  UpdateMealUseCase["UpdateMealUseCase"]
  end
  subgraph Domain
  Meal["Meal"]
  MealMoment["MealMoment"]
  MealMoments["MealMoments"]
  end
  subgraph Infrastructure
  PostgresMealRepository["PostgresMealRepository"]
  end
  CreateMealUseCase --> IMealRepository
  CreateMealUseCase --> Meal
  DeleteMealUseCase --> IMealRepository
  IMealRepository --> Meal
  ListMyMealsUseCase --> IMealRepository
  Meal --> MealMoments
  MealController --> CreateMealUseCase
  MealController --> DeleteMealUseCase
  MealController --> ListMyMealsUseCase
  MealController --> UpdateMealUseCase
  MealView --> Meal
  PostgresMealRepository -.-> IMealRepository
  PostgresMealRepository --> Meal
  PostgresMealRepository --> MealMoments
  UpdateMealUseCase --> IMealRepository
```
