# Everlasting Sprint / Бесконечный спринт

Рабочее название (папки, код): ToDoRun.

Бесконечный раннер с одной кнопкой: задачи, дофамин и потолок, который закрывает окно возможностей.
Спецификация: [spec/SPEC.md](spec/SPEC.md).

## Сборка

Нужно: Unity **6000.7.1f1** с модулями Windows, Android (с SDK/NDK/OpenJDK) и Web; Python 3 (без библиотек).

```
build.cmd                         — все платформы
build.cmd -Targets Windows        — только Windows
build.cmd -Targets Android,WebGL
build.cmd -Targets AAB            — подписанный .aab для Google Play
build.cmd -SkipAssets             — не перегенерировать графику и звук
```

`build.cmd` — обёртка над `build.ps1`, она обходит запрет на запуск PowerShell-скриптов.

Результаты:

| Платформа | Файл | Как запустить |
|---|---|---|
| Windows | `Builds/Windows/EverlastingSprint.exe` | двойной клик |
| Android | `Builds/Android/EverlastingSprint.apk` | скопировать на телефон и установить (разрешить установку из неизвестных источников) |
| WebGL | `Builds/WebGL/` | `serve-webgl.cmd`, затем http://localhost:8000. С `file://` браузер Unity WebGL не запустит. Для публикации залить папку на любой статический хостинг (itch.io, GitHub Pages и т. п.) |

Логи сборки: `Builds/logs/`.

### Ограничения

- **iOS** собирается только на Mac с Xcode: открыть проект в Unity на Mac, File → Build Settings → iOS.
- **Android** подписан отладочным ключом, его можно ставить на телефон. Для Google Play: один раз `make-keystore.cmd` (ключ создаётся в `%USERPROFILE%\keys`, вне репозитория), затем `build.cmd -Targets AAB -SkipAssets`. Перед каждой новой загрузкой увеличивайте `AndroidVersionCode` в `Assets/Editor/ProjectSetup.cs`.
- **Тайский перевод** сделан не носителем, перед релизом его стоит показать носителю языка.

## Структура

```
spec/SPEC.md                       спецификация
build.ps1 / build.cmd              сборка
serve-webgl.ps1 / .cmd             локальный сервер для WebGL
tools/gen_art.py                   генератор пиксель-арта (персонажи, блоки, UI, иконка)
ToDoRun/Assets/WebGLTemplates/     страница WebGL-версии (загрузка, значок вкладки)
tools/gen_audio.py                 генератор 8-битного звука и музыки
tools/shot.ps1                     скриншот окна (для отладки)
ToDoRun/                           Unity-проект
  Assets/Scripts/
    Balance.cs                     все числа баланса (GameBalance)
    JumpMath.cs                    формулы прыжка, способности, потолка, дофамина
    RunSim.cs                      симуляция забега
    Generator.cs                   генератор трассы
    Obstacle.cs                    задачи: обычная, висящая, выдвижная, растущая
    World.cs                       отрисовка мира, частицы
    UI.cs                          все экраны
    Game.cs                        точка входа и состояния
    Services.cs                    звук, вибрация, задел под рекламу
    Save.cs, Loc.cs, Lines.cs, Skins.cs, Art.cs
    DebugBot.cs                    бот для проверки баланса
  Assets/Editor/                   правила импорта, настройка проекта, сборка
  Assets/Resources/
    GameBalance.asset              баланс, правится в инспекторе Unity
    Art/  Audio/  Fonts/           графика, звук, шрифт (GNU Unifont, OFL)
    Loc/{ru,en,th}.txt             тексты интерфейса
    Lines/{ru,en,th}.txt           ироничные реплики
    skins.txt                      каталог скинов
```

Сцена пустая: игра целиком строится кодом при старте.

## Как менять

- **Баланс.** Откройте `ToDoRun` в Unity и выберите `Assets/Resources/GameBalance.asset`. Правьте поля в инспекторе и пересоберите. Таблицы скорости и уровней потолка пересчитываются из физики сами.
- **Реплики.** Файл `Assets/Resources/Lines/ru.txt`: строка `[ключ_события]`, ниже — по реплике на строку. Пустая секция или её отсутствие означает, что для события ничего не показывается. Ключи и шансы показа описаны в спеке, раздел 11.
- **Тексты интерфейса.** `Assets/Resources/Loc/*.txt`, строки вида `ключ = значение`.
- **Новый скин:**
  1. добавьте строку `id | цена` в `skins.txt`;
  2. положите 8 PNG 16×16 в `Assets/Resources/Art/` с именами `char_{id}_run0..run3`, `_jump`, `_fall`, `_stumble`, `_dead`;
  3. добавьте `skin_{id}_name` и `skin_{id}_desc` в файлы локализации.
- **Графика и звук.** Их можно заменить своими файлами с теми же именами. Учтите, что `build.cmd` без `-SkipAssets` перегенерирует их скриптами и перезапишет. Если рисуете своё, собирайте с `-SkipAssets` или удалите соответствующую часть из `tools/gen_*.py`.

## Бот для проверки баланса

```
Builds\Windows\EverlastingSprint.exe -batchmode -nographics -autoplay -botskill 0.06 -simspeed 40 -runs 25 -logFile bot.log
```

| Ключ | Что делает |
|---|---|
| `-autoplay` | бот играет сам |
| `-botskill` | разброс момента прыжка в секундах |
| `-botspam` | всегда жать второй тап: `quick`, `apex` или `late` |
| `-set` | подменить числа баланса без пересборки: `-set airJumpMul=0.75,finishTime=420` |
| `-botraise` | бот поднимает потолок, когда может |
| `-wallet N` | стартовый кошелёк |
| `-simspeed` | ускорение симуляции |
| `-runs` | сколько забегов сыграть, итог пишется строкой `[BOT] SUMMARY` |

Бот пишет в отдельное сохранение и настоящее не трогает.
