# Карта проекта

В [Vysota.unity](../Assets/Vysota/Scenes/Vysota.unity) находятся FarmGame и корень «Усадьба». FarmGame передаёт FarmClient ссылки на UIRoot, Input Actions и [FarmScenery](../Assets/Vysota/Scripts/World/FarmScenery.cs). FarmClient создаёт сессию, передаёт команды и обновляет представление. При уничтожении объекта FarmGame вызывает FarmClient.Dispose.

## Окружение усадьбы

При загрузке сцены FarmGame вызывает `FarmScenery.Prepare()`. Корень один раз собирает компоненты [SceneryPart](../Assets/Vysota/Scripts/World/SceneryPart.cs) среди всех потомков, включая скрытые. При равном приоритете порядок задают координаты X, Z, Y. Компонент проверяет свои ссылки в `Collect` и при необходимости добавляет данные в [FarmLayout](../Assets/Vysota/Scripts/Core/GameState/FarmLayout.cs). Декорациям без поведения достаточно префаба. [Как добавить экземпляр](ArtPipeline.md#усадьба-в-unity).

[FarmLevel](../Assets/Vysota/Scripts/World/FarmLevel.cs) привязывает компоненты к состоянию смены через `Bind`, сопоставляет коллайдеры с целями и вызывает `Tick` из общего цикла кадра. При возврате в меню `Dispose` освобождает привязки в обратном порядке. Сами префабы остаются в сцене. Колодцы, станции и скамейки хранят ссылки и логику в Visuals соответствующей механики. За деревья отвечают GroveSession, за домашних рыб — FishPens. Поля и новые постройки показывает WorksView. Для простого движения декорации достаточно переопределить `SceneryMotion.Sample`.

FarmLayout содержит позиции и повороты без ссылок на Unity-объекты. FarmObject.Spawn выдаёт каждому игровому префабу ID через NextId. Места скамеек, парковка и точки рыб упорядочены внутри расстановки. Для симуляции без сцены предусмотрен FarmLayout.Standard(). Деревья новой смены берутся из «Рощи», затем их состояние хранится в Sites. Снимок и файл фермы содержат расстановку. При подключении гостя хост сверяет её хеш. При продолжении смены FarmClient сравнивает хеши расстановки в файле и в сцене.

Для новой игры хост передаёт в Farm.Create позиции включённых деревьев из группы «Роща». Forestry.SeedGrove сохраняет якоря сцены. Forestry.OuterGrove подбирает позиции во внешнем кольце свободной земли по зерну мира. Деревья — обычные Site со стабильным ID, ростом и зарубками. После загрузки или подключения их берут из состояния хоста.

В [Meadow](../Assets/Vysota/Scripts/Gameplay/Forestry/Meadow.cs) хранятся правила роста и приминания. Координаты 1024 участков вычисляются из зерна и индекса. Два бита на участок в Works.Meadow задают отсутствие растительности, траву, цветы или куст. Хост проверяет подходящие места группами, включая переход через полночь. За строительство отвечает Construction.Install, мотыга очищает только выбранную клетку. При езде проверяется отрезок движения у земли. Старая точка колёс сбрасывается при отрыве и смене водителя. [WorksView.Meadow](../Assets/Vysota/Scripts/Gameplay/Forestry/Visuals/WorksView.Meadow.cs) обновляет только изменившиеся группы. Меши и сезонный материал принадлежат игровой сессии.

Положение наблюдателей вычисляет FarmArt.ObserverPosition. Декоративный автобус и воздушные шары проверяются по габаритам вдоль траекторий в ProjectChecks. Маршрут автобуса, который привозит игроков, остаётся игровым.

## Как добавить игровую механику на префаб

Рабочий пример — [WorkingMill](../Assets/Vysota/Art/Island/Homestead/WorkingMill.prefab) и [папка Windmill](../Assets/Vysota/Scripts/Gameplay/Windmill). Основная сцена сохраняет декоративную мельницу. Игровую версию можно поставить на свободной земле под «Усадьбой» перед запуском смены.

1. В папке механики объявите в пространстве имён Vysota публичный класс правил `[ReplicatedEntity(Key="...")] public sealed partial class … : FarmMechanic`. Выберите постоянный ключ. Генератор создаёт фабрику `MechanicCatalog` при компиляции.
2. Объявите состояние через `[Replicated] private float _Angle;`. Меняйте его через свойство `Angle`. Начальные значения задаются в полях или в `Create`. Хост вызывает `Tick` с шагом симуляции. Расстановка содержит исходные настройки, каждый экземпляр получает своё состояние.
3. Верните из `Actions` список `MechanicAction` с постоянными числовыми ключами и названиями для инспектора. `Available` выбирает актуальные варианты, например запуск или остановку. Реализуйте `Preview` и `Apply` либо переопределите `Interact`, если нужны ID, расстановка или номер места. Предпросмотр и отказ сохраняют мир без изменений.
4. В `Visuals` используйте ссылку на Vysota.World и компонент `MechanicView<T>`. Настройте ссылки и `Radius` на корне префаба. При необходимости переопределите `Placement` для локальных точек, `Covers` для формы занятой земли, `Target` для движущегося объекта. В `Draw(T state, MechanicFrame frame)` используйте состояние текущего кадра. Полный снимок заменяет экземпляры. В `Released` верните модель в исходное состояние.
5. Добавьте [InteractionZone](../Assets/Vysota/Scripts/World/InteractionZone.cs) на каждую интерактивную часть. Укажите уникальный в пределах владельца ID зоны, локальные коллайдеры и действия из списка. Выберите кнопку и способ активации. Если несколько действий используют одну кнопку, оставляйте доступным одно из них через `Available`. Для пассивной механики список действий и зоны можно пропустить. Вложенная механика владеет собственными зонами.
6. Для длительного действия укажите `entersMode: true` в `MechanicAction`. Инспектор проверит, что на корне есть контроллер. Вызовите `ctx.Begin(id, action, slot, "Войти")` из `Interact`. Поместите наследник [InteractionMode](../Assets/Vysota/Scripts/Core/Bootstrap/InteractionMode.cs) на тот же объект, что и представление. В `Controls` нужна ссылка на Vysota.Application. Для инициализации используйте `Enter`, затем `Sync`, `Input`, `Draw` и `Hint` в общем цикле. Ввод отправляйте через `client.Play.Do(FarmObject.Input(player, command, value))`. Обработайте его в `Continue`. Команда 0 завершает режим через `Cancel`. Ресурсы освобождаются в `Released` у правил и `Exit` у контроллера.
7. Добавьте настроенный префаб в иерархию усадьбы. При дублировании ID зон сохраняются, а ID владельца создаётся заново. Добавлять тип в FarmClient, FarmLevel или центральный список команд не требуется.

## Взаимодействие в кадре

[InteractionController](../Assets/Vysota/Scripts/Core/Bootstrap/InteractionController.cs) проверяет прицел после обновления камеры. Действия рядом учитываются только при отсутствии прямой цели. Приоритет зоны, расстояние и ID определяют выбор. Преграда блокирует действие. После смены цели удержание начинается заново со следующего нажатия. Время удержания задаётся в Camera.asset.

[FarmLevel](../Assets/Vysota/Scripts/World/FarmLevel.cs) привязывает зоны к владельцам на время сессии. Динамические модели регистрируют коллайдеры через `Register<T>` при создании и снимают их через `Unregister` при замене или возврате в пул. Их обработчики используют тот же контроллер ввода. Пример — GroveSession и GroveController.

В `FarmLayout.Objects` хранится единственная расстановка. Списки станций, мест парковки и остальных типов вычисляются из неё. В `WorldState.Objects` лежат экземпляры с ID и реплицируемым состоянием. Общий рейс обслуживает выбранную станцию. [Сетевой контракт](Network.md#объекты-усадьбы).

### Камера в транспорте

[Visuals.Driving](../Assets/Vysota/Scripts/Camera/Visuals.Driving.cs) переключает местный вид в «Жигулях» и тракторе. Водителю доступны три ракурса. Пассажир чередует внешний вид и вид с правого сиденья. Смена роли сбрасывает ракурс, в том числе при передаче управления в воздухе. Действие `ChangeView` в карте `Vehicle` назначено на V и нажатие правого стика. Для `Unload` на картах `Character` и `Vehicle` используются U и крестовина вверх. Подсказки берут подписи из `GameInput.Label`. Трактор показывает ускорение и трюки, пока орудие поднято.

[SteeringRig](../Assets/Vysota/Scripts/Gameplay/Flight/Visuals/SteeringRig.cs) поворачивает обод вокруг оси колонки. Обе перчатки закреплены на ободе. Плечи и локти рассчитываются в системе координат куртки, поэтому наклон тракториста не смещает хват. Меши создаются при первой посадке через `SkyMotorParts`, повторно используются и удаляются вместе с машиной. Внешний вид, камеры водителя и пассажира показывают одну модель. `CarSteeringLock` и `TractorSteeringLock` в настройках камеры задают ход обода, физика транспорта от него не зависит.

Ближние ракурсы используют кузов `SkyMotor` и кабину `TractorRig`. Положение камеры, углы и поле зрения настраиваются в `Camera.asset`. В салоне скрывается голова только местного игрока вместе с её аксессуарами, в тракторе также скрыт корпус куртки. Руки остаются на руле. На снимке для слота водитель виден целиком. Выход из машины возвращает внешнюю камеру. Ракурс и угол осмотра не входят в сохранения и сетевые данные.

## Пни и металлолом

[FieldSupplies](../Assets/Vysota/Scripts/Gameplay/Forestry/FieldSupplies.cs) перебирает участки Meadow с нечётным шагом. Выбор зависит от зерна острова, вида ресурса и номера экземпляра. После привязки к сетке проверяются свободная земля, тропы, растительность, постройки, техника и дистанция до других ресурсов. Для первой пары приоритет у ближайших полян. Численность, отступ и базовые интервалы задаёт Cultivation.asset.

При успешной выдаче материалов команда переносит запись из `Sites` в `SupplyReturns`. Позиция больше не занята. FarmArt убирает модель и коллайдер. По истечении таймера Farm.Tick создаёт в другом месте новый Site с уникальным идентификатором. Если места нет, повторная попытка откладывается на интервал обновления луга.

## Жесты и прилёты

[EmoteInput](../Assets/Vysota/Scripts/Gameplay/Crew/Controls/EmoteInput.cs) читает действия карты Character. При открытом колесе поворот камеры и применение инструмента приостановлены, движение доступно. [EmoteDial](../Assets/Vysota/Scripts/Gameplay/Crew/UI/EmoteDial.cs) рисует сектора и пиктограммы одним мешем на HUD. [WorkerEmotes](../Assets/Vysota/Scripts/Gameplay/Crew/Visuals/WorkerEmotes.cs) применяет позу после шага на том же WorkerRig. Только танцы меняют ноги. Положения ладоней вычисляются существующим решением для двух суставов руки.

[CapyVisits](../Assets/Vysota/Scripts/Gameplay/Crew/CapyVisits.cs) выбирает поляну через Meadow.ClearGround. Визит не резервирует ячейки. [CapyCrew](../Assets/Vysota/Scripts/Gameplay/Crew/Visuals/CapyCrew.cs) переиспользует два круга, модели и ноты. FarmSound сводит местную музыку с общей по расстоянию. Во время тревоги музыка гостей стихает. Длительность жестов, танцев, полёта, отдыха и пауз задана в World.asset.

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

## Экранная навигация

[StationUI](../Assets/Vysota/Scripts/UI/StationUI.cs) объединяет обычные игровые окна и [стек меню](../Assets/Vysota/Scripts/UI/Menus/MenuNavigator.cs). Верхний экран определяет текущую страницу и получает ввод. Открытие игрового окна из паузы очищает стек. Рюкзак, гараж, карта и остальные игровые окна сохраняют собственные правила возврата. HUD, уведомления и виртуальный курсор остаются отдельными слоями.

Чтобы добавить раздел, зарегистрируйте префаб со своим `StationScreen` в `UIRoot`, задайте `InitialSelection` и привяжите его в `MenuScreen<TView>`. При `Push` родитель сохраняет выбранную кнопку и форму. `Pop` возвращает фокус без повторной подписки. `Replace` меняет текущий экран, `Reset` освобождает весь стек при смене сессии. До первого снимка мира отмена подключения и ошибка гостя освобождают транспорт и возвращают ту же сетевую форму. При разрыве в игре клиент возвращается в главное меню.

Главный экран, выбор режима, слоты и авторы наследуют [DeckView](../Assets/Vysota/Scripts/UI/Menus/DeckView.cs). Порядок ссылок `Cards` в префабе задаёт порядок снимков слева направо. При смене колоды `MenuTransition.Deal` разводит снимки веером. Options, Link, Room и подтверждение выхода открываются на обороте. Гость вводит адрес сразу после выбора «Подключиться», хозяин выбирает способ связи после слота.

[SlotsMenu](../Assets/Vysota/Scripts/UI/Menus/PlayMenu.cs) использует пары `Cards[i]` и `Delete[i]`. У занятого слота есть неподвижная кнопка в верхнем правом углу. `PolaroidButton` поворачивает снимок вокруг этой точки. Подтверждение использует `ResetView`, начальный выбор — «Отмена». После возврата даты и доступность кнопок перечитываются. Для удаления `FarmClient` проверяет отсутствие сессии, `FarmSave.TryDeleteSlot` проверяет метку времени и доступность файла. Файлы `.new` и `.bak` относятся к одному слоту. Копии `.pre-XX.bak` хранятся отдельно.

После успешной локальной записи [FarmClient](../Assets/Vysota/Scripts/Core/Bootstrap/FarmClient.Album.cs) снимает текущий мир. [Visuals](../Assets/Vysota/Scripts/Camera/Visuals.Album.cs) использует отдельную выключенную камеру и разовый запрос URP. Угол и минимальная дистанция заданы в `CameraConfig`. Кадр 768 × 432 учитывает дом, постройки, садки и возделанную землю. Во время съёмки скрыты подсказки размещения и руки. Центр снимка идёт на квадратную карточку, широкий кадр — в окна комнаты и удаления. Текстуры принадлежат `SlotsMenu` до закрытия колоды.

При автосохранении камера читает пиксели в том же кадре, а кодирование PNG выполняется в фоновом потоке. Выход из игры или в меню завершает запись синхронно. Счётчик запросов и проверка хеша сохранения в [FarmSave.Photo](../Assets/Vysota/Scripts/SaveSystem/FarmSave.Photo.cs) защищают от запоздавших результатов. Отсутствующий или повреждённый снимок можно воссоздать из сохранённой фермы. В меню для этого временно отрисовывается копия мира без подключения, шага симуляции и записи на диск. После съёмки восстанавливается фон меню. Для пустого или нечитаемого слота остаётся иллюстрация префаба.

В [Title](../Assets/Vysota/UI/Menus/Title.prefab) фотографии из UI/Photos показаны в квадратных областях RawImage. PolaroidButton двигает только изображение карточки. MenuTransition поворачивает его до положения ребром, затем показывает панель оборота с живыми элементами управления. На время перехода обе стороны отключают ввод. Числа для анимации задаются в GameConfig → Menu и не участвуют в сетевом хеше.

## Player text

Open **Window → Localization → Resource Tables** and select the collection for the feature. The [localization settings](../Assets/Vysota/Localization/LocalizationSettings.asset) select Russian (`ru`) as the project locale. Unity 6.7 Localization Runtime loads tables through direct references for synchronous command previews, startup and Edit Mode checks.

| Collection | Content |
| --- | --- |
| [Combat](../Assets/Vysota/Localization/Combat/Combat.asset) | Enemies, attacks and combat warnings |
| [Crew](../Assets/Vysota/Localization/Crew/Crew.asset) | Workers, interactions, benches, rescue, microphone and photos |
| [Farming](../Assets/Vysota/Localization/Farming/Farming.asset) | Fields, trees, water tanks, wells and mills |
| [Fishing](../Assets/Vysota/Localization/Fishing/Fishing.asset) | Fishing, companions, pens and hatchery |
| [HUD](../Assets/Vysota/Localization/HUD/HUD.asset) | HUD labels, input hints, units and currency |
| [Inventory](../Assets/Vysota/Localization/Inventory/Inventory.asset) | Items, pack and recipe screen labels |
| [Menus](../Assets/Vysota/Localization/Menus/Menus.asset) | Title, menus, settings, confirmations and connection screens |
| [Progression](../Assets/Vysota/Localization/Progression/Progression.asset) | Skills, ranks and ledger |
| [Railway](../Assets/Vysota/Localization/Railway/Railway.asset) | Trains, platforms and deliveries |
| [Sessions](../Assets/Vysota/Localization/Sessions/Sessions.asset) | Multiplayer, Steam, connections and saves |
| [Tuning](../Assets/Vysota/Localization/Tuning/Tuning.asset) | Vehicle parts, fitting names and customization |
| [Vehicles](../Assets/Vysota/Localization/Vehicles/Vehicles.asset) | Cars, garage, flight, tractor and stunts |
| [Workshop](../Assets/Vysota/Localization/Workshop/Workshop.asset) | Crafting, costs and workbenches |
| [World](../Assets/Vysota/Localization/World/World.asset) | Island, seasons, map and objectives |

- Give each message a stable key that is unique across all collections. Use [Loc.Get](../Assets/Vysota/Scripts/Configuration/Loc.cs) for a plain entry. For a template, enable **Smart**, use numbered arguments such as `{0:0.#}` and call `Loc.Format`. The table name is independent of the key prefix.
- Add a new collection under [Localization](../Assets/Vysota/Localization/) and drag its **Shared Data** asset into **Text Tables** on [GameConfig](../Assets/Vysota/Resources/GameConfig.asset). Adding keys to an existing collection requires no registration. When moving a key, update the table on any serialized `LocalizedString` that uses it.
- Select an entry in the **Display Name** field for vehicle fittings, tricks, recipes and the island. Gameplay IDs and the rules hash stay independent of the wording.
- For a static TMP label, add `LocalizeStringEvent`, select the entry and bind **On Update String** to the label's dynamic `text` setter in **Editor and Runtime** mode. Let presenters set captions that depend on the session or control scheme. Keep a single writer per label.
- To add a locale, add it in **Project Settings → Localization** and populate its column in each collection. The Interface group checks the locale tables, configuration references and prefab listeners. The game currently ships one locale. Session messages already stored as strings keep the text composed by the sender.

## Сборки

Папка механики наследует `Vysota.Simulation`. Для подпапок Controls, Visuals и UI добавляйте `.asmref` по образцу соседних механик. Они включают код в Vysota.Application, Vysota.World и Vysota.UI соответственно. Компоненты SceneryPart и все части FarmArt компилируются в Vysota.World. Библиотека предметов в Gameplay/Inventory/Items имеет собственный `.asmdef`.

| Сборка | Данные и ответственность |
| --- | --- |
| Vysota.Configuration | GameConfig в Resources ссылается на профили в Assets/Vysota/Configuration. ItemIcons хранит общие спрайты предметов в порядке Items.Icon. Параметры движения карточек задаёт MenuMotion. GameRules проверяет значения, копирует таблицы и рассчитывает SHA-256 по игровым полям в фиксированном порядке. Камера, громкость, текст и оформление локальны. |
| Vysota.Inventory | Независимая от Unity библиотека предметов и операций над ячейками. Каталог Items, ItemStack, IInventoryView и IInventory. |
| Vysota.Network.Contracts | Атрибуты, разрешённые режимы работника и ReplicaNode. Общие объявления позволяют симуляции обходиться без зависимости от транспорта. |
| Vysota.Simulation | WorldState хранит ферму. Farm.Tick делит время на шаги и вызывает выращивание, экономику, транспорт и бой. FarmCommands.Evaluate возвращает доступность команды и текст подсказки. Apply повторно проверяет команду перед расходом предметов исполнителя и денег бригады. |
| Vysota.Serialization | Wire и таблицы полей задают двоичное представление. Числовые ключи установленных полей, действий и предметов сохраняются. |
| Vysota.Persistence | FarmSave проверяет версию и контрольную сумму файла, а при записи атомарно заменяет существующее сохранение. |
| Vysota.Network | Session и RpcBus обрабатывают адресацию, команды и вход через TCP или Steam. WorldReplication хранит номер ревизии для каждого гостя. EntityDelta один раз за сетевой тик собирает изменения полей и состав коллекций. PosePacket отделяет управление позой своего работника от авторитетных событий. |
| Vysota.Input | GameInput переключает карты Character, UI и Vehicle из Assets/Vysota/Input/InputSystem_Actions.inputactions по состоянию местного работника и открытому экрану. Клавиатура с мышью и геймпад вызывают общие действия. EventSystem использует тот же экземпляр действий. Правый стик управляет обзором в игре и виртуальной мышью в меню. |
| Vysota.World | FarmLevel вызывает компоненты окружения, FarmArt отображает работников, предметы и события. RailTrajectory принадлежит симуляции, RailMotion сглаживает клиентские снимки. [HandRig](../Assets/Vysota/Scripts/Characters/Hands/HandRig.cs) берёт позу кисти и поправку камеры из одного клипа. [Visuals.Eye](../Assets/Vysota/Scripts/Camera/Visuals.cs) применяет её перед проверкой прицела. Visuals рисует мир в текстуру высотой 360 строк. |
| Vysota.UI | UIRoot содержит отдельную камеру, поверхность вывода мира и ссылки на префабы. Меню и HUD редактируются в Assets/Vysota/UI, префабы механик лежат в Assets/Vysota/UI/Gameplay. Типизированные View хранят ссылки на uGUI/TMP, Presenter привязывает команды и отображает результат. |
| Vysota.Application | FarmClient связывает ввод, сессию и визуализацию. Контроллеры расположены в Controls соответствующих механик. |
| Vysota.Tests | Проверки игрового состояния, сохранения и загрузки, сети и ресурсов выполняются в редакторе. Точка входа — [NetworkChecks](../Assets/Vysota/Scripts/Tests/Network/NetworkChecks.cs). |
| Vysota.Editor | Импорт аудио и сборка Windows. Перед сборкой запускается InterfaceChecks из Vysota.Tests. |

## Грядки, постройки, рыбоводство и станция

### Внешний вид трактора и налёты

[VehicleTuning](../Assets/Vysota/Scripts/Gameplay/Tuning/VehicleTuning.cs) определяет транспорт по номеру. Для трактора есть отдельная коллекция `FarmWorks.Livery`. Цены берутся из [Fittings.asset](../Assets/Vysota/Configuration/Fittings.asset), как для автомобиля. [TractorRig.Style](../Assets/Vysota/Scripts/Gameplay/Tractor/Visuals/TractorRig.Style.cs) перестраивает корпус и при необходимости колёса на месте, сохраняя рулевое управление, коллайдер, водителя и навеску. В витрине и на ферме используется один код.

Когда доступных целей не видно, [FarmRaid](../Assets/Vysota/Scripts/Gameplay/Combat/FarmRaid.cs) выбирает незанятую грядку. При контакте идёт отсчёт. Появление игрока может прервать атаку на грядку или склад. После кражи машина возвращается к вагону. Если игрок остановил её до посадки, добыча возвращается на склад либо в кассу. Границы видимости, скорость, задержка и предел кражи заданы в [Combat.asset](../Assets/Vysota/Configuration/Combat.asset). [FarmArt](../Assets/Vysota/Scripts/Gameplay/Combat/Visuals/FarmArt.Raiders.cs) крепит выживших к движущемуся составу без боевых коллайдеров.

Выход саженцев настраивает `FelledSaplings` в [Cultivation.asset](../Assets/Vysota/Configuration/Cultivation.asset). Саженцы используют обычный расчёт рыночной цены.

### Производство

У общей фермы три дополнительных части состояния. Все они входят в снимок хозяина и в файл слота. Баланс задан в разделе Harvest профиля [Economy.asset](../Assets/Vysota/Configuration/Economy.asset). После загрузки его читает GameRules.Current.Harvest.

| Где менять | Ответственность |
| --- | --- |
| [Construction](../Assets/Vysota/Scripts/Gameplay/Construction) | WorldState.Works хранит постройки, права на технику, груз и луг. IslandPlan сопоставляет предметы с постройками и проверяет место. Construction проверяет видимость, ревизию, расстояние, занятую площадь и предмет в руке. Обычные устройства остаются в Sites, загоны в Nursery.Pens. |
| [Fields](../Assets/Vysota/Scripts/Gameplay/Fields) | Fieldwork проверяет проход навески по клеткам между шагами симуляции. Machinery управляет покупкой, установкой в гараже и расходными материалами. За выгрузку отвечает Hauling. Milling списывает сырьё из доступного запаса и завершает партии при наличии места. |
| [Hatchery](../Assets/Vysota/Scripts/Gameplay/Hatchery) | WorldState.Fishery хранит партии, рост и перегон. Рыбы, оставленные дома, переходят в Nursery. |
| [Economy](../Assets/Vysota/Scripts/Gameplay/Economy) | WorldState.Trade содержит склад и рынок с постоянными номерами ItemId. Market.Quote даёт сумму за партию, Market.MaxLot учитывает доступные операции. |
| [Railway](../Assets/Vysota/Scripts/Gameplay/Railway) | Freight отвечает за загрузку, оплату, стоянку, рейс и улучшение платформы. Состояние прибывающего и отправленного составов хранится раздельно. |

Ввод B с прежним именем Control.Planner открывает [WorkshopPresenter](../Assets/Vysota/Scripts/Gameplay/Workshop/UI/WorkshopPresenter.cs). F открывает OfficePresenter с учётом ближайшего объекта. Окно мастерской строит страницы из Production.asset. Кнопка детали ведёт к рецепту, «Показать станок» использует обычную маршрутную метку, а «Взять в руки» вызывает SelectCell. Предварительный вид идёт из камеры игрока через WorksController.Placement, IslandPlan.Snap и FarmCommands.Evaluate. Результат подтверждает только хост. Клиент не приостанавливает ход мира из-за размещения.

Команда Blueprint при успешной установке списывает один предмет, очищает растительность и выдаёт новый NextId. Rebuild позволяет только забрать свободную постройку с проверкой вместимости. PlanTarget читает владельца из обычных коллекций мира. Повторная установка выдаёт новый ID. При упаковке поливалки игрок видит предупреждение о сливе воды. Заполненный склад, действующая партия рыб, нужные жителям места и работающая мельница блокируют соответствующее действие.

Мотыга добавляет одну SiteKind.Tilled. Посев превращает её в Plot, а уборка возвращает Tilled с тем же ID. Удержание вторичной кнопки с мотыгой убирает клетку и при наличии посева возвращает семя. И ручной полив, и поливалка, и трактор работают с одними и теми же Site. Старые номера BuildingKind.Field, BuildingKind.Pipe и вызов Flood зарезервированы для совместимости.

FarmWorks.Equipment хранит покупки бригады, а Kits — прежние улучшения и цистерну. Купить оборудование, сменить навеску и снять её можно у стартовой площадки или ворот построенного гаража. Команда OperateMachine проверяет положение игрока и трактора при установке. Покупка не устанавливает предмет автоматически. Контекстная команда T использует ту же проверку владения сеялкой.

[Fieldwork.Furrow](../Assets/Vysota/Scripts/Gameplay/Fields/Fieldwork.Plough.cs) задаёт ось и поперечную привязку для руления, меток и пересечений задней навески с сеткой. Плуг обрабатывает пройденные центры свободных клеток при движении вперёд. Используются те же `Farm.CanPlace`, `FreeBeds` и `Till`, что и для мотыги. Исключается только сам трактор. `FarmArt.Beds` объединяет вид соседних борозд по маске смежности. Для каждой клетки сохраняются отдельный объект `Site` и коллайдер.

[OfficePresenter](../Assets/Vysota/Scripts/Gameplay/Construction/UI/OfficePresenter.Machinery.cs) переключает панели `Desk` и `Bay` на одном экране. Для вкладок «Техника» и «Улучшения» используется одна комната `TuningRoom`. В ней `WorksView.Showroom` показывает копии `TractorRig` и моделей оборудования без коллайдеров. Примерка, сравнение, анимация сцепки и поворот локальны. Смена выбора не вызывает RPC. Выход в другие вкладки и закрытие освобождают камеру, меши и RenderTexture.

Machinery.Door учитывает поворот гаража. Зона перед воротами резервируется при установке, очищается от растительности и остаётся проезжей. Перед списанием за доставку проверяется отсутствие людей и транспорта. Machinery.NearestGarage выбирает ближайший выезд и для маршрута, и для обслуживания. Если гараж убрали, FarmStrip пересчитывает направление.

## Предметы и рюкзаки

Единственный источник количества и раскладки личного инвентаря — `Worker.Pack`. Действия Belt1…Belt9 связывают основной и цифровой ряды. На земле они выбирают слот, в рюкзаке PackPresenter обменивает ячейку под указателем с выбранным номером. Для чтения принимай `IInventoryView`. Индексатор с `ItemId` считает все единицы вида, с `int` возвращает одну ячейку. `Find(ItemId.None)` находит свободную ячейку. У инструмента один экземпляр, его уровень хранится в `ItemStack` и переезжает вместе с ним.

В инвентаре 36 ячеек. Индексы от 0 до 8 соответствуют нижнему ряду и клавишам 1–9. Остальные три ряда занимают индексы с 9 по 35. Номер активной ячейки хранится в `ActiveSlot`. Вещь в руке всегда определяется через `Held`, в том числе после обмена или расхода последнего предмета.

`SelectSlot` меняет только выбор. `EquipSlot` обменивает две ожидаемые стопки и выбирает целевую ячейку панели одной командой. При действии хост проверяет предмет в руке отправителя. Передавай `TryUseHeld` ожидаемый `ItemId` и признак применения. При посадке, установке и подкормке он списывает одну единицу именно из руки. Для нового действия добавь соответствие в `PackInventory.ToolFor`, проверку в симуляции и при необходимости позу в `HandRig`.

[WorkerCarry](../Assets/Vysota/Scripts/Characters/Workers/WorkerCarry.cs) показывает выбранный предмет у других игроков. Локальная привязка к Grip.R учитывает поворот костей, позу правой руки и точку хвата. Инструменты используют общие меши HandRig с материалом HandTool. Объёмные модели урожая, улова и материалов создаются один раз для каждого вида в FarmArt. Добавляя предмет, проверь его в `-reviewGrip` со стороны гостя.

Для изменения принимай `IInventory`. У `TryAdd` и `TryRemove` количество должно быть положительным. `CanExchange` проверяет расходы и результат на копии сетки. `TryExchange` применяет их целиком, в том числе если место для результата освободилось при списании. Проверку грузоподъёмности и продажу излишков выполняет симуляция. Для добычи вызывай `PackEconomy.Receive` с тем же набором предметов в предварительном и фактическом проходах. Возврат станка и изготовление предметов требуют свободного места без продажи.

Сервер выбирает рюкзак по отправителю команды. Для переноса `PackInventory.StackMove` передаёт две ожидаемые стопки. Хост сверяет их с текущими ячейками. Изменения в других ячейках не мешают переносу. Деньги, развитие бригады, уровень сети поливалок и состояние питомника остаются в мире.

## Новый предмет и рецепт

1. В [ItemId.cs](../Assets/Vysota/Scripts/Gameplay/Inventory/Items/ItemId.cs) добавь свободный числовой идентификатор. В [Items.cs](../Assets/Vysota/Scripts/Gameplay/Inventory/Items/Items.cs) добавь запись с названием, индексом значка в Station, размером стопки и весом. Для инструмента укажи `limit: 1, tool: true`. Для нового груза задай цену и резерв в `PackEconomy`. Новых полей в `WorldState` и `Wire` для обычного предмета не требуется.
2. В [Production.asset](../Assets/Vysota/Configuration/Production.asset) добавь следующий ID рецепта, номер станка, подпись, ингредиенты `Ingredients`, результат `Output` и количество `Quantity`. У каждого ингредиента свой `ItemId` и положительное количество. Для обычного изготовления используй `Product = 0`. Код 7 оставлен для улучшения сети. Стоимость и списание используют одну таблицу. Хеш GameRules учитывает игровые поля каталога и рецептов.
3. Начальное снаряжение задаёт `PackInventory.Starter`. При повторном подключении игрок получает свой рюкзак из мира хозяина.

## Сезонные частицы

[Visuals.Seasons](../Assets/Vysota/Scripts/Gameplay/Seasons/Visuals/Seasons.cs) берёт доли сезонов из календаря фермы. В каждом кадре клиент прибавляет к пройденному пути произведение текущей скорости и длительности шага. В [SeasonAir](../Assets/Vysota/Art/Shaders/SeasonAir.shader) компоненты `_SeasonWind` задают локальное время, порыв ветра, путь по вертикали и коэффициент прозрачности. Новые снимки мира влияют на скорость последующих шагов. Одиночная пауза останавливает часы и падение частиц.

## Автобус № 17

[BusTrip](../Assets/Vysota/Scripts/Gameplay/Bus/BusTrip.cs) задаёт траекторию автобуса, положение пассажиров и время открытия дверей. Первый рейс начинается при создании фермы в одиночной или сетевой игре. Хост обновляет рейс в подшагах Farm.Tick. [BusPier](../Assets/Vysota/Scripts/Gameplay/Bus/BusPier.cs) задаёт место высадки и вывоза на западной кромке. Дверь обращена к ферме. Настил, опоры, фонари, указатели и коллайдеры строит `WorksView.Pier`. `IslandPlots.IslandAt` учитывает настил при ходьбе. Сельскохозяйственные постройки и грядки оставляют свободный подход. Настройки BusArrival, BusPickup и BusDeparture находятся в [Transport.asset](../Assets/Vysota/Configuration/Transport.asset) и входят в хеш правил. Пассажир занимает место через Access.Bus. Во время поездки BusRide обрабатывает обзор, а после высадки InteractionController возвращает обычное управление.

BusMotion сглаживает время между снимками и на время рейса скрывает дальнюю модель из рассветной сцены. В [Visuals](../Assets/Vysota/Scripts/Gameplay/Bus/Visuals) BusCabin строит кузов и салон, а FarmArt управляет дверью, ступенями и парой военных. [BusRotors](../Assets/Vysota/Scripts/Gameplay/Bus/Visuals/BusRotors.cs) переставляет четыре поворотных двигателя между рейсовой и дальней моделями. Наклон, обороты и звук привязаны к фазе полёта. При повторном рейсе используются те же модели. Камера и видимые другим игрокам пассажиры следуют одним часам BusMotion.

## Износ травы, сигнал и скамьи

[Trails](../Assets/Vysota/Scripts/Gameplay/Forestry/Trails.cs) проводит полосу от предыдущей до текущей точки контакта. Счётчики растут при повторных пересечениях. Остановка, пассажир, перелёт и разрыв более шести метров не увеличивают износ. Порог и период восстановления заданы в Economy. `WorksView.Trails` объединяет следы соседних клеток и строит контуры трёх оттенков только на затронутых участках. При смене сезона меняется палитра. Обработка земли и строительство очищают следы через `Meadow.Clear`.

[CarHorn](../Assets/Vysota/Scripts/Gameplay/Flight/CarHorn.cs) опирается на маршрут диких рыб и серверную команду водителя. Радиус, пауза между сигналами и время восстановления заданы в Transport. `BenchSeats.BenchTick` учитывает шанс один к четырём из Workers при контакте с занятым соседним местом. Итог передаётся через существующую смену режима игрока.

## Пухосос

[TrainIncursions](../Assets/Vysota/Scripts/Gameplay/Railway/Infiltration.cs) выбирает главную машину по блоку оплаченных заказов. После первых трёх встреч нечётный блок приносит Пухососа, чётный — левиафана. Пассажир Пухосос занимает код 6 в четырёхбитном билете, с грузом 14.

[VacuumCombat](../Assets/Vysota/Scripts/Gameplay/Combat/VacuumCombat.cs) использует общий цикл боя. У всасывания и циклона настройки Early и Late из Combat.asset, у обратной тяги отдельная запись VacuumBlast. Во время атаки здоровье остаётся на единицу выше границы фазы. Удар при восстановлении может довести его до границы. За один удар пропустить целую фазу нельзя.

[VacuumRig](../Assets/Vysota/Scripts/Gameplay/Combat/Visuals/VacuumRig.cs) строит предупреждения по тем же углам и времени, что и симуляция. Направление струй, ширина секторов и радиус фронта доступны через VacuumCombat. Модель, частицы и подсказки уничтожаются или скрываются при уходе. [Проверки боя](../Assets/Vysota/Scripts/Tests/Gameplay/HarvestChecks.Vacuum.cs) входят в группу Vacuum.

## Сохранение и вход

У всех участников действуют правила текущей сборки. Файл содержит состояние игры. При первом подключении гость сообщает версию приложения и хеши правил, сетевой схемы и расстановки усадьбы. Хозяин отправляет объяснение несовместимости до добавления нового работника. После успешной проверки гость получает Welcome и полный снимок.

Границы единственной игровой площадки и полёта заданы в [Islands.asset](../Assets/Vysota/Configuration/Islands.asset). Радиус основного острова составляет 64 м. Схема хеша правил имеет номер 7. Поля Islands и BaseIsland зарезервированы в Wire, их значение должно быть нулевым. Команда BuyIsland отклоняется без списания денег.

Формат файла `0x56595319`, протокол `0x5619`. Активные рюкзаки входят в снимок вместе с работниками. Идентификаторы профилей и список рюкзаков отсутствующих игроков сериализуются только в файле фермы. На выходе Farm.Leave переносит рюкзак в этот список, Farm.Join при входе забирает его обратно. Хозяин сохраняет своё место при смене транспорта. Steam использует идентификатор отправителя. В TCP применяется GUID из PlayerPrefs клиента. Это идентификатор для игры с доверенными участниками, он не подтверждает личность.

[FarmSave](../Assets/Vysota/Scripts/SaveSystem/FarmSave.cs) читает форматы 19, 18, 17, 16, 15, 14, 13, 12, 11, 10, 0F и 0E. Слот 1 использует `Application.persistentDataPath/sovhoz.vys`. Слоты 2 и 3 используют `sovhoz-2.vys` и `sovhoz-3.vys`. FarmClient.OpenSlot связывает файл с сессией хозяина. При неизвестной версии, повреждении контрольной суммы SHA-256 или наличии купленных островов загрузка завершается ошибкой. Чтение не изменяет файл. При первом обновлении формата создаётся исходная копия с суффиксом `.pre-XX.bak`. После записи через временный файл предыдущая версия остаётся в `.bak`.

[HomesteadMigration](../Assets/Vysota/Scripts/Gameplay/Construction/HomesteadMigration.cs) выполняется один раз при чтении формата до 13. Сохраняет посев каждой старой секции на одной из четырёх клеток, подготавливает оставшиеся клетки, заменяет бочки полными поливалками, учитывает старые машины, груз и улучшения, добавляет мотыгу в рюкзаки при наличии места. Старым фермам досаживает внешнюю рощу и создаёт луг. В файлах с 13 по 17 луг и покупки техники читаются как есть. Плуг в файлах версии 0.9.0 ещё не куплен.

## Проверки

Сценарии полей, разведения, рынка и двух смен находятся в [HarvestChecks](../Assets/Vysota/Scripts/Tests/Gameplay/HarvestChecks.cs). Совместный прогон вынесен в [NetworkChecks.Harvest](../Assets/Vysota/Scripts/Tests/Network/NetworkChecks.Harvest.cs).

Группы зарегистрированы в [NetworkChecks.cs](../Assets/Vysota/Scripts/Tests/Network/NetworkChecks.cs). Сценарии подключения и перезапуска лежат в [NetworkChecks.Session.cs](../Assets/Vysota/Scripts/Tests/Network/NetworkChecks.Session.cs), движения и восстановления позы в [NetworkChecks.Motion.cs](../Assets/Vysota/Scripts/Tests/Network/NetworkChecks.Motion.cs). [FarmChecks.cs](../Assets/Vysota/Scripts/Tests/Gameplay/FarmChecks.cs) запускает проверки из файлов FarmChecks.Field, Combat, Pack, Vehicles, Fishing и Trains.

NetworkChecks запускает проверки симуляции, чистоты команд, правил, интерфейса, совместимости и TCP. Для проверки фермы HarvestTCP открывает четыре сессии. В отдельных сценариях двух смен участвуют один, два или четыре работника. InterfaceChecks дополнительно вызывается перед обеими сборками. Временный файл, переданный в FarmSave.Load/Save, позволяет проверить запись и загрузку без обращения к слоту игрока.
