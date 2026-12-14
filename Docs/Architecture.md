# Карта проекта

В [Vysota.unity](../Assets/Vysota/Scenes/Vysota.unity) находятся FarmGame и корень «Усадьба». FarmGame передаёт FarmClient ссылки на UIRoot, Input Actions и [FarmScenery](../Assets/Vysota/Scripts/World/FarmScenery.cs). FarmClient создаёт сессию, передаёт команды и обновляет представление. При уничтожении объекта FarmGame вызывает FarmClient.Dispose.

## Окружение усадьбы

Рельеф, здания, дорога, ограды и фоновые острова собраны из [префабов](../Assets/Vysota/Art/Island) и видны до Play. FarmScenery хранит ссылки на коллайдеры, подвижные узлы и образцы для посадки и строительства. FarmLevel обновляет освещение и анимацию. При смене сессии FarmClient освобождает объекты текущей игры и повторно использует окружение. [Порядок правки моделей](ArtPipeline.md#усадьба-в-unity).

Для новой игры хост передаёт в Farm.Create позиции включённых деревьев из группы «Роща». Forestry.SeedGrove проверяет границы и отступы. Сохранённые позиции, идентификаторы, рост и зарубки приходят из WorldState. У гостя источником состояния служит снимок хоста. Визуальные экземпляры создаются по этим данным, поэтому после рубки исходные префабы остаются на месте. Для симуляции без сцены используется SimulationGrove.

## Где искать механику

Весь код и определения сборок находятся в [Scripts](../Assets/Vysota/Scripts). Сетевой обмен и сериализация находятся в [Networking](../Assets/Vysota/Scripts/Networking), проверки в [Tests](../Assets/Vysota/Scripts/Tests), инструменты редактора в [Editor](../Assets/Vysota/Scripts/Editor).

В [Gameplay](../Assets/Vysota/Scripts/Gameplay) каждая механика получает свою папку. Например, в [Tractor](../Assets/Vysota/Scripts/Gameplay/Tractor) лежат правила и расчёт движения, в `Controls` обработка ввода, в `Visuals` модель и анимация. В [Well/UI](../Assets/Vysota/Scripts/Gameplay/Well/UI) находятся View и Presenter колодца. [Префаб колодца](../Assets/Vysota/UI/Gameplay/Well/Well.prefab) лежит вместе с другими ресурсами интерфейса. Общие меню и HUD используют код из [Scripts/UI](../Assets/Vysota/Scripts/UI).

В [Core](../Assets/Vysota/Scripts/Core) находятся запуск игры, цикл симуляции, общие модели и диспетчер команд. Код, который используют разные механики, распределён по папкам World, Characters, Camera, Audio, Rendering и VFX. Настройки меняют в [Configuration](../Assets/Vysota/Configuration), определения профилей лежат в [Scripts/Configuration](../Assets/Vysota/Scripts/Configuration). Путь для Resources.Load отсчитывается от ближайшей папки Resources.

### Как найти код по типу

Каждый самостоятельный тип объявлен в отдельном файле. Вложенные типы, которыми пользуется только один класс, остаются внутри него. Крупные классы разделены на части `partial` по задачам. Все части одного класса собираются в одной сборке.

| Задача | Где искать |
| --- | --- |
| Изменить модель мира или запрос к ней | [WorldState](../Assets/Vysota/Scripts/Core/GameState/WorldState.cs), [Worker](../Assets/Vysota/Scripts/Core/GameState/Worker.cs), [Site](../Assets/Vysota/Scripts/Core/GameState/Site.cs) и [WorldQuery](../Assets/Vysota/Scripts/Core/GameState/WorldQuery.cs) в Core/GameState |
| Добавить действие | Метод с `[ServerRpc]` в папке механики. [Примеры RPC и свойств](Network.md#новая-механика). Генератор создаёт тип запроса, вызов и предпросмотр. [Husbandry.cs](../Assets/Vysota/Scripts/Core/Commands/Husbandry.cs) отвечает за режим работника, Evaluate и Apply. |
| Изменить поведение клиента | [FarmClient.cs](../Assets/Vysota/Scripts/Core/Bootstrap/FarmClient.cs) отвечает за запуск и завершение сессии, [GameLoop](../Assets/Vysota/Scripts/Core/Bootstrap/FarmClient.GameLoop.cs) за кадр и движение, [Interaction](../Assets/Vysota/Scripts/Core/Bootstrap/FarmClient.Interaction.cs) за выбор и прицеливание |
| Изменить параметры механики | В [Configuration](../Assets/Vysota/Scripts/Configuration) лежат классы профилей Unity, в [Definitions](../Assets/Vysota/Scripts/Configuration/Definitions) структуры записей, в [Rules](../Assets/Vysota/Scripts/Configuration/Rules) правила для симуляции |
| Изменить транспорт сессии | [ITransport](../Assets/Vysota/Scripts/Networking/Transport/ITransport.cs), [SocketTransport](../Assets/Vysota/Scripts/Networking/Transport/SocketTransport.cs) и [SteamTransport](../Assets/Vysota/Scripts/Networking/Transport/SteamTransport.cs) |

В [Art/Shaders](../Assets/Vysota/Art/Shaders) лежат шейдеры мира и общие файлы HLSL. Материалы, создаваемые в коде, получают шейдеры через `GameConfig.Active.Shaders`. Ссылки хранятся в [GameConfig.asset](../Assets/Vysota/Resources/GameConfig.asset) и не участвуют в расчёте хеша игровых правил.

В [Audio](../Assets/Vysota/Audio) лежат фоновые записи и короткие эффекты. [FarmSound](../Assets/Vysota/Scripts/Audio/FarmSound.cs) берёт клипы из поля `Clips` в [Audio.asset](../Assets/Vysota/Configuration/Audio.asset). Имена клипов должны быть уникальными, порядок в списке произвольный. Параметры импорта задаёт [FarmAudioImport](../Assets/Vysota/Scripts/Editor/Importers/FarmAudioImport.cs).

## Сборки

Папка механики наследует `Vysota.Simulation`. Для подпапок Controls, Visuals и UI добавляйте `.asmref` по образцу соседних механик. Они включают код в Vysota.Application, Vysota.World и Vysota.UI соответственно. Части FarmLevel и FarmArt должны компилироваться вместе в Vysota.World. Библиотека предметов в Gameplay/Inventory/Items имеет собственный `.asmdef`.

| Сборка | Данные и ответственность |
| --- | --- |
| Vysota.Configuration | GameConfig в Resources ссылается на профили в Assets/Vysota/Configuration и тему в Assets/Vysota/UI/Themes. GameRules проверяет значения, копирует таблицы и рассчитывает SHA-256 по игровым полям в фиксированном порядке. Камера, громкость, текст и оформление локальны. |
| Vysota.Inventory | Независимая от Unity библиотека предметов и операций над ячейками. Каталог Items, ItemStack, IInventoryView и IInventory. |
| Vysota.Network.Contracts | Атрибуты, разрешённые режимы работника и ReplicaNode. Общие объявления позволяют симуляции обходиться без зависимости от транспорта. |
| Vysota.Simulation | WorldState хранит ферму. Farm.Tick делит время на шаги и вызывает выращивание, экономику, транспорт и бой. FarmCommands.Evaluate возвращает доступность команды и текст подсказки. Apply повторно проверяет команду перед расходом предметов исполнителя и денег бригады. |
| Vysota.Serialization | Wire и таблицы полей задают двоичное представление. LegacyFields фиксирует порядок сохранений 0C. Числовые ключи установленных полей, действий и предметов сохраняются. |
| Vysota.Persistence | FarmSave проверяет версию и контрольную сумму файла, а при записи атомарно заменяет существующее сохранение. |
| Vysota.Network | Session и RpcBus обрабатывают адресацию, команды и вход через TCP или Steam. WorldReplication хранит номер ревизии для каждого гостя. EntityDelta один раз за сетевой тик собирает изменения полей и состав коллекций. PosePacket отделяет управление позой своего работника от авторитетных событий. |
| Vysota.Input | GameInput переключает карты Character, UI и Vehicle из Assets/Vysota/Input/InputSystem_Actions.inputactions по состоянию местного работника и открытому экрану. Клавиатура с мышью и геймпад вызывают общие действия. EventSystem использует тот же экземпляр действий. Правый стик управляет обзором в игре и виртуальной мышью в меню. |
| Vysota.World | FarmLevel управляет узлами сцены, FarmArt отображает работников, предметы и события. RailTrajectory принадлежит симуляции, RailMotion сглаживает клиентские снимки. [HandRig](../Assets/Vysota/Scripts/Characters/Hands/HandRig.cs) берёт позу кисти и поправку камеры из одного клипа. [Visuals.Eye](../Assets/Vysota/Scripts/Camera/Visuals.cs) применяет её перед проверкой прицела. Visuals рисует мир в текстуру высотой 360 строк. |
| Vysota.UI | UIRoot содержит отдельную камеру, поверхность вывода мира и ссылки на префабы. Меню и HUD редактируются в Assets/Vysota/UI, префабы механик лежат в Assets/Vysota/UI/Gameplay. Типизированные View хранят ссылки на uGUI/TMP, Presenter привязывает команды и отображает результат. |
| Vysota.Application | FarmClient связывает ввод, сессию и визуализацию. Контроллеры расположены в Controls соответствующих механик. |
| Vysota.Tests | Проверки игрового состояния, сохранения и загрузки, сети и ресурсов выполняются в редакторе. Точка входа — [NetworkChecks](../Assets/Vysota/Scripts/Tests/Network/NetworkChecks.cs). |
| Vysota.Editor | Импорт аудио и сборка Windows. Перед сборкой запускается InterfaceChecks из Vysota.Tests. |

## Предметы и рюкзаки

Единственный источник количества и раскладки — `Worker.Pack`. Для чтения принимай `IInventoryView`. Индексатор с `ItemId` считает все единицы вида, с `int` возвращает одну ячейку. `Find(ItemId.None)` находит свободную ячейку. У инструмента один экземпляр, его уровень хранится в `ItemStack` и переезжает вместе с ним.

В инвентаре 36 ячеек. Индексы от 0 до 8 соответствуют нижнему ряду и клавишам 1–9. Остальные три ряда занимают индексы с 9 по 35. Номер активной ячейки хранится в `ActiveSlot`. Вещь в руке всегда определяется через `Held`, в том числе после обмена или расхода последнего предмета.

`SelectSlot` меняет только выбор. `EquipSlot` обменивает две ожидаемые стопки и выбирает целевую ячейку панели одной командой. При действии хост проверяет предмет в руке отправителя. Передавай `TryUseHeld` ожидаемый `ItemId` и признак применения. При посадке, установке и подкормке он списывает одну единицу именно из руки. Для нового действия добавь соответствие в `PackInventory.ToolFor`, проверку в симуляции и при необходимости позу в `HandRig`.

Для изменения принимай `IInventory`. У `TryAdd` и `TryRemove` количество должно быть положительным. `CanExchange` проверяет расходы и результат на копии сетки. `TryExchange` применяет их целиком, в том числе если место для результата освободилось при списании. Проверку грузоподъёмности и продажу излишков выполняет симуляция. Для добычи вызывай `PackEconomy.Receive` с тем же набором предметов в предварительном и фактическом проходах. Возврат станка и изготовление предметов требуют свободного места без продажи.

Сервер выбирает рюкзак по отправителю команды. Для переноса `PackInventory.StackMove` передаёт две ожидаемые стопки. Хост сверяет их с текущими ячейками. Изменения в других ячейках не мешают переносу. Деньги, развитие бригады, уровень сети поливалок и состояние питомника остаются в мире.

## Новый предмет и рецепт

1. В [ItemId.cs](../Assets/Vysota/Scripts/Gameplay/Inventory/Items/ItemId.cs) добавь свободный числовой идентификатор. В [Items.cs](../Assets/Vysota/Scripts/Gameplay/Inventory/Items/Items.cs) добавь запись с названием, индексом значка в Station, размером стопки и весом. Для инструмента укажи `limit: 1, tool: true`. Для нового груза задай цену и резерв в `PackEconomy`. Новых полей в `WorldState` и `Wire` для обычного предмета не требуется.
2. В [Production.asset](../Assets/Vysota/Configuration/Production.asset) добавь следующий ID рецепта, номер станка, подпись, ингредиенты `Ingredients`, результат `Output` и количество `Quantity`. У каждого ингредиента свой `ItemId` и положительное количество. Для обычного изготовления используй `Product = 0`. Код 7 оставлен для улучшения сети. Стоимость и списание используют одну таблицу. Хеш GameRules учитывает игровые поля каталога и рецептов.
3. Начальное снаряжение задаёт `PackInventory.Starter`. При повторном подключении игрок получает свой рюкзак из мира хозяина.

## Сохранение и вход

У всех участников действуют правила текущей сборки. Файл содержит состояние игры. При первом подключении гость сообщает версию приложения, хеш правил и хеш сетевой схемы. Хозяин отправляет объяснение несовместимости до добавления нового работника. После успешной проверки гость получает Welcome и полный снимок.

Границы единственной игровой площадки и полёта заданы в [Islands.asset](../Assets/Vysota/Configuration/Islands.asset). Схема хеша правил имеет номер 3. Поля Islands и BaseIsland зарезервированы в Wire, их значение должно быть нулевым. Команда BuyIsland отклоняется без списания денег.

Формат файла `0x5659530D`, протокол `0x560D`. Активные рюкзаки входят в снимок вместе с работниками. Идентификаторы профилей и список рюкзаков отсутствующих игроков сериализуются только в файле фермы. На выходе Farm.Leave переносит рюкзак в этот список, Farm.Join при входе забирает его обратно. Хозяин сохраняет своё место при смене транспорта. Steam использует идентификатор отправителя. В TCP применяется GUID из PlayerPrefs клиента. Это идентификатор для игры с доверенными участниками, он не подтверждает личность.

[FarmSave](../Assets/Vysota/Scripts/SaveSystem/FarmSave.cs) читает текущий формат и предыдущий 0x5659530C в `Application.persistentDataPath/sovhoz.vys`. При неизвестной версии, повреждении контрольной суммы SHA-256 или наличии купленных островов загрузка завершается ошибкой. Открытие файла не меняет его содержимое. После записи через временный файл предыдущая версия остаётся в `.bak`. У рюкзака ровно 36 ячеек и один байт с номером активной ячейки. Общие столы и стартовую рощу создаёт только новая игра.

## Проверки

Группы зарегистрированы в [NetworkChecks.cs](../Assets/Vysota/Scripts/Tests/Network/NetworkChecks.cs). Сценарии подключения и перезапуска лежат в [NetworkChecks.Session.cs](../Assets/Vysota/Scripts/Tests/Network/NetworkChecks.Session.cs), движения и восстановления позы в [NetworkChecks.Motion.cs](../Assets/Vysota/Scripts/Tests/Network/NetworkChecks.Motion.cs). [FarmChecks.cs](../Assets/Vysota/Scripts/Tests/Gameplay/FarmChecks.cs) запускает проверки из файлов FarmChecks.Field, Combat, Pack, Vehicles, Fishing и Trains.

NetworkChecks запускает проверки симуляции, чистоты команд, правил, интерфейса, совместимости и TCP. Стандартные сценарии ограничены тремя игроками в мире. InterfaceChecks дополнительно вызывается перед обеими сборками. Временный файл, переданный в FarmSave.Load/Save, позволяет проверить запись и загрузку без обращения к слоту игрока.
