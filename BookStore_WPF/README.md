# BookStore — итоговый проект СТП с WPF

**Windows-приложение на C# / .NET 10 WPF, EF Core, PostgreSQL и Liquibase.**

По сравнению с предыдущей консольной версией заменён только интерфейс: удалён `BookStore.Console`, добавлен `BookStore.Desktop`. Доменная модель, сервисы, репозитории, SQL и многопоточный импорт сохранены.

## Возможности

- **Вкладка «Каталог книг»**: поиск по названию/автору, фильтр диапазона цены, постраничный просмотр, аннотация и отдельное окно чтения первых трёх страниц, экспорт отфильтрованного каталога в JSON/CSV/TXT (экспорт также ограничен первыми тремя страницами) и оформление заказа.
- **Вкладка «Управление»**: создание и редактирование названия, автора, цены, аннотации и остатка книги; добавление авторов, выполнение/отмена резервов, просмотр последних заказов и повторный импорт TXT.
- **Резервирование**: на заказ можно выбрать количество экземпляров. Оформление атомарно резервирует доступный остаток; отмена возвращает его, выполнение списывает со склада. Новые и существующие книги начинают с остатка 10.
- **Автоматический импорт при запуске**: несколько файлов читаются параллельно через `Parallel.ForEachAsync`; EF Core сохраняет книги в PostgreSQL последовательными операциями, не разделяя один DbContext между потоками. Повторно импортированные имена файлов пропускаются.
- **Тесты**: 11 проверок доменных правил, TXT-парсера, пяти встроенных книг, лимита чтения и резервирования, без зависимости от PostgreSQL.

**Внимание: WPF работает только на Windows.** Не запускайте UI командой `dotnet run` из Ubuntu/WSL. PostgreSQL можно держать в Docker Desktop или в другой ОС при доступном TCP-подключении.

## Что установить

1. Windows 10/11, **.NET 10 SDK** на Windows (в PowerShell проверьте `dotnet --version`: версия 10.x). Для работы с проектом удобно использовать Visual Studio с workload **.NET desktop development**, либо Rider.
2. Docker Desktop (рекомендуется) с работающим Docker Engine, либо установленный PostgreSQL 17+ и Liquibase/psql для применения SQL.
3. Интернет для первого восстановления NuGet-пакетов и Docker-образов.

## Быстрый запуск — PowerShell в Windows

Откройте PowerShell **в корне распакованной папки `BookStore_WPF`**, где лежат `BookStore.slnx` и `docker-compose.yml`.

```powershell
# 1. Старт PostgreSQL в Docker Desktop. Используется локальный порт 55432.
docker compose up -d db

# 2. Создание таблиц authors, books, orders через Liquibase
docker compose --profile migrate run --rm liquibase

# 3. Сборка всех проектов (включая WPF)
dotnet restore .\BookStore.slnx
dotnet build .\BookStore.slnx

# 4. Открыть графическое окно
dotnet run --project .\src\BookStore.Desktop
```

При первом запуске импортируются TXT-книги из `books/`, включая пять классических произведений из общественного достояния. Появится окно с двумя вкладками. При повторном запуске программа пропустит уже импортированные файлы и книги с повторяющимися названиями у того же автора. Данные между запусками сохраняются в Docker volume.

**Открыть через Visual Studio:** откройте `BookStore.slnx`, установите `BookStore.Desktop` стартовым проектом и нажмите F5. БД и миграции из первых двух команд всё равно должны быть подготовлены.

### Если PostgreSQL уже установлен без Docker

Создайте базу `bookstore`, примените SQL **однократно** через `psql`:

```powershell
psql -h localhost -p 5433 -U YOUR_USER -d bookstore -f .\database\changelog.sql
$env:ConnectionStrings__BookStore = 'Host=localhost;Port=5433;Database=bookstore;Username=YOUR_USER;Password=YOUR_PASSWORD'
dotnet run --project .\src\BookStore.Desktop
```

Чистый SQL в файле Liquibase — допустим, комментарии вида `--changeset` игнорируются psql. Однако **нельзя затем применять Liquibase к тем же уже созданным вручную таблицам** без предварительного согласования changelog, иначе изменения будут считаться неприменёнными. Выберите один способ инициализации: Liquibase или ручное выполнение SQL.

### Конфигурация

`src/BookStore.Desktop/appsettings.json` содержит настройки для локальной разработки: PostgreSQL `localhost:55432`, пользователь `bookstore`, пароль `bookstore_dev`. Это **только учебный пароль**, не используйте его в продакшене.

Параметры также можно переопределить через переменные окружения Windows PowerShell:

```powershell
$env:ConnectionStrings__BookStore = 'Host=localhost;Port=55432;Database=bookstore;Username=bookstore;Password=bookstore_dev'
$env:Import__Directory = 'C:\Data\BookStoreBooks'
$env:Import__MaxParallelism = '4'
$env:Import__OnStartup = 'true'
```

Если `Import__Directory` не указан, файлы `books/*.txt` из проекта копируются в `bin/.../books` и читаются оттуда. Чтобы добавлять файлы без повторной сборки, лучше указать абсолютный путь к каталогу импорта в переменной окружения. До 16 файлов обрабатываются параллельно (настраивается `Import__MaxParallelism`, по умолчанию 4).

## Формат TXT для импорта

```text
Title: Лунный город
Author: Мария Соколова
Price: 490.00
---
Начинается первая глава книги...
```

TXT должен быть UTF-8; `Title`, `Author`, `Price`, `---` обязательны. Строка `Annotation: ...` необязательна: если её нет, аннотацией становится первый абзац текста (до 500 символов). Разделяйте страницы отдельной строкой `=== PAGE ===` или символом form feed (`\f`). Если маркера нет, текст считается одной страницей. В одном файле текст не должен превышать 1 000 000 символов и размер файла — 512 КБ. Имя файла используется как `source_file` для пропуска дубликатов. Это означает, что **изменённый файл с уже импортированным именем не обновляется автоматически**.

После обновления проекта примените changesets Liquibase `bookstore:005-add-book-annotations`, `bookstore:006-unique-book-title-per-author` и `bookstore:007-book-stock-and-order-reservations` к существующей базе до запуска приложения.

## Архитектура

```text
BookStore.slnx
src/
  BookStore.Domain/            Book, Author, Order; интерфейсы репозиториев
  BookStore.Application/       BookService, AuthorService, OrderService, BookImportService, парсер
  BookStore.Infrastructure/    EF Core DbContext и PostgreSQL-репозитории
  BookStore.Desktop/           App.xaml(.cs) — DI; MainWindow.xaml(.cs) — WPF UI
database/changelog.sql        схема БД под управлением Liquibase
books/                        демонстрационные TXT
.github/workflows/ci.yml       Windows-сборка WPF, Linux-тесты доменной логики
tests/BookStore.SmokeTests/    11 smoke-проверок
```

Зависимости: `Desktop → Application → Domain` и `Desktop → Infrastructure → Domain`. Сервисы зависят от интерфейсов репозиториев. WPF не содержит SQL и не обращается к `DbContext` напрямую. Для каждой операции интерфейса создаётся собственный scope DI и новый `DbContext`. Важное ограничение WPF: UI-элементы нужно обновлять из UI-потока. После `await` обработчики событий возвращаются в контекст интерфейса.

**Миграции выполняет Liquibase**, EF Core используется как ORM для чтения/записи данных. EF Migrations не используются.

## Тесты

В PowerShell:

```powershell
dotnet run --project .\tests\BookStore.SmokeTests
```
