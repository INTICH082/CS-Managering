# CS2 Esports Manager — Техническая архитектура

## 1. Общие принципы
- **Движок:** Unity 6 (`6000.6.10f1`), PC (Windows).
- **Язык:** C# (строго в рамках совместимости **C# 9.0 / .NET Standard 2.1** для ядра и модулей).
- **Data-Driven & Pure Simulation:** вся бизнес-логика, AI, расчёт матчей, экономика и календарь находятся в сборках без зависимости от `UnityEngine` (`noEngineReferences: true`).
- **UI-технология:** **UI Toolkit (`UXML` + `USS`)** для всех экранов менеджера (единая дизайн-система Dark UI через CSS-переменные, лёгкая кастомизация тем, ассетов, спрайтов и шрифтов, встроенные `USS transitions` и кастомная графика через `Painter2D`) + 2D/векторный рендер для **Match Viewer** и **Тактического редактора**.

---

## 2. Структура сборок (Assembly Definitions)

```text
CSManager.Core              (Pure C#, no UnityEngine)
  ▲
CSManager.Domain            (Pure C#, модели данных, DTO, конфиги эпох)
  ▲
CSManager.Systems.*         (Pure C#, подсистемы: MatchEngine, AI, Transfers, Competitions, Finance, Media, ...)
  ▲
CSManager.Simulation        (Pure C#, оркестратор календарных тиков, LOD-симуляция мира)
  ▲
CSManager.UnityAdapters     (UnityEngine: загрузка ScriptableObjects/JSON, I/O сохранений, Awaitable-обёртки)
  ▲
CSManager.Presentation      (UnityEngine + UI Toolkit + InputSystem: экраны, ViewModels, 2D Match Viewer)
```

### Правила зависимостей
1. Подсистемы (`Players`, `Transfers`, `Training`, `MatchEngine`, `AI`, `Competitions`, `Finance`, `Media`, `Analytics`) **не обращаются к `Presentation`**.
2. Межмодульная коммуникация — через узкие интерфейсы и шину доменных событий (`IDomainEventBus`), чтобы избежать циклических связей.
3. Все ссылки между сущностями в `WorldState` — через типизированные строковые ID (`PlayerId`, `TeamId`, `OrgId`, `TournamentId`, `MatchId`), что гарантирует чистую сериализацию без циклов.

---

## 3. Многоуровневая симуляция мира (Simulation LOD)
При 300+ командах и ~2000 игроках в мире:
- **Tier 1 (Высокая детализация):** все матчи команды игрока и ключевые стадии крупных LAN/Major турниров рассчитываются полным пораундовым `MatchEngine` с сохранением `MatchSimulationResult`.
- **Tier 2 (Средняя детализация):** прочие матчи тир-1/тир-2/тир-3 турниров рассчитываются быстрой статистической моделью на основе рейтингов игроков, пула карт, тактик, формы и правил текущей эпохи (MR15/MR12), формируя полноценную статистику игроков (`Kills`, `Deaths`, `ADR`, `Rating`).
- **Tier 3 (Фоновая детализация):** любительские и локальные квалификации вне фокуса агрегируются пакетно с обновлением рейтингов и прогресса молодых игроков.

---

## 4. Историческая система времён и правил (`TimelineService`)
1. В базе хранятся **Снимки эпох (Era Presets)** для каждой стартовой точки (2012, 2014, 2018, 2020, 2023, 2025+).
2. Каждая дата имеет активный `EraRuleset`:
   - `RoundsPerHalf` (`15` для MR15, `12` для MR12)
   - `OvertimeRoundsPerHalf` (`3` или `5`)
   - `ActiveMapPool` (список ID карт)
   - `IsCs2Engine`, `HasMajorSystem`, `HasVrsRanking`
   - `EconomyScaleMultiplier` (масштаб призовых и зарплат относительно 2025 года)
3. `TimelineService` хранит список `TimelineMilestone` с датами срабатывания. При достижении календарной даты `GameCalendar` применяет изменения к `WorldState.ActiveRuleset` и публикует `EraMilestoneTriggeredEvent`, на который реагируют `Competitions`, `MatchEngine`, `Finance` и `Media`.

---

## 5. Система сохранений и версионирования
- Сохранение упаковывается в `SaveEnvelope` с полями `SchemaVersion`, `SavedAtUtc`, `CampaignName`, `GameDate`, `PayloadJson`.
- При загрузке старого сохранения запускается цепочка `SaveMigrationPipeline` (`v1 -> v2 -> ... -> CurrentVersion`).
- Запись выполняется атомарно (запись во временный `.tmp` файл → замена основного файла) с отдельными слотами для автосохранений и ручных сохранений.

---

## 6. Проверка и тестирование
- **EditMode (NUnit):** тестирование `GameDate`, `GameCalendar`, `TimelineService`, `DomainEventBus`, `SaveMigrationPipeline`, экономики, трансферов, турнирных сеток, `MatchEngine` (тысячи матчей на баланс и инварианты).
- **PlayMode:** тестирование загрузки сцен, биндинга UI Toolkit и воспроизведения `Match Viewer`.
