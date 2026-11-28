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

`IMixingView` — граница между `MixingSession` и UI. Контракт передаёт только VM/id/enum, без `Sprite`, `Ingredient`, `RecipeEntry`, `IngredientTint`.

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

## 5. Data-driven и валидация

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

## 6. Точки расширения

| Цель | Что менять | Что не трогать |
|---|---|---|
| Новый ингредиент/клиент | SO asset + добавить в `ScentDatabaseSO`/`ClientQueueSO` | Код цикла, если поля уже поддерживаются |
| Новое отображение семейства | `FamilyDisplayConfigSO` | `MixingSession`/`ScentEvaluator` |
| Новый UI | Реализация `IMixingView` или замена `MixingView` | Domain/Application правила |
| Новый источник диалогов | Реализация `IDialogueGateway` | `MixingSession` flow, кроме нового контракта |
| Новые звуки/аудио-провайдер | Реализация `ISfxGateway` | Игровая логика submit/result |
| Новое правило оценки | `ScentEvaluator`/`ScentDatabase` tuning | UI-контракт, если результат тот же |
| Новое правило валидации | `RecipeValidator` + `RecipeErrorCode` + `ValidationMessageMapper` | UI-адаптер |

## 7. Известные архитектурные ограничения

- `ScentFamily` — enum в коде: новые семейства требуют изменения кода, не только data assets.
- `MixingView` содержит scene bindings; отсутствующий `validationText` в сцене ухудшает UX, хотя fallback есть в `Debug.LogWarning`.
- Bootstrap сейчас частично зависит от ручной настройки сцены: mixer groups, SFX clips, MusicPlayer, ссылки в Inspector.
- `RecipeEntryVM` сейчас использует `id` как display name; для полного data-driven UI желательно брать отображаемое имя из каталога/визуальной карты.
- Runtime/Play Mode проверка в этом документе не выполнялась; схема отражает кодовую архитектуру репозитория.
