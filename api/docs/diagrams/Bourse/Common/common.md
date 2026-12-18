# Bourse / Common

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Application
  BourseCalendar["BourseCalendar"]
  BourseErrors["BourseErrors"]
  end
  subgraph Domain
  Cashflow["Cashflow"]
  end
```
