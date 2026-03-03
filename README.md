# Практическое занятие №1 — Мини веб-служба и конвейер обработки запросов

## Описание

Веб-служба на ASP.NET Core 8 (Minimal API), которая хранит каталог кроссовок в памяти процесса и предоставляет REST API для работы с ним. Служба демонстрирует конвейер обработки запросов из трёх middleware-компонентов, единый формат ошибок и валидацию входных данных.

**Предметная область** — каталог кроссовок с полями:
- `Id` (GUID) — уникальный идентификатор
- `Model` (строка) — название модели
- `Brand` (строка) — бренд производителя
- `Price` (десятичное число) — цена в рублях
- `Size` (вещественное число) — размер (EU)

---

## Структура проекта

```
├── Program.cs                          # Точка входа, регистрация middleware и эндпоинтов
├── Pr1.MinWebService.csproj            # Файл проекта (.NET 8)
├── Pr1.MinWebService.sln               # Solution-файл
│
├── Domain/
│   ├── Item.cs                         # Модель кроссовки (Sneaker)
│   ├── CreateItemRequest.cs            # DTO для создания (CreateSneakerRequest)
│   └── ErrorResponse.cs                # Единый формат ответа об ошибке
│
├── Errors/
│   ├── DomainException.cs              # Базовое исключение предметной области
│   ├── NotFoundException.cs            # Исключение «не найдено» (404)
│   └── ValidationException.cs          # Исключение валидации (400)
│
├── Middlewares/
│   ├── RequestIdMiddleware.cs          # Генерация/пробрасывание идентификатора запроса
│   ├── ErrorHandlingMiddleware.cs      # Единая обработка ошибок
│   └── TimingAndLogMiddleware.cs       # Замер времени выполнения и запись в журнал
│
├── Services/
│   ├── IItemRepository.cs             # Интерфейс хранилища (ISneakerRepository)
│   ├── InMemoryItemRepository.cs      # Реализация хранилища в памяти (ConcurrentDictionary)
│   └── RequestId.cs                   # Утилита для работы с идентификатором запроса
│
└── Tests/
    ├── Pr1.MinWebService.Tests.csproj  # Тестовый проект (xUnit)
    ├── InMemoryItemRepositoryTests.cs  # Юнит-тесты хранилища
    └── ApiIntegrationTests.cs          # Интеграционные тесты API
```

---

## Требования

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

---

## Запуск

```bash
# Восстановить зависимости и запустить службу
dotnet run
```

По умолчанию служба доступна по адресам:
- `https://localhost:54254`
- `http://localhost:54255`

---

## Запуск тестов

```bash
dotnet test Tests/Pr1.MinWebService.Tests.csproj --verbosity normal
```

---

## Точки доступа (API)

| Метод | Путь                   | Описание                          |
|-------|------------------------|-----------------------------------|
| GET   | `/api/sneakers`        | Получить список всех кроссовок    |
| GET   | `/api/sneakers/{id}`   | Получить кроссовку по GUID        |
| POST  | `/api/sneakers`        | Создать новую кроссовку           |

### Примеры запросов (curl)

**Создание кроссовки:**
```bash
curl -X POST http://localhost:54255/api/sneakers ^
  -H "Content-Type: application/json" ^
  -d "{\"model\": \"Air Max 90\", \"brand\": \"Nike\", \"price\": 12000, \"size\": 42}"
```

**Получение списка:**
```bash
curl http://localhost:54255/api/sneakers
```

**Получение по идентификатору:**
```bash
curl http://localhost:54255/api/sneakers/<GUID>
```

**Запрос несуществующей кроссовки (ошибка 404):**
```bash
curl http://localhost:54255/api/sneakers/00000000-0000-0000-0000-000000000000
```

---

## Правила валидации

При создании кроссовки проверяются шесть правил:

| №  | Правило                          | Поле    | Сообщение об ошибке                                   |
|----|----------------------------------|---------|-------------------------------------------------------|
| 1  | Название модели не пустое        | `model` | Поле model не должно быть пустым                      |
| 2  | Длина модели ≤ 200 символов      | `model` | Поле model не должно превышать 200 символов           |
| 3  | Бренд не пустой                  | `brand` | Поле brand не должно быть пустым                      |
| 4  | Длина бренда ≤ 100 символов      | `brand` | Поле brand не должно превышать 100 символов           |
| 5  | Цена строго положительная        | `price` | Поле price должно быть положительным числом           |
| 6  | Размер в диапазоне 35–50 (EU)    | `size`  | Поле size должно быть в диапазоне от 35 до 50         |

При нарушении любого правила возвращается HTTP 400 с телом в едином формате ошибки.

---

## Единый формат ошибки

Все ошибки возвращаются в виде JSON:

```json
{
  "code": "validation",
  "message": "Поле model не должно быть пустым",
  "requestId": "a1b2c3d4e5f6..."
}
```

| Поле        | Описание                                                                 |
|-------------|--------------------------------------------------------------------------|
| `code`      | Машиночитаемый код ошибки (`validation`, `not_found`, `internal_error`)  |
| `message`   | Человекочитаемое описание                                                |
| `requestId` | Идентификатор запроса для поиска в журнале                               |

---

## Архитектура конвейера обработки запросов

Каждый HTTP-запрос проходит через цепочку из трёх middleware-обработчиков, прежде чем попасть к маршрутизатору:

```
Клиент
  │
  ▼
┌──────────────────────────┐
│  RequestIdMiddleware     │  ← Генерирует или принимает X-Request-Id
└──────────┬───────────────┘
           ▼
┌──────────────────────────┐
│  ErrorHandlingMiddleware │  ← Перехватывает исключения, формирует единый ответ
└──────────┬───────────────┘
           ▼
┌──────────────────────────┐
│  TimingAndLogMiddleware  │  ← Замеряет время, пишет в журнал
└──────────┬───────────────┘
           ▼
┌──────────────────────────┐
│  Маршрутизация           │  ← GET/POST /api/sneakers, GET /api/sneakers/{id}
└──────────────────────────┘
```

### Почему именно такой порядок

1. **RequestIdMiddleware** идёт первым, потому что идентификатор запроса нужен всем последующим компонентам — и для логирования, и для тела ответа об ошибке.
2. **ErrorHandlingMiddleware** идёт вторым, чтобы перехватить любое исключение, возникшее на более глубоких уровнях (включая TimingAndLogMiddleware и сами обработчики маршрутов), и вернуть клиенту аккуратный JSON вместо стека вызовов.
3. **TimingAndLogMiddleware** идёт третьим — он оборачивает только логику маршрутизации, поэтому замеренное время отражает реальную работу обработчика, а не накладные расходы на генерацию идентификатора и обработку ошибок.

### Почему это каркас, а не набор функций

- **Разделение ответственности**: каждый middleware делает ровно одну вещь и ничего не знает о других.
- **Расширяемость**: новый обработчик (например, аутентификация) добавляется одной строкой `app.UseMiddleware<...>()` без изменения существующего кода.
- **Единообразие**: все ошибки, включая непредвиденные, проходят через одну точку и возвращаются в едином формате.
- **Тестируемость**: хранилище зарегистрировано через интерфейс `ISneakerRepository`, что позволяет заменить его на заглушку в тестах.

---

## Тесты

### Юнит-тесты (`InMemorySneakerRepositoryTests`)

| Тест                                 | Что проверяет                                         |
|--------------------------------------|-------------------------------------------------------|
| `GetAll_EmptyByDefault`              | Пустое хранилище возвращает пустую коллекцию          |
| `Create_ReturnsItemWithGeneratedId`  | Создание возвращает кроссовку с непустым GUID         |
| `GetById_ReturnsCreatedItem`         | Созданная кроссовка находится по идентификатору       |
| `GetById_ReturnsNullForUnknownId`    | Несуществующий GUID возвращает null                   |
| `GetAll_ReturnsAllCreatedItems`      | Количество элементов соответствует числу созданных    |
| `GetAll_ReturnsSortedByModel`        | Кроссовки отсортированы по модели                     |

### Интеграционные тесты (`ApiIntegrationTests`)

| Тест                                          | Что проверяет                                                    |
|-----------------------------------------------|------------------------------------------------------------------|
| `GetAll_ReturnsOkAndEmptyList`                | GET /api/sneakers возвращает 200                                 |
| `Post_ValidSneaker_ReturnsCreated`            | POST с корректными данными возвращает 201 и Location             |
| `CreateThenGetById_ReturnsTheSameSneaker`     | Полный цикл: создание → чтение по id                            |
| `GetById_NotFound_ReturnsUnifiedError`        | Несуществующий id возвращает 404 в едином формате                |
| `Post_EmptyModel_ReturnsBadRequest`           | Пустая модель → 400 `validation`                                 |
| `Post_TooLongModel_ReturnsBadRequest`         | Модель > 200 символов → 400 `validation`                         |
| `Post_EmptyBrand_ReturnsBadRequest`           | Пустой бренд → 400 `validation`                                  |
| `Post_NegativePrice_ReturnsBadRequest`        | Отрицательная цена → 400 `validation`                            |
| `Post_ZeroPrice_ReturnsBadRequest`            | Нулевая цена → 400 `validation`                                  |
| `Post_SizeTooSmall_ReturnsBadRequest`         | Размер < 35 → 400 `validation`                                   |
| `Post_SizeTooBig_ReturnsBadRequest`           | Размер > 50 → 400 `validation`                                   |
| `EveryResponse_ContainsRequestIdHeader`       | Заголовок X-Request-Id присутствует в ответах                    |
| `ErrorResponse_ContainsSameRequestIdAsHeader` | requestId в теле ошибки совпадает с заголовком                   |

---

## Ручной прогон сценариев

Запустите службу (`dotnet run`), затем в отдельном терминале выполните команды.  
(На Windows в cmd используйте `^` для переноса строк; в PowerShell — `` ` ``.)

```bash
# 1. Проверяем, что список пуст
curl -s http://localhost:54255/api/sneakers
# Ожидание: []

# 2. Создаём кроссовку
curl -s -X POST http://localhost:54255/api/sneakers ^
  -H "Content-Type: application/json" ^
  -d "{\"model\": \"Air Max 90\", \"brand\": \"Nike\", \"price\": 12000, \"size\": 42}"
# Ожидание: {"id":"...","model":"Air Max 90","brand":"Nike","price":12000,"size":42}

# 3. Создаём вторую кроссовку
curl -s -X POST http://localhost:54255/api/sneakers ^
  -H "Content-Type: application/json" ^
  -d "{\"model\": \"Superstar\", \"brand\": \"Adidas\", \"price\": 9500, \"size\": 43}"
# Ожидание: {"id":"...","model":"Superstar","brand":"Adidas","price":9500,"size":43}

# 4. Получаем список (2 кроссовки, отсортированы по модели)
curl -s http://localhost:54255/api/sneakers
# Ожидание: [{"id":"...","model":"Air Max 90",...},{"id":"...","model":"Superstar",...}]

# 5. Получаем по id (подставьте реальный GUID из шага 2)
curl -s http://localhost:54255/api/sneakers/<GUID>

# 6. Запрашиваем несуществующую кроссовку
curl -s http://localhost:54255/api/sneakers/00000000-0000-0000-0000-000000000000
# Ожидание: {"code":"not_found","message":"Кроссовки не найдены","requestId":"..."}

# 7. Пустая модель
curl -s -X POST http://localhost:54255/api/sneakers ^
  -H "Content-Type: application/json" ^
  -d "{\"model\": \"\", \"brand\": \"Nike\", \"price\": 10000, \"size\": 42}"
# Ожидание: {"code":"validation","message":"Поле model не должно быть пустым","requestId":"..."}

# 8. Отрицательная цена
curl -s -X POST http://localhost:54255/api/sneakers ^
  -H "Content-Type: application/json" ^
  -d "{\"model\": \"Air Force 1\", \"brand\": \"Nike\", \"price\": -500, \"size\": 42}"
# Ожидание: {"code":"validation","message":"Поле price должно быть положительным числом","requestId":"..."}

# 9. Размер вне диапазона
curl -s -X POST http://localhost:54255/api/sneakers ^
  -H "Content-Type: application/json" ^
  -d "{\"model\": \"Air Force 1\", \"brand\": \"Nike\", \"price\": 11000, \"size\": 60}"
# Ожидание: {"code":"validation","message":"Поле size должно быть в диапазоне от 35 до 50","requestId":"..."}

# 10. Пустой бренд
curl -s -X POST http://localhost:54255/api/sneakers ^
  -H "Content-Type: application/json" ^
  -d "{\"model\": \"Air Force 1\", \"brand\": \"\", \"price\": 11000, \"size\": 42}"
# Ожидание: {"code":"validation","message":"Поле brand не должно быть пустым","requestId":"..."}
```

В журнале приложения (консоль) для каждого запроса будет видна строка вида:
```
info: Pr1.MinWebService.Middlewares.TimingAndLogMiddleware
      Запрос обработан. requestId=abc123 method=GET path=/api/sneakers status=200 timeMs=2
```

---

## Безопасность и эксплуатационные аспекты

- **Идентификатор запроса** проверяется регулярным выражением (`^[a-zA-Z0-9\-]{1,64}$`), чтобы клиент не мог внедрить произвольные строки в журнал (защита от log injection).
- **Внутренние ошибки** не выбрасывают стек вызовов клиенту — вместо этого возвращается обобщённое сообщение `"Внутренняя ошибка сервера"`.
- **ConcurrentDictionary** обеспечивает потокобезопасность при параллельных запросах на запись.
- **Ограничение длины** полей `model` (200) и `brand` (100) защищает от передачи чрезмерно больших строк.
- **Проверка диапазона размера** (35–50) отражает реальные бизнес-ограничения предметной области.
- Данные хранятся в памяти процесса и теряются при перезапуске — это осознанное упрощение для учебного задания.
