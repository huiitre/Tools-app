# Core / Common

> Boîte arrondie = port (interface). Trait plein = dépend de. Trait pointillé = implémente.

```mermaid
flowchart LR
  subgraph Api
  ApiExceptionHandler["ApiExceptionHandler"]
  ApiProblemDetailsFactory["ApiProblemDetailsFactory"]
  InternalApiAttribute["InternalApiAttribute"]
  LoggableRequestPath["LoggableRequestPath"]
  RequestIdMiddleware["RequestIdMiddleware"]
  end
  subgraph Application
  AppException["AppException"]
  ErrorKind["ErrorKind"]
  ITextCipher(["ITextCipher"])
  ITransaction(["ITransaction"])
  ITransactionManager(["ITransactionManager"])
  end
  subgraph Infrastructure
  AesGcmTextCipher["AesGcmTextCipher"]
  AppOptions["AppOptions"]
  DateOnlyTypeHandler["DateOnlyTypeHandler"]
  EncryptionOptions["EncryptionOptions"]
  PostgresConnectionString["PostgresConnectionString"]
  PostgresSession["PostgresSession"]
  PostgresTransactionManager["PostgresTransactionManager"]
  end
  subgraph Autre
  CommonModule["CommonModule"]
  end
  AesGcmTextCipher --> EncryptionOptions
  AesGcmTextCipher -.-> ITextCipher
  ApiExceptionHandler --> ApiProblemDetailsFactory
  PostgresTransactionManager --> PostgresSession
  PostgresTransactionManager -.-> ITransactionManager
```
