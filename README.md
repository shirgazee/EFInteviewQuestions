# EF Core Interview Questions

Демо-проект для разбора популярных вопросов про Entity Framework Core на собеседованиях.

ASP.NET Core API + EF Core + PostgreSQL + Dapper.

## Вопросы

### 1. Code First, Database First и Model First — в чём разница?

Три подхода к проектированию модели данных:

- **Code First** — модели описываются в C#-классах, база генерируется через миграции. Наиболее популярный подход в EF Core.
- **Database First** — база уже существует, модели генерируются по ней через scaffolding (`Scaffold-DbContext`). Подходит для legacy-систем.
- **Model First** — визуальный дизайнер EDMX, доступен только в EF 6 и на практике почти не используется.

> EF Core поддерживает только Code First и Database First.

### 2. Что такое миграции и зачем они нужны?

Миграции — механизм инкрементального обновления схемы БД при изменении моделей данных. Позволяют добавлять и удалять таблицы, столбцы, индексы без потери данных и хранят историю изменений в системе контроля версий.

Основные команды:

| Команда | Описание |
|---------|----------|
| `Add-Migration <Name>` | Создать миграцию |
| `Update-Database` | Применить миграции |
| `Remove-Migration` | Удалить последнюю миграцию |
| `Script-Migration` | Сгенерировать SQL-скрипт |

> В продакшене никогда не запускают `Update-Database` напрямую — используют идемпотентные SQL-скрипты, `dotnet ef migrations bundle` или метод `.Migrate()` при старте сервиса.

### 3. Lazy Loading, Eager Loading и Explicit Loading — когда применять каждый?

Три стратегии загрузки связанных данных:

- **Eager Loading** — данные загружаются в одном запросе через `.Include()` и `.ThenInclude()`. Предпочтительный подход в веб-приложениях.
- **Lazy Loading** — данные подгружаются автоматически при обращении к навигационному свойству. Требует `UseLazyLoadingProxies()` и `virtual`-свойства. Отключён по умолчанию в EF Core из-за риска проблемы N+1.
- **Explicit Loading** — ручная загрузка через `context.Entry(entity).Collection(e => e.Items).Load()`. Даёт максимальный контроль.

> Для API и высоконагруженных систем рекомендуется Eager Loading или проекции через `.Select()`.

### 4. Что такое проблема N+1 и как её избежать?

Проблема N+1 возникает, когда EF выполняет 1 запрос для загрузки N основных сущностей, а затем N дополнительных запросов для получения связанных данных каждой из них. Для 100 заказов это 101 обращение к БД вместо 1–2. Самая распространённая ошибка производительности в EF Core.

Решения:

- `.Include()` — Eager Loading
- `.Select()` — проекции, загрузка только нужных полей
- `.AsSplitQuery()` (EF Core 5+) — разделение сложных Include на отдельные запросы
- Полностью отключить Lazy Loading в веб-приложениях

### 5. Как работает Change Tracker и зачем нужен AsNoTracking?

Change Tracker — внутренний механизм EF Core, который создаёт снимок (snapshot) каждой загруженной сущности и отслеживает изменения её свойств. При вызове `SaveChanges()` EF сравнивает текущие значения с оригинальными и генерирует SQL.

Состояния сущности: `Added`, `Modified`, `Deleted`, `Unchanged`, `Detached`.

`AsNoTracking()` отключает отслеживание — сущности не попадают в Change Tracker, что даёт прирост производительности и снижение потребления памяти на больших выборках. Используется для запросов только на чтение.

`AsNoTrackingWithIdentityResolution()` — тоже без трекинга, но дедуплицирует объекты: если автор с `Id = 1` встречается в 10 постах, будет один экземпляр `Author`, а не 10. Обычный `AsNoTracking()` создал бы 10 разных объектов.

#### Что Change Tracker не умеет отслеживать

Change Tracker делает **shallow snapshot** — сравнивает ссылки и примитивы, но не умеет глубоко следить за мутацией сложных объектов.

Не отслеживается автоматически:

- **`List<T>` / `T[]` как JSON-колонка** — `user.Tags.Add("new")` не изменяет ссылку на список, EF не заметит. Нужно заменить объект целиком или пометить `context.Entry(user).Property(u => u.Tags).IsModified = true`.
- **`Dictionary<K,V>` как JSON-колонка** — `product.Attributes["color"] = "red"` — та же проблема, ссылка на словарь не меняется.
- **`byte[]` мутация по индексу** — `doc.Content[0] = 0xFF` не отследится. Нужно заменить массив.
- **Owned Entity с глубокой вложенностью** — EF отслеживает только первый уровень owned entity. `user.Address.Location.Lat = 55.7` не поймается.
- **Кастомный класс без `ValueComparer`** — если EF не знает как сравнивать объект, он сравнивает только ссылки.

Универсальное правило: **мутация объекта "изнутри" vs замена ссылки** — EF надёжно видит только второе.

Правильное решение для сложных типов — настроить `ValueComparer`:

```csharp
modelBuilder.Entity<User>()
    .Property(u => u.Tags)
    .Metadata.SetValueComparer(
        new ValueComparer<List<string>>(
            (c1, c2) => c1.SequenceEqual(c2),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToList()
        )
    );
```

### 6. Чем IQueryable отличается от IEnumerable в контексте EF?

- **IQueryable\<T\>** строит дерево выражений (Expression Tree), которое транслируется в SQL и выполняется на стороне БД.
- **IEnumerable\<T\>** загружает все данные в память и фильтрует на стороне приложения.

Если применить `.Where()` к `IQueryable`, фильтрация произойдёт в SQL. Если сначала привести к `IEnumerable` (через `.ToList()` или `.AsEnumerable()`) и затем фильтровать — из БД будут загружены все записи.

> Всегда работайте через `IQueryable` как можно дольше, чтобы делегировать фильтрацию, сортировку и пагинацию базе данных.

### 7. Fluent API и Data Annotations — что выбрать?

- **Data Annotations** — атрибуты на свойствах (`[Required]`, `[MaxLength(100)]`, `[Key]`, `[ForeignKey]`). Просты, но ограничены: например, нельзя навесить фильтр на `HasIndex`, `[DefaultValue]` не работает для генерации значений.
- **Fluent API** — конфигурация в `OnModelCreating()` через цепочки вызовов. Значительно мощнее: поддерживает составные ключи, сложные связи, индексы, конвертеры значений, Shadow Properties и всё, что недоступно через атрибуты.

> При конфликте Fluent API имеет приоритет над Data Annotations. Лучшая практика — выносить конфигурации в отдельные классы `IEntityTypeConfiguration<T>`.

### 8. Какие типы связей между сущностями поддерживает EF Core?

- **Один-к-одному** — `User` <-> `UserProfile`
- **Один-ко-многим** — `Blog` -> `Posts`
- **Многие-ко-многим** — `Student` <-> `Course`

Начиная с EF Core 5, связь «многие-ко-многим» поддерживает неявную промежуточную таблицу — не требуется явно создавать join-сущность. Связи настраиваются через навигационные свойства и конфигурируются с помощью Data Annotations или Fluent API.

### 9. Как EF Core обрабатывает конкурентный доступ?

EF Core использует **оптимистичную конкурентность** — строки не блокируются. Настраиваются токены конкурентности:

- `[Timestamp]` — добавляет колонку `rowversion`, которая автоматически обновляется при каждом изменении строки.
- `[ConcurrencyCheck]` — помечает отдельные свойства для проверки.

При `SaveChanges()` EF включает оригинальное значение токена в `WHERE` SQL-запроса:

```sql
-- EF генерирует такой UPDATE:
UPDATE "Blogs" SET "Title" = 'New Title'
WHERE "Id" = 1 AND "RowVersion" = @originalRowVersion;
-- Если строку уже изменил другой пользователь — RowVersion не совпадёт,
-- UPDATE затронет 0 строк → DbUpdateConcurrencyException
```

```csharp
try
{
    blog.Title = "Our change";
    await context.SaveChangesAsync();
}
catch (DbUpdateConcurrencyException ex)
{
    var entry = ex.Entries.Single();
    var dbValues = await entry.GetDatabaseValuesAsync();

    // Database wins — откатить к значению из БД:
    entry.OriginalValues.SetValues(dbValues);
    entry.CurrentValues.SetValues(dbValues);

    // Client wins — перезаписать, обновив токен:
    entry.OriginalValues.SetValues(dbValues);
    await context.SaveChangesAsync();
}
```

Стратегии разрешения конфликта:

- **Client wins** — перезаписать значение в БД
- **Database wins** — откатить изменения клиента
- **Merge** — пользовательская логика слияния

### 10. TPH, TPT и TPC — какую стратегию наследования выбрать?

- **TPH (Table Per Hierarchy)** — вся иерархия в одной таблице. EF добавляет колонку-дискриминатор (`"ContentType" = 'Article'`), а свойства подтипов хранятся как nullable-колонки.
- **TPT (Table Per Type)** — каждый тип получает свою таблицу. Базовые поля в родительской таблице, специфичные — в дочерних. При запросе EF делает JOIN.
- **TPC (Table Per Concrete type)** — таблицы только для конкретных (не абстрактных) типов. Каждая таблица содержит все колонки, включая унаследованные. Полиморфный запрос — UNION ALL.

| Стратегия | Таблицы | SQL при полиморфном запросе | Плюсы | Минусы |
|-----------|---------|---------------------------|-------|--------|
| **TPH** | Одна таблица + дискриминатор | `SELECT ... FROM Table` | Лучшая производительность, нет JOIN | Nullable-колонки для свойств подтипов |
| **TPT** | Таблица на каждый тип | `SELECT ... JOIN ...` | Нормализованная схема, нет null | JOIN на каждый запрос |
| **TPC** | Таблица на конкретный тип | `UNION ALL` | Нет JOIN для одного типа | UNION ALL для полиморфных запросов, дублирование колонок |

> TPH — значение по умолчанию в EF Core и лучший выбор в большинстве случаев.

### 11. Find vs FirstOrDefault

- `Find()` — сначала ищет в кэше Change Tracker, только потом идёт в БД. При повторном вызове с тем же ключом SQL-запрос не выполняется.
- `FirstOrDefault()` — всегда выполняет SQL-запрос, даже если сущность уже загружена. Возвращает закэшированный экземпляр из Change Tracker (identity map), но запрос к БД всё равно отправляется.

### 12. Паттерны Unit of Work и Repository — в чём смысл и нужны ли они с EF Core?

**Unit of Work** — паттерн, который группирует несколько операций с данными в одну атомарную транзакцию: либо все изменения сохраняются, либо ни одно. `DbContext` в EF Core **сам является** реализацией Unit of Work — все изменения (Add, Update, Delete) накапливаются в Change Tracker и фиксируются одним вызовом `SaveChanges()`.

**Repository** — паттерн, который абстрагирует доступ к данным и скрывает детали хранилища за интерфейсом (`GetById`, `Add`, `Delete`). `DbSet<T>` в EF Core **сам является** реализацией Repository.

Нужно ли писать свои обёртки поверх?

| Подход | Когда оправдан |
|--------|---------------|
| **Без обёрток** (DbContext напрямую) | Большинство проектов. EF Core уже реализует оба паттерна. Свои обёртки только дублируют API и мешают использовать возможности EF (Include, AsNoTracking, проекции). |
| **Свой Repository** | Если нужно абстрагироваться от ORM (например, замена EF на Dapper в части запросов), или для инкапсуляции сложных запросов в доменном слое. |
| **Свой Unit of Work** | Если нужно координировать несколько репозиториев / контекстов в одной транзакции, или есть явное требование к архитектуре (Clean Architecture). |

Типичная ошибка — «generic repository» с методами `GetAll()`, `GetById()`, `Add()`, `Update()`, `Delete()`, который просто проксирует DbSet. Это не добавляет ценности и лишает доступа к IQueryable.

> Для сценариев с несколькими `SaveChanges()` в одной логической операции используется явная транзакция через `Database.BeginTransactionAsync()`.

### 13. EF Core vs Dapper

| | EF Core | Dapper |
|---|---------|--------|
| Тип | Full ORM | Micro ORM |
| SQL | Генерируется из LINQ | Пишется вручную |
| Change Tracking | Есть | Нет |
| Миграции | Есть | Нет |
| Lazy Loading | Есть | Нет |
| Производительность | Хорошая, но есть overhead | Максимальная, близко к ADO.NET |
| Лучше для | CRUD, бизнес-логика, сложные графы объектов | Отчёты, read-heavy, критичная производительность |

> В реальных проектах часто используют оба: EF Core для CRUD, Dapper для сложных отчётов. Обрезанный EF Core по бенчмаркам близок к Dapper.

---

## Запуск проекта

```bash
docker compose up --build
```

API доступен на `http://localhost:8080`. SQL-запросы видны в логах контейнера.

Swagger UI — `http://localhost:8080/swagger` (корень `/` редиректит туда же). OpenAPI-схема — `http://localhost:8080/openapi/v1.json`.

## Эндпоинты

### N+1 Problem

| Метод | Эндпоинт | Описание |
|-------|----------|----------|
| GET | `/api/n-plus-one/problem` | Проблема N+1: lazy loading стреляет отдельным SELECT на каждый блог |
| GET | `/api/n-plus-one/solution` | Решение: Include() — один запрос с JOIN |

### Lazy / Eager / Explicit Loading

| Метод | Эндпоинт | Описание |
|-------|----------|----------|
| GET | `/api/loading/eager` | Include + ThenInclude — всё в одном запросе |
| GET | `/api/loading/explicit` | Entry().Reference/Collection().Load() — загрузка по требованию |
| GET | `/api/loading/lazy` | Прокси перехватывает обращение к virtual-свойству |

### IQueryable vs IEnumerable

| Метод | Эндпоинт | Описание |
|-------|----------|----------|
| GET | `/api/queryable/server-side?search=EF` | IQueryable: WHERE транслируется в SQL |
| GET | `/api/queryable/client-side?search=EF` | AsEnumerable(): все строки в память, фильтрация в C# |

### Concurrency (RowVersion)

| Метод | Эндпоинт | Описание |
|-------|----------|----------|
| POST | `/api/concurrency/simulate-conflict` | Оптимистичная блокировка через xmin, DbUpdateConcurrencyException |

### ChangeTracker vs AsNoTracking

| Метод | Эндпоинт | Описание |
|-------|----------|----------|
| GET | `/api/tracking/tracked` | Обычный запрос — сущности в ChangeTracker (Unchanged) |
| GET | `/api/tracking/no-tracking` | AsNoTracking — ChangeTracker пуст, быстрее для read-only |
| GET | `/api/tracking/change-tracker-demo` | Переходы состояний: Unchanged -> Modified, Added, Deleted |

### Find vs FirstOrDefault

| Метод | Эндпоинт | Описание |
|-------|----------|----------|
| GET | `/api/find-vs-first/demo` | Find() берёт из кэша, FirstOrDefault() всегда идёт в БД |

### TPH / TPT / TPC (стратегии наследования)

| Метод | Эндпоинт | Описание |
|-------|----------|----------|
| GET | `/api/inheritance/tph` | Table Per Hierarchy — одна таблица + дискриминатор |
| GET | `/api/inheritance/tpt` | Table Per Type — JOIN с базовой таблицей |
| GET | `/api/inheritance/tpc` | Table Per Concrete type — UNION ALL, без базовой таблицы |

### Unit of Work

| Метод | Эндпоинт | Описание |
|-------|----------|----------|
| POST | `/api/unit-of-work/demo` | DbContext = Unit of Work, один SaveChanges = одна транзакция |
| POST | `/api/unit-of-work/explicit-transaction` | Явная транзакция для нескольких SaveChanges |

### EF Core vs Dapper

| Метод | Эндпоинт | Описание |
|-------|----------|----------|
| GET | `/api/dapper-vs-ef/ef` | EF Core: LINQ -> SQL, автоматический маппинг + замер времени |
| GET | `/api/dapper-vs-ef/dapper` | Dapper: чистый SQL, минимальный overhead + замер времени |
| GET | `/api/dapper-vs-ef/dapper-parameterized?search=EF` | Параметризованный запрос в Dapper |
| GET | `/api/dapper-vs-ef/comparison` | Сравнительная таблица EF Core vs Dapper |

## Стек

- .NET 10 / ASP.NET Core
- EF Core 10 + Npgsql
- Dapper
- PostgreSQL 17
- Docker Compose
