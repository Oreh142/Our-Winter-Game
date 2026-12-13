# Материалы и авторство

Совхоз «Высота» сделан для частных игровых сессий. Визуальная отправная точка — [трейлер METRONOMICON от PULSART](https://youtu.be/KAwSoT81qd8). В игре использованы собственные локации, персонажи и музыка. Видео, иллюстрации и его звуковая дорожка в дистрибутив не входят.

## Сцена

В `Assets/Scripts/Level` находятся процедурные модели острова, деревни, избы, колодца, поездов, мельницы, воздушных шаров, проводов и деревьев. Их раскраску и фактуру задают CountryMesh, FarmLevel и шейдер Country. Strata рисует закат, облака и звёзды. Фильтр Print накладывает упорядоченный дизеринг и округляет оттенки до пяти бит на канал. Мир рисуется в 360 строк с точечным масштабированием, интерфейс — в разрешении экрана.

## Звук

«Позывные облаков» — оригинальная композиция длительностью 144 секунды. Отдельные фоновые петли сопровождают день, ночь и бой. Фортепианные тембры, синтезированные эффекты и шумы создаются скриптами в `Tools/Audio`. Готовые файлы расположены в `Assets/Resources/Audio`. Повторная генерация не требуется. Исходные инструменты используют Python, NumPy, SciPy и SoundFile.

## Компоненты

| Компонент | Назначение | Условия |
| --- | --- | --- |
| [Russo One](https://github.com/google/fonts/tree/main/ofl/russoone) | Заголовки | SIL OFL, Vendor/russoone.OFL.txt |
| [PT Mono](https://github.com/google/fonts/tree/main/ofl/ptmono) | Печатный текст | SIL OFL, Vendor/ptmono.OFL.txt |
| [VContainer 1.19.0](https://github.com/hadashiA/VContainer/tree/1.19.0) | Внедрение зависимостей | MIT, Vendor/VContainer.LICENSE |
| [LitMotion 2.0.2](https://github.com/AnnulusGames/LitMotion/tree/v2.0.2) | Анимация интерфейса | MIT, Vendor/LitMotion.LICENSE |
| [Steamworks.NET 2025.165.0](https://github.com/rlabrecque/Steamworks.NET/tree/2025.165.0) | Обёртка Steamworks | MIT, Vendor/Steamworks.LICENSE |

На нативную библиотеку Steam API распространяются отдельные условия Valve. Для редактора и среды исполнения действуют условия Unity и лицензии пакетов. Проект не загружался в магазины или публичные репозитории.
