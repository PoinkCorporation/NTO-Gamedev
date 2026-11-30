# Архитектура проекта NTO

Документ описывает актуальную архитектуру прототипа парфюмерной мастерской: слои, зависимости, ключевые контракты, поток данных и точки расширения.

## 1. Обзор слоёв

```mermaid
flowchart TB
    subgraph Presentation[Presentation / Unity composition root]
        MM[MixingManager]
    end

    subgraph Application[Application / Use-case layer]
        MS[MixingSession]
        VMM[ValidationMessageMapper]
        VM[VM: IngredientCardVM\nRecipeEntryVM\nRecipeTintVM]
        PortsA[Ports used by session:\nIMixingView\nIDialogueGateway\nISfxGateway\nIIngredientCatalog\nIClientProfileProvider\nIFamilyNameProvider]
    end

    subgraph Domain[Domain / Pure game rules]
        RF[OrderFlow]
        R[Recipe / RecipeEntry / RecipeLimits]
        CR[ClientRequest / ScentProfile / ScentFamily]
        RV[RecipeValidator\nValidationReport / RecipeError]
        SE[ScentEvaluator\nScentDatabase / EvaluationResult]
        W[Wallet]
        DVR[DataValidationReport]
    end

    subgraph Adapters[Adapters / Unity + external systems]
        UI[MixingView + IngredientView\nRecipeRowView + LiquidFlaskView + ClientView]
        DG[DialogueGatewayAdapter]
        SG[SfxGatewayAdapter]
        CAT[IngredientCatalogAdapter]
        FNP[FamilyNameProviderAdapter]
        CPP[ClientProfileProvider]
        DM[DialogueManager / Ink]
        SFX[SfxPlayer / Audio]
    end

    subgraph Data[Data / ScriptableObjects & assets]
        DB[ScentDatabaseSO]
        ISO[IngredientSO]
        CSO[ClientSO]
        QSO[ClientQueueSO]
        FSO[FamilyDisplayConfigSO]
        PSO[ScentProfileSO]
        Assets[(Assets/Game/Data/*.asset\nDialogues/*.ink)]
    end

    MM --> MS
    MM --> RV
    MM --> SE
    MM --> RF
    MM --> W
    MM --> DG
    MM --> SG
    MM --> CAT
    MM --> FNP
    MM --> CPP
    MM --> DB
    MM --> QSO
    MM --> DVR

    MS --> PortsA
    MS --> RF
    MS --> R
    MS --> RV
    MS --> SE
    MS --> W
    MS --> VMM
    VMM --> RV

    UI -.implements.-> IMV[IMixingView]
    DG -.implements.-> IDG[IDialogueGateway]
    SG -.implements.-> ISG[ISfxGateway]
    CAT -.implements.-> ICAT[IIngredientCatalog]
    FNP -.implements.-> IFNP[IFamilyNameProvider]
    CPP -.implements.-> ICPP[IClientProfileProvider]

    DG --> DM
    SG --> SFX
    CAT --> ISO
    FNP --> FSO
    CPP --> CSO

    DB --> ISO
    DB --> PSO
    DB --> SE
    DB --> DVR
    CSO --> CR
    CSO --> DVR
    QSO --> CSO
    UI --> VM
```

## 2. Ответственности слоёв

| Слой | Основные классы | Ответственность | Ограничения |
|---|---|---|---|
| **Presentation** | `MixingManager` | Composition root/bootstrap: валидация конфигов, сборка зависимостей, wiring адаптеров, запуск/Dispose сессии | Единственное место, где собирается граф зависимостей |
| **Application** | `MixingSession`, `ValidationMessageMapper`, VM, порты | Игровой цикл и orchestration: intro→mix→submit→result→next/terminal; управление состоянием UI через порты | Не зависит от Unity UI/Ink/Audio типов; работает через VM/id/контракты |
| **Domain** | `Recipe`, `ClientRequest`, `RecipeValidator`, `ScentEvaluator`, `OrderFlow`, `Wallet`, `DataValidationReport` | Бизнес-правила, расчёты, валидация, состояние кошелька/очереди | `Domain`: без `UnityEngine`, `sealed` по принятому правилу |
| **Adapters** | `MixingView`, `DialogueGatewayAdapter`, `SfxGatewayAdapter`, `IngredientCatalogAdapter`, `FamilyNameProviderAdapter`, `ClientProfileProvider` | Перевод между портами Application и конкретными Unity/Ink/Audio/SO реализациями | Здесь допустимы Unity API, Ink, Animator, TMP, ScriptableObject references |
| **Data** | `ScentDatabaseSO`, `IngredientSO`, `ClientSO`, `ClientQueueSO`, `FamilyDisplayConfigSO`, `ScentProfileSO` | Конфигурация контента, OnValidate/TryToDomain, fallback/skip при некорректных данных | Data-driven источник истины для контента и tuning |

## 3. Ключевые контракты

### UI порт

`IMixingView` — граница между `MixingSession` и UI. Контракт передаёт только VM/id/enum, без `Sprite`, `Ingredient`, `RecipeEntry`, `IngredientTint`. Face-спрайты клиентов задаются строковыми ключами через `ClientFaceSpriteVM`; `MixingView` резолвит их через каталог, собранный из `ClientSO`.

```mermaid
classDiagram
    class IMixingView {
        +event SubmitClicked
        +event NextClicked
        +event ClientClicked
        +event IngredientClicked(id)
        +event IngredientRemoved(id)
        +OnIngredientAdded(drops, budget, RecipeTintVM)
        +SetSubmitAvailable(bool)
        +SetNextAvailable(bool)
        +RenderIngredients(IngredientCardVM[])
        +RenderRecipe(RecipeEntryVM[])
        +ShowValidation(string)
        +SetClientFace(ClientFace)
        +ClientAppear(ClientFace)
        +OpenRatingScreen(payout, stars)
        +SetMoney(amount)
    }

    class MixingView
    class MixingSession
    class IngredientCardVM
    class RecipeEntryVM
    class RecipeTintVM

    IMixingView <|.. MixingView
    MixingSession --> IMixingView : calls/events
    IMixingView --> IngredientCardVM
    IMixingView --> RecipeEntryVM
    IMixingView --> RecipeTintVM
```

### Порты Application

| Порт | Реализация | Назначение |
|---|---|---|
| `IMixingView` | `MixingView` | Рендер UI, кнопки, validation, rating, face, money |
| `IDialogueGateway` | `DialogueGatewayAdapter` | Ink globals, intro/result flow, face-tag события |
| `ISfxGateway` | `SfxGatewayAdapter` | Звуки pour/remove/money |
| `IIngredientCatalog` | `IngredientCatalogAdapter` | Поиск ингредиента по id и список `IngredientCardVM` |
| `IFamilyNameProvider` | `FamilyNameProviderAdapter` | Локализованные/настраиваемые имена `ScentFamily` |
| `IClientProfileProvider` | `ClientProfileProvider` | Наличие intro/result Ink у клиента |

## 4. Поток игрового цикла

```mermaid
stateDiagram-v2
    [*] --> Bootstrap
    Bootstrap --> ClientReady: valid DB + valid clients
    Bootstrap --> Blocked: critical config error

    ClientReady --> Intro: click client + HasIntro
    ClientReady --> Mixing: click client + no intro

    Intro --> Mixing: intro finished
    Mixing --> Mixing: add/remove ingredient\nbudget/drop validation
    Mixing --> ValidationError: submit invalid
    ValidationError --> Mixing: change recipe

    Mixing --> Result: submit valid\nScentEvaluator.Evaluate
    Result --> Rating: result dialogue finished / no result ink
    Rating --> ClientReady: Next + payout once + has next client
    Rating --> Terminal: Next + no more clients

    Blocked --> [*]
    Terminal --> [*]
```

### Детальный submit flow

```mermaid
sequenceDiagram
    actor P as Player
    participant V as MixingView
    participant S as MixingSession
    participant Val as RecipeValidator
    participant Map as ValidationMessageMapper
    participant Eval as ScentEvaluator
    participant D as DialogueGatewayAdapter
    participant Ink as DialogueManager/Ink
    participant W as Wallet

    P->>V: Click Submit
    V->>S: SubmitClicked
    S->>S: guard CanMix/recipe/client
    S->>Val: Validate(recipe, client)
    alt invalid
        Val-->>S: ValidationReport(errors)
        S->>Map: ToUserMessage(report)
        Map-->>S: user message
        S->>V: ShowValidation(message)
    else valid
        Val-->>S: ValidationReport.Valid
        S->>V: ShowValidation("")
        S->>Eval: Evaluate(recipe, client)
        Eval-->>S: EvaluationResult
        S->>D: SetResultVariables(result)
        S->>D: EnterResult(clientIndex)
        D->>Ink: EnterDialogueMode(resultInk)
        Ink-->>D: finished
        D-->>S: onFinished
        S->>V: OpenRatingScreen(payout, stars)
        P->>V: Click Next
        V->>S: NextClicked
        S->>W: Add(payout) once
        S->>V: SetMoney/CloseRatingScreen/Next client
    end
```

## 5. Блок-схемы основных алгоритмов

### 5.1 Bootstrap и валидация конфигурации

```mermaid
flowchart TD
    A[MixingManager.Awake] --> B{View и ScentDatabaseSO назначены?}
    B -- нет --> B1[ShowValidation + LogError + enabled=false]
    B -- да --> C[DataValidationReport report]
    C --> D[ScentDatabaseSO.TryBuild]
    D --> E{DB валидна?}
    E -- нет --> E1[ShowValidation: ошибка базы + enabled=false]
    E -- да --> F[BuildIngredientMap + BuildClients]
    F --> G{report.HasErrors/Warnings?}
    G -- errors --> G1[ShowValidation: ошибки конфигурации + enabled=false]
    G -- warnings only --> G2[ShowValidation: часть данных пропущена]
    G -- ok --> H[Продолжить]
    G2 --> H
    H --> I{Есть валидные клиенты и ингредиенты?}
    I -- нет --> I1[ShowValidation + enabled=false]
    I -- да --> J[Собрать адаптеры/доменные сервисы]
    J --> K["Создать MixingSession(...)"]
    K --> L[Start: подписки + SetMoney + PrepareClient]
```

### 5.2 Добавление/удаление ингредиента

```mermaid
flowchart TD
    A[IngredientClicked / IngredientRemoved] --> B{CanMix и ingredientId валиден?}
    B -- нет --> Z[Игнор]
    B -- да --> C[IIngredientCatalog.TryGet]
    C -- не найден --> Z
    C -- найден --> D{Операция}
    D -- Add --> E{TotalDrops + 1 > DropBudget?}
    E -- да --> E1[ShowValidation: бюджет заполнен]
    E -- нет --> F{Drops >= MaxDrops?}
    F -- да --> F1[ShowValidation: лимит капель ингредиента]
    F -- нет --> G[Recipe.Add/SetDrops + Sfx.PlayPour]
    D -- Remove --> H{Recipe.Remove успешен?}
    H -- нет --> Z
    H -- да --> I[Sfx.PlayRemove]
    G --> J[OnRecipeChanged]
    I --> J
    J --> K[Сброс lastResult/resultReady]
    K --> L[ShowValidation empty]
    L --> M[RenderRecipe VM]
    M --> N[OnIngredientAdded: drops, budget, tint]
    N --> O[RefreshButtons: CanSubmit/CanNext]
```

### 5.3 Submit: валидация, оценка, результат

```mermaid
flowchart TD
    A[SubmitClicked] --> B{CanMix, recipe, client}
    B -- нет --> Z[Игнор]
    B -- да --> C[RecipeValidator.Validate]
    C --> D{ValidationReport.IsValid?}
    D -- нет --> D1[Map ToUserMessage]
    D1 --> D2[ShowValidation + RefreshButtons]
    D -- да --> E[ShowValidation empty]
    E --> F[ScentEvaluator.Evaluate]
    F --> G[StartResult: resultReady=true]
    G --> H{Есть result Ink?}
    H -- да --> I[SetResultVariables + EnterResult]
    I --> J[OnResultFinished callback]
    H -- нет --> J
    J --> K[OpenRatingScreen payout, stars]
    K --> L[RefreshButtons: Next доступен]
```

### 5.4 Оценка аромата ScentEvaluator

```mermaid
flowchart TD
    A[Evaluate recipe, request] --> B[Blend = recipe.Blend]
    B --> C[similarity = Blend.SimilarityTo Desired]
    C --> D[avoidedPenalty = AvoidedFamilyPenalty * avoided families count]
    D --> E[dominancePenalty = DominancePenalty if share > DominanceShare]
    E --> F[score = clamp similarity - avoidedPenalty - dominancePenalty]
    F --> G[stars = database.GetStars score]
    G --> H[payout = score * BaseFee]
    H --> I{stars < MinStars?}
    I -- да --> J[payout = 0]
    I -- нет --> K[payout сохраняется]
    J --> L[feedbackKeys = BuildFeedbackKeys by threshold]
    K --> L
    L --> M[EvaluationResult]
```

### 5.5 Next: выплата и переход

```mermaid
flowchart TD
    A[NextClicked] --> B{!finished && resultReady && !DialogueRunning}
    B -- нет --> Z[Игнор]
    B -- да --> C{lastResult есть и payout > 0?}
    C -- да --> D[Wallet.Add payout once]
    D --> E[Sfx.PlayMoney]
    E --> F[View.SetMoney wallet.Balance]
    C -- нет --> F
    F --> G[Сброс resultReady/introFinished/lastResult]
    G --> H[CloseRatingScreen + Clear]
    H --> I{OrderFlow.HasNext?}
    I -- да --> J[Reset liquid to empty tint]
    J --> K[ClientDisappear + PrepareClient]
    I -- нет --> L[Finish: terminal message + disable buttons]
```

## 6. Data-driven и валидация

```mermaid
flowchart LR
    subgraph Assets[ScriptableObject assets]
        CQA[ClientQueue.asset]
        FDA[FamilyDisplay.asset]
        DBA[ScentDatabase.asset]
        IA[IngredientSO assets]
        CA[ClientSO assets]
    end

    subgraph Load[Bootstrap / Validation]
        MM[MixingManager.Awake]
        REP[DataValidationReport]
        TRY[TryBuild / TryToDomain / OnValidate]
    end

    subgraph Runtime[Runtime objects]
        DB[ScentDatabase]
        REQ[ClientRequest list]
        CAT[IngredientCatalogAdapter]
        FN[FamilyNameProviderAdapter]
    end

    CQA --> MM
    DBA --> MM
    FDA --> MM
    MM --> TRY
    TRY --> REP
    REP -->|warnings| MM
    REP -->|critical errors| BLOCK[ShowValidation + enabled=false]
    TRY --> DB
    TRY --> REQ
    MM --> CAT
    MM --> FN
    DB --> Eval[ScentEvaluator]
    REQ --> OF[OrderFlow]
```

**Правила устойчивости:**
- Некритичные ошибки: битый ингредиент/клиент пропускается, пишется warning, игра продолжает работу на валидном подмножестве.
- Критичные ошибки: нет валидной базы, нет валидных клиентов/ингредиентов, критичная ошибка конфигурации — показывается validation/error message и bootstrap отключается.
- Источники данных: `ClientQueueSO` приоритетнее legacy `clients[]`; имена семейств берутся из `FamilyDisplayConfigSO`.

## 7. Точки расширения

| Цель | Что менять | Что не трогать |
|---|---|---|
| Новый ингредиент/клиент | SO asset + добавить в `ScentDatabaseSO`/`ClientQueueSO` | Код цикла, если поля уже поддерживаются |
| Новое отображение семейства | `FamilyDisplayConfigSO` | `MixingSession`/`ScentEvaluator` |
| Новый UI | Реализация `IMixingView` или замена `MixingView` | Domain/Application правила |
| Новый источник диалогов | Реализация `IDialogueGateway` | `MixingSession` flow, кроме нового контракта |
| Новые звуки/аудио-провайдер | Реализация `ISfxGateway` | Игровая логика submit/result |
| Новое правило оценки | `ScentEvaluator`/`ScentDatabase` tuning | UI-контракт, если результат тот же |
| Новое правило валидации | `RecipeValidator` + `RecipeErrorCode` + `ValidationMessageMapper` | UI-адаптер |

## 8. Известные архитектурные ограничения

- `ScentFamily` — enum в коде: новые семейства требуют изменения кода, не только data assets.
- `MixingView` содержит scene bindings; отсутствующий `validationText` в сцене ухудшает UX, хотя fallback есть в `Debug.LogWarning`.
- Bootstrap сейчас частично зависит от ручной настройки сцены: mixer groups, SFX clips, MusicPlayer, ссылки в Inspector.
- `RecipeEntryVM` сейчас использует `id` как display name; для полного data-driven UI желательно брать отображаемое имя из каталога/визуальной карты.
- Runtime/Play Mode проверка в этом документе не выполнялась; схема отражает кодовую архитектуру репозитория.
