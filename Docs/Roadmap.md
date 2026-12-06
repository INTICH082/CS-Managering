# CS2 Esports Manager — Дорожная карта и статус реализации

> Живой документ: обновляется после завершения каждого этапа.

## Этап 0 — Подготовка и разметка проекта (Завершён)
- [x] Анализ концепции, GDD и технической архитектуры (`Docs/GDD.md`, `Docs/Architecture.md`).
- [x] Разметка структуры папок `Assets/_Project/` и `.asmdef` сборок.
- [x] Базовый `Core`: `EntityIds`, `GameDate`, `SeededRandom`, `DomainEventBus`, `GameCalendar` (с поддержкой перемотки дат), `EraRuleset` + `TimelineService` (исторические вехи: MR15 -> CS2/MR12 -> VRS), `SaveMigrationPipeline`.
- [x] Набор `EditMode` NUnit-тестов для всего слоя `Core` и `Domain.Timeline` (12/12 тестов пройдено).

## Этап 1 — Foundation (Завершён)
- [x] Реальный JSON-сериализатор (`DataContractJsonSaveSerializer`) и атомарное файловое хранилище (`LocalFileSaveRepository`) с автосохранениями и списком слотов.
- [x] Базовые модели мира (`WorldState`, `Organization`, `Team`, `NewsItem`, `HistoricalOrgCatalog` с `InspiredBy` и годами активности).
- [x] `CampaignFactory` и `CampaignSession`: старт в любой эпохе (2012..2025+, масштаб от ~60 до 300 команд), Режим A / Режим B, шаг `+1 день`, перемотка на заданную дату или до события с автопаузой на исторических вехах.
- [x] UI Toolkit оболочка (`MainShell.uxml`, `DarkTheme.uss`, `MainShellController`, `GameEntryPoint`) с авто-запуском в Play Mode.
- [x] Интеграционные тесты (`CampaignAndSaveIntegrationTests`) и проверка компиляции всех Unity-скриптов (0 ошибок, 0 предупреждений).

## Этап 2 — Players, Teams & Historical World Database (Завершён)
- [x] Модели `Player` (`13` игровых + `8` психологических статов, `6` ролей с мульти-владением, контракты, рыночная стоимость, возраст от `BirthDateIso`, потенциал, форма, усталость, мораль, `InspiredBy`, `LongevityFactor`, `DebutYear`).
- [x] [`HistoricalPlayerCatalog`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Domain/Players/HistoricalPlayerCatalog.cs) + [`PlayerFactory`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Players/PlayerFactory.cs) + [`PlayerWorldSeeder`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Players/PlayerWorldSeeder.cs): полные 5-игроковые составы для всех 60..300 команд, свободные агенты и появление исторических талантов по их `DebutYear`.
- [x] [`PlayerProgressionService`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Players/PlayerProgressionService.cs): ежедневное восстановление усталости/формы, еженедельный рост молодёжи, индивидуальное старение с учётом роли и `LongevityFactor`, пенсия и регены.
- [x] [`TeamRosterService`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Players/TeamRosterService.cs) и миграция сохранений `v1 -> v2` ([`WorldStateV1ToV2Migration`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Persistence/WorldStateMigrations.cs)).
- [x] Экраны **Squad & Player Profile**, браузер свободных агентов и инспекция любого состава из рейтинга команд в UI Toolkit.

## Этап 3 — Match Engine (Завершён)
- [x] Пространственный граф зон карты (`MapGraph`, `MapGraphCatalog`) для всех соревновательных карт 2012–2026 (`de_dust2`, `de_mirage`, `de_inferno`, `de_nuke`, `de_train`, `de_overpass`, `de_cobblestone`, `de_cache`, `de_vertigo`, `de_ancient`, `de_anubis`) с координатами `0..1` для будущего 2D Match Viewer.
- [x] Пораундовый симулятор (`MatchSimulator`, `RoundEconomyEngine`, `MapVetoService`): пистолетки, экономика с loss-bonus и сохранением оружия, гранаты, дуэли с учётом 13+8 статов, трейды, клатчи, смена сторон (`MR15` и `MR12` из `EraRuleset`) и овертаймы.
- [x] Единый `MatchSimulationResult`, `PlayerMatchStats` (K/D/A, ADR, KAST%, HS%, HLTV Rating), `LiveCommentaryGenerator` и сохранение истории в `WorldState.RecentMatches` (`SchemaVersion = 3` + миграция `v2 -> v3`).
- [x] Экран **Matches** (Матч-центр): режимы **Instant Simulation** и **Live Text Commentary** (пошагово/автовоспроизведение), таблица статистики и лента раундов.
- [x] Баланс- и инвариант-тесты (`MatchEngineTests`: MR15/MR12, детерминизм, 100-матчевый баланс Tier1 vs Amateur, 25/25 пройдено).

## Этап 4 — Management (Завершён — Играбельный MVP достигнут)
- [x] **Персонал (8 специализаций):** [`StaffModels.cs`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Domain/Staff/StaffModels.cs) + [`StaffService`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Staff/StaffService.cs) (`HeadCoach`, `AssistantCoach`, `Analyst`, `Scout`, `Manager`, `Psychologist`, `PRManager`, `PerformanceCoach`) с модификаторами систем, наймом и увольнением.
- [x] **Тренировочная система:** [`TrainingModels.cs`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Domain/Training/TrainingModels.cs) + [`TrainingService`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Training/TrainingService.cs) — 10 типов тренировок по дням недели (`Mon–Sun`), интенсивность и буткемпы (`7`/`14` дней) с влиянием на статы, синергию, комфорт карт и усталость.
- [x] **Тактическая система:** [`TacticsModels.cs`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Domain/Tactics/TacticsModels.cs) + [`TacticsService`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Tactics/TacticsService.cs) — настройка T/CT стратегий, пистолеток и экономики по картам, сохраняемые пресеты и прямая интеграция в [`MatchSimulator`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/MatchEngine/MatchSimulator.cs) и [`RoundEconomyEngine`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/MatchEngine/RoundEconomyEngine.cs).
- [x] **Трансферный рынок и скаутинг:** [`TransferModels.cs`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Domain/Transfers/TransferModels.cs) + [`TransferService`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Transfers/TransferService.cs) — скаутинг с туманом войны, подписание свободных агентов, выкупы/покупки, аренды с автовозвратом, продление/расторжение контрактов и трансферные слухи.
- [x] UI экраны **Transfers & Scouting**, **Training**, **Tactics**, **Staff** ([`ManagementViewsPresenter`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Presentation/UI/ManagementViewsPresenter.cs)), миграция `v3 -> v4` ([`WorldStateV3ToV4Migration`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Persistence/WorldStateMigrations.cs)) и 30/30 пройденных тестов ([`ManagementSystemsTests`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Tests/EditMode/ManagementSystemsTests.cs)).

## Этап 5 — AI World (Завершён)
- [x] Профили AI-организаций ([`AiOrgModels.cs`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Domain/AI/AiOrgModels.cs), [`AiProfileFactory`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/AI/AiProfileFactory.cs)): спортивные цели (`WinMajor`, `ReachTop10`, `EstablishTop30`, `DevelopAndSell`, `SurviveFinancially`), трансферная политика (`BuySuperstars`, `DevelopYouth`, `MoneyballValue`, `RegionalCore`), финансовая стратегия и память прошлых решений.
- [x] Координатор живого мира [`AiWorldCoordinator`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/AI/AiWorldCoordinator.cs): ежемесячная экономика AI, фоновые LOD Tier 2 матчи сцены, экстренное закрытие 5-ок, Utility AI трансферы/смены тренеров с 45-дневной оценкой последствий и адаптацией, пополнение пула свободных агентов и историческое расширение числа команд при смене эпох.
- [x] Отображение AI-стратегии при инспекции соперников, миграция `v4 -> v5` ([`WorldStateV4ToV5Migration`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Persistence/WorldStateMigrations.cs)) и 3-летний стресс-тест 300-командной сцены (35/35 тестов пройдено, [`AiWorldTests`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Tests/EditMode/AiWorldTests.cs)).

## Этап 6 — Competitions & Rankings (Завершён)
- [x] Турнирные модели ([`CompetitionModels.cs`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Domain/Competitions/CompetitionModels.cs)): типы турниров (`LocalCup`, `RegionalCup`, `OnlineLeague`, `Qualifier`, `LanEvent`, `InternationalChampionship`, `Major`), форматы (`SingleElimination`, `DoubleElimination`, `RoundRobin`, `SwissSystem`, `GroupsAndPlayoffs`), инвайты, таблицы и история.
- [x] Генератор и оркестратор турниров ([`BracketGenerator`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Competitions/BracketGenerator.cs), [`TournamentCoordinator`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Competitions/TournamentCoordinator.cs)): сезонное расписание с учётом эпох (без Major/VRS в 2012, с Major после 2013 и VRS с 2025), квалификации в Major, призовые, трофеи организаций и MVP турнира.
- [x] UI экран **Competitions & Ranks** ([`CompetitionsViewPresenter`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Presentation/UI/CompetitionsViewPresenter.cs)): вкладки турниров/сеток (приём/отказ инвайтов, запуск турнирного матча), региональный фильтр HLTV/VRS рейтинга и архив истории/MVP.
- [x] Миграция `v5 -> v6` ([`WorldStateV5ToV6Migration`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Persistence/WorldStateMigrations.cs)) и тесты всех 5 форматов и цикла турниров (39/39 тестов пройдено, [`CompetitionsTests`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Tests/EditMode/CompetitionsTests.cs)).

## Этап 7 — Business & Media (Завершён)
- [x] Модели финансов и медиа ([`FinanceModels.cs`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Domain/Finance/FinanceModels.cs), [`MediaModels.cs`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Domain/Media/MediaModels.cs)).
- [x] [`FinanceService`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Finance/FinanceService.cs): спонсорские контракты с KPI (ранг + посты), ежемесячный денежный поток и P&L отчёты, кредиты и досрочное погашение, апгрейд 4 объектов инфраструктуры (база влияет на скорость тренировок!), открытие **Молодёжной академии** с набором 15–17-летних юниоров и переводом в основу.
- [x] [`MediaService`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Media/MediaService.cs): публикации постов, интервью (3 тона), платные рекламные кампании, реакции аудитории, подписчики и привлекательность для спонсоров.
- [x] UI экраны **Finance & Academy** и **Social Media** ([`BusinessMediaPresenter`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Presentation/UI/BusinessMediaPresenter.cs)), миграция `v6 -> v7` ([`WorldStateV6ToV7Migration`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Scripts/Simulation/Persistence/WorldStateMigrations.cs)) и 43/43 пройденных тестов ([`BusinessAndMediaTests`](file:///c:/Users/KSK-SHOP/CS%20Managering/Assets/_Project/Tests/EditMode/BusinessAndMediaTests.cs)).

## Этап 8 — Advanced Features (2D Match Viewer, Тактический редактор, Аналитический центр — Следующий)
- [ ] **2D Match Viewer** (миникарта сверху, позиции, киллфид, экономика, скорость/пауза/перемотка, POV игрока).
- [ ] Интерактивный **Тактический редактор** (выходы, ротации, ретейки, раскид).
- [ ] **Аналитический центр** (графики, таблицы, сравнение игроков, анализ соперника).

## Этап 9 — Polish
- [ ] Анимации UI, полировка UX, финальный баланс экономик и эпох, оптимизация.
