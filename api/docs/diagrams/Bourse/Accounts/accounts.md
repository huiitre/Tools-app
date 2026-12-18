# Bourse / Accounts

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  BourseAccountsController["BourseAccountsController"]
  end
  subgraph Application
  AccountView["AccountView"]
  CreateAccountCommand["CreateAccountCommand"]
  CreateAccountUseCase["CreateAccountUseCase"]
  DeleteAccountUseCase["DeleteAccountUseCase"]
  IAccountRepository(["IAccountRepository"])
  IOperationRepository(["IOperationRepository"])
  ListAccountOperationsUseCase["ListAccountOperationsUseCase"]
  ListMyAccountsUseCase["ListMyAccountsUseCase"]
  NewOperation["NewOperation"]
  OperationAmountsCipher["OperationAmountsCipher"]
  OperationView["OperationView"]
  StoredOperation["StoredOperation"]
  end
  subgraph Domain
  Account["Account"]
  AccountKind["AccountKind"]
  AccountKinds["AccountKinds"]
  Operation["Operation"]
  OperationAmounts["OperationAmounts"]
  OperationType["OperationType"]
  OperationTypes["OperationTypes"]
  end
  subgraph Infrastructure
  PostgresAccountRepository["PostgresAccountRepository"]
  PostgresOperationRepository["PostgresOperationRepository"]
  end
  Account --> AccountKinds
  AccountView --> Account
  BourseAccountsController --> CreateAccountUseCase
  BourseAccountsController --> DeleteAccountUseCase
  BourseAccountsController --> ListAccountOperationsUseCase
  BourseAccountsController --> ListMyAccountsUseCase
  CreateAccountUseCase --> IAccountRepository
  CreateAccountUseCase --> Account
  DeleteAccountUseCase --> IAccountRepository
  IAccountRepository --> Account
  ListAccountOperationsUseCase --> IAccountRepository
  ListAccountOperationsUseCase --> IOperationRepository
  ListAccountOperationsUseCase --> OperationAmountsCipher
  ListMyAccountsUseCase --> IAccountRepository
  NewOperation --> OperationType
  Operation --> OperationAmounts
  Operation --> OperationType
  OperationAmountsCipher --> Operation
  OperationAmountsCipher --> OperationAmounts
  PostgresAccountRepository -.-> IAccountRepository
  PostgresAccountRepository --> Account
  PostgresAccountRepository --> AccountKinds
  PostgresOperationRepository -.-> IOperationRepository
  PostgresOperationRepository --> OperationTypes
  StoredOperation --> OperationType
```
