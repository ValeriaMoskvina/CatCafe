# Online Cat Cafe

Событийно-ориентированная микросервисная платформа виртуального котокафе на **.NET 8**, **ASP.NET Core**, **RabbitMQ (MassTransit)**, **PostgreSQL**, **SignalR** и **React 18**, развёрнутая в **Kubernetes (k3s)** в Яндекс Облаке с полным контуром наблюдаемости (**Serilog JSON**, **OpenTelemetry**, **Jaeger**, **Prometheus**, **Grafana**, **EFK**).

---

## Живой стенд (Яндекс Облако, k3s)

Проект развёрнут на облачной ВМ в **Yandex Cloud** под управлением **k3s** и публикуется через Traefik Ingress:

| Сервис / Панель | Доступ | Назначение |
|---|---|---|
| **Web-приложение (SPA)** | http://89.169.134.177/ (Ingress) | Пользовательский интерфейс онлайн-кафе |
| **REST API (карта кафе)** | http://89.169.134.177/api/v1/cafe/map (Ingress) | Публичный health/smoke-эндпоинт REST API |
| **REST API (активные коты)** | http://89.169.134.177/api/v1/cafe/cats (Ingress) | Список живых котов в зале кафе |
| **SignalR Hub** | `ws://89.169.134.177/hubs/cafe` (Ingress, `[Authorize]`) | Real-time обновления позиций, действий и состояний |
| **Grafana** | http://89.169.134.177/grafana/ (Ingress, логин/пароль) | Преднастроенные дашборды метрик системы и очередей |
| **Jaeger / Prometheus / Kibana / `/metrics`** | Внутренние `ClusterIP`-сервисы (`kubectl port-forward`) | Инженерная диагностика без экспозиции наружу без аутентификации |

#### Подключение к внутренним панелям наблюдаемости (SSH + `port-forward`)

Чтобы открыть внутренние UI и метрики в локальном браузере, поднимите SSH-туннель на ВМ с пробросом портов и запустите `port-forward` внутри кластера:

```bash
# 1. На локальном ПК: подключиться к ВМ с пробросом портов (подставьте свой приватный ключ и пользователя ВМ)
ssh -i ~/.ssh/<SSH_KEY> \
  -L 9090:127.0.0.1:9090 \
  -L 16686:127.0.0.1:16686 \
  -L 5601:127.0.0.1:5601 \
  -L 15672:127.0.0.1:15672 \
  -L 8080:127.0.0.1:8080 \
  <VM_USER>@89.169.134.177

# 2. Внутри SSH-сессии на ВМ: пробросить сервисы Kubernetes (Ctrl+C закроет все туннели)
sudo bash -c 'trap "kill 0" EXIT INT TERM; k3s kubectl -n catcafe port-forward svc/prometheus 9090:9090 & k3s kubectl -n catcafe port-forward svc/jaeger 16686:16686 & k3s kubectl -n catcafe port-forward svc/kibana 5601:5601 & k3s kubectl -n catcafe port-forward svc/rabbitmq 15672:15672 & k3s kubectl -n catcafe port-forward svc/catcafe-server 8080:80 & wait'
```

После появления строк `Forwarding from 127.0.0.1:...` панели открываются локально в браузере (с учётом настроенных base-path):
- **Prometheus:** `http://localhost:9090/prometheus`
- **Jaeger UI:** `http://localhost:16686/jaeger`
- **Kibana:** `http://localhost:5601/kibana`
- **RabbitMQ Management:** `http://localhost:15672/`
- **Server `/metrics`:** `http://localhost:8080/metrics`

---

## Содержание

1. [О проекте и технологический стек](#1-о-проекте-и-технологический-стек)
2. [Архитектура и структура репозитория](#2-архитектура-и-структура-репозитория)
3. [Быстрый старт (локальный запуск)](#3-быстрый-старт-локальный-запуск)
4. [REST API и SignalR контракты](#4-rest-api-и-signalr-контракты)
5. [Очереди и топология RabbitMQ](#5-очереди-и-топология-rabbitmq)
6. [База данных, схема, индексы и Lease-механизм](#6-база-данных-схема-индексы-и-lease-механизм)
7. [Телеметрия и наблюдаемость (Serilog, EFK, Prometheus, OpenTelemetry, Jaeger)](#7-телеметрия-и-наблюдаемость-serilog-efk-prometheus-opentelemetry-jaeger)
8. [Тестирование](#8-тестирование)
9. [Деплой в Kubernetes / Яндекс Облако и CI/CD](#9-деплой-в-kubernetes--яндекс-облако-и-cicd)

---

## 1. О проекте и технологический стек

**Online Cat Cafe** — интерактивное онлайн-пространство, в котором пользователи:
- регистрируются и входят с использованием **JWT** и ротируемых **Refresh-токенов** (с защитой семейств токенов от reuse-атак);
- создают собственных виртуальных котов (по умолчанию до **3 живых котов** на пользователя, расширяемо до 10 через feature flag) с выбором имени, пола, породы, окраса и характера (`Normal`, `Friendly`, `Aggressive`);
- кормят (`Feed`) и гладят (`Pet`) своих питомцев с серверным контролем прав владения и кулдауна взаимодействий (`3 сек`);
- наблюдают на общей карте кафе (`100×100`) автономное перемещение всех котов, их встречи (вылизывание `Lick` или драки `Fight`) и изменение жизненных показателей в реальном времени по **SignalR**.

### Технологический стек

| Слой | Технологии |
|---|---|
| **Backend & Workers** | C# 12, .NET 8, ASP.NET Core WebAPI, SignalR, Clean Architecture + DDD, FluentValidation |
| **Брокер сообщений** | RabbitMQ 3.13 (Quorum Queues, Topic Exchange, DLX/DLQ) + MassTransit 8 |
| **Хранение данных** | PostgreSQL 16, Entity Framework Core 8, Transactional Outbox (`FOR UPDATE SKIP LOCKED`), Optimistic Concurrency (`xmin`) |
| **Frontend** | React 18, TypeScript 5.7, Vite 6, Zustand 5, `@microsoft/signalr`, Tailwind CSS / CSS Modules, Nginx |
| **Логирование** | Serilog → структурированный JSON в `stdout` (`CatCafeJsonFormatter`) + стек **EFK** (Fluent Bit вместо ресурсоёмкого Logstash + Elasticsearch 8.16 & Kibana 8.16) |
| **Метрики и дашборды** | `prometheus-net` (`/metrics`), `rabbitmq_prometheus`, `postgres-exporter`, Prometheus v2.52, Grafana 10.4 |
| **Трассировки** | OpenTelemetry (.NET Instrumentation + W3C `traceparent` propagation) → OTel Collector → Jaeger 1.57 |
| **Инфраструктура и CI/CD** | Docker, Docker Compose, Kubernetes (k3s + Kustomize + Traefik Ingress), GitHub Actions, Yandex Cloud |

---

## 2. Архитектура и структура репозитория

### Схема взаимодействия компонентов

```mermaid
flowchart TB
    subgraph Client["Browser Client"]
        SPA["React 18 SPA<br/>Zustand + SignalR Client"]
    end

    subgraph Edge["Ingress / Reverse Proxy"]
        PROXY["Traefik Ingress (K8s) / Nginx (Compose)"]
    end

    subgraph Services[".NET 8 Microservices"]
        SERVER["catcafe-server (:80)<br/>REST API • JWT • SignalR Hub • Outbox"]
        BRAIN["catcafe-cats-brain (:80)<br/>Spatial Room Simulation • Encounters"]
        WORKER["catcafe-cats-worker (:80)<br/>Vitals Engine • Hunger / Happiness / Health"]
    end

    subgraph Infra["Persistence & Messaging"]
        PG[("PostgreSQL 16<br/>users, refresh_tokens, cats, maps,<br/>outbox_messages, event_logs")]
        RMQ[("RabbitMQ 3.13<br/>Exchange: catcafe.events + DLX")]
    end

    subgraph Obs["Observability"]
        OTEL["OTel Collector (:4317/:8889)"]
        JAEGER["Jaeger (:16686)"]
        PROM["Prometheus (:9090)"]
        PGEXP["postgres-exporter (:9187)"]
        GRAF["Grafana (:3000)"]
        EFK["Fluent Bit + Elasticsearch + Kibana<br/>(:24224 / :9200 / :5601)"]
    end

    SPA -->|"REST /api/v1/* (Bearer JWT)"| PROXY
    SPA <-->|"WebSocket /hubs/cafe"| PROXY
    PROXY --> SERVER
    SERVER -->|"EF Core 8 + Migrations"| PG
    SERVER -->|"Transactional Outbox"| RMQ
    RMQ -->|"cat.created, cat.interaction.*, cat.died"| BRAIN
    RMQ -->|"cat.created, cat.interaction.*, cat.vitals.effect"| WORKER
    BRAIN -->|"cat.movement.*, cat.vitals.effect"| RMQ
    WORKER -->|"cat.state.updated, cat.died"| RMQ
    RMQ -->|"cat.movement.*, cat.state.*, cat.died"| SERVER

    SERVER & BRAIN & WORKER -->|"OTLP gRPC"| OTEL --> JAEGER
    PROM -->|"scrape /metrics"| SERVER & BRAIN & WORKER & OTEL & RMQ & PGEXP
    PGEXP --> PG
    GRAF --> PROM & JAEGER
    SERVER & BRAIN & WORKER -.->|"JSON stdout (EFK)"| EFK
```

### Роли микросервисов

1. **`apps/server` (`CatCafe.Server`)** — владеет пользовательскими и доменными данными в PostgreSQL, обрабатывает аутентификацию и CRUD-операции, атомарно сохраняет доменные события в таблицу `outbox_messages`, фоново публикует их в RabbitMQ (`OutboxProcessorBackgroundService`), принимает обратные события движения/состояния/гибели котов и транслирует их подключённым клиентам через SignalR-хаб `/hubs/cafe`.
2. **`apps/cats-brain` (`CatCafe.CatsBrain`)** — автономный движок пространственной симуляции зала кафе (`SimulationEngine`, `Room`, `CatAgent`). Управляет траекториями котов, реакцией на кормление/поглаживание и встречами при сближении котов (`Fight` и `Lick`), поддерживая динамическое обновление feature-флагов (`RandomFightDamage`, `FastCatSpeed`).
3. **`apps/cats-worker` (`CatCafe.CatsWorker`)** — воркер расчёта жизненных показателей (`VitalsEngine`, `CatVitals`, `VitalsHostedService`). На периодическом тике (1 сек) и по входящим событиям пересчитывает голод, счастье, здоровье, прогнозное время жизни `DeathTime` и фиксирует наступление смерти кота (`Starvation`, `Depression`, `Injuries`).
4. **`apps/common/CatCafe.Contracts`** — общая библиотека контрактов интеграционных событий, маршрутных ключей `EventRoutingKeys` и метрик `CatCafeMetrics`.
5. **`apps/frontend`** — клиентское приложение по методологии Feature-Sliced Design (`app`, `pages`, `widgets`, `features`, `entities`, `shared`) с плавной клиентской интерполяцией координат котов и автообновлением JWT.

### Структура репозитория

```text
CatCafeAPI/
├── apps/
│   ├── server/                 # REST API, SignalR, EF Core, Outbox (Domain/Application/Infrastructure/Api + Tests)
│   ├── cats-brain/             # Симуляция поведения и движения котов (Domain/Application/Infrastructure/Host + Tests)
│   ├── cats-worker/            # Расчёт показателей здоровья/сытости/счастья (Domain/Application/Infrastructure/Host + Tests)
│   ├── common/
│   │   ├── CatCafe.Contracts/  # Общие DTO событий, EventRoutingKeys, CatCafeMetrics
│   │   └── tests/              # Контрактные тесты сериализации и маршрутов
│   └── frontend/               # React + TypeScript + Vite SPA и конфигурация Nginx
├── deployments/
│   ├── docker-compose.yml      # Полный локальный стек (приложения + БД + брокер + мониторинг + EFK)
│   ├── grafana/                # Provisioning datasources и JSON-дашбордов Grafana
│   ├── observability/          # Конфигурации OTel Collector, Prometheus, Fluent Bit и правил алертов
│   ├── rabbitmq/               # rabbitmq.conf, enabled_plugins, definitions.json (топология и DLQ)
│   ├── k8s/                    # Манифесты Kubernetes (00..19-*.yaml, kustomization.yaml, prepare-manifests.sh)
│   └── k3s/                    # Скрипты локального (deploy.sh) и CI-развёртывания (remote-deploy.sh) в k3s
├── tests/
│   ├── e2e/CatCafe.E2E.Tests/  # Межсервисные тесты сообщений и верификация инфраструктуры наблюдаемости
│   └── verify-observability-infra.ps1
├── .github/workflows/          # Пайплайны CI по сервисам, E2E и CD в Yandex Cloud k3s
├── CatCafe.sln                 # Единое .NET-решение
├── Makefile                    # Команды сборки, запуска и управления Docker Compose / K8s
└── .env.example                # Шаблон переменных окружения и feature-флагов
```

---

## 3. Быстрый старт (локальный запуск)

### Предварительные требования
- **Docker Desktop** (или Docker Engine + Docker Compose v2)
- Для локальной разработки и запуска тестов вне Docker: **.NET 8 SDK**, **Node.js 20+**
- Опционально: `make`, `kubectl`

### Шаг 1. Подготовка переменных окружения

Скопируйте шаблон `.env.example` в `.env`:

```bash
cp .env.example .env
```

Основные параметры `.env`:

| Переменная | В `.env.example` | Описание |
|---|---|---|
| `SERVER_PORT` / `FRONTEND_PORT` | `8080` / `3000` | Порты API и веб-интерфейса на хосте |
| `POSTGRES_DB` / `POSTGRES_USER` / `POSTGRES_PASSWORD` / `POSTGRES_PORT` | `catcafe` / `postgres` / `postgres` / `5432` | Параметры PostgreSQL (`POSTGRES_PASSWORD` обязателен в Compose без дефолта в `docker-compose.yml`) |
| `RABBITMQ_DEFAULT_USER` / `RABBITMQ_DEFAULT_PASS` | `catcafe` / `catcafe_pass` | Учётные данные RabbitMQ (`RABBITMQ_DEFAULT_PASS` обязателен в Compose) |
| `INTERNAL_API_KEY` | `catcafe_internal_sync_key` | Сервисный ключ для `POST /api/v1/cafe/sync-cats` (`X-Internal-Api-Key`, обязателен) |
| `JWT_SECRET_KEY` | `CatCafeLocalDev...` | Секрет подписи JWT ≥ 32 байт (обязателен в Compose, в K8s из CI Secrets) |
| `GRAFANA_ADMIN_USER` / `GRAFANA_ADMIN_PASSWORD` | `admin` / `admin` | Учётные данные администратора Grafana (обязательны в Compose и K8s) |
| `CATS_MAX_ALLOWED_PER_USER` | `3` | Базовый лимит живых котов на одного пользователя |
| `FEATURE_INCREASED_CAT_LIMIT` / `FEATURE_INCREASED_MAX_CATS_PER_USER` | `false` / `10` | Feature-флаг увеличенного лимита котов на сервере |
| `FEATURE_RANDOM_FIGHT_DAMAGE` | `false` | Случайный урон в драках (`5..30` вместо фиксированного `20`) в `cats-brain` |
| `FEATURE_FAST_CAT_SPEED` / `FEATURE_FAST_CAT_SPEED_MULTIPLIER` | `false` / `2.0` | Множитель скорости передвижения котов в `cats-brain` |
| `PROMETHEUS_PORT` / `GRAFANA_PORT` / `JAEGER_UI_PORT` / `KIBANA_PORT` | `9090` / `3001` / `16686` / `5601` | Порты панелей наблюдаемости |

> Все секреты (`ConnectionStrings__DefaultConnection`, `RabbitMq__UserName`, `RabbitMq__Password`, `Jwt__SecretKey` ≥ 32 байт, `InternalAuth__ApiKey`, `GRAFANA_ADMIN_*`) не хранятся в коде, `appsettings*.json` или `docker-compose.yml` (в Compose защищены `${VAR:?required}`) и проверяются на старте сервисов. Для локального запуска `cp .env.example .env`; для `dotnet run` задайте переменные через окружение или `dotnet user-secrets`. Все три микросервиса слушают `0.0.0.0:80` в контейнерах и предоставляют эндпоинты `/health/live`, `/health/ready` и `/metrics`.

### Шаг 2. Запуск всего стека

С использованием `docker compose`:

```bash
docker compose --env-file .env -f deployments/docker-compose.yml up -d --build
```

Или через команды `Makefile`:

```bash
make build-start   # Сборка образов и запуск всех сервисов в фоне
make logs          # Просмотр логов всех контейнеров
make stop          # Остановка и удаление контейнеров
make test          # Запуск всех тестов .NET-решения
```

При старте `catcafe-server` автоматически применяет миграции EF Core (`MigrateAsync`), создаёт стартовую карту `Main Hall (100×100)` и синхронизирует живых котов с очередями RabbitMQ.

### Локальные адреса после запуска

| Компонент | URL | Примечание |
|---|---|---|
| **Frontend SPA** | http://localhost:3000 | Веб-приложение (проксирует `/api` и `/hubs` на `server`) |
| **Server API + Swagger UI** | http://localhost:8080/swagger | Интерактивная документация OpenAPI (в режиме `Development`) |
| **Health / Metrics** | http://localhost:8080/health/ready · http://localhost:8080/metrics | Проверка готовности и метрики Prometheus |
| **RabbitMQ Management** | http://localhost:15672 | Логин/пароль из `.env` (`catcafe` / `catcafe_pass`) |
| **Jaeger UI** | http://localhost:16686 | Поиск и визуализация распределённых трасс |
| **Prometheus** | http://localhost:9090 | Метрики и статус таргетов (`/targets`) |
| **Grafana** | http://localhost:3001 | Дашборды (учётные данные из `.env`: `GRAFANA_ADMIN_USER` / `GRAFANA_ADMIN_PASSWORD`) |
| **Kibana / Elasticsearch** | http://localhost:5601 · http://localhost:9200 | Просмотр индексов Elasticsearch |

---

## 4. REST API и SignalR контракты

### Основные эндпоинты REST API (`/api/v1`)

Все ошибки возвращаются в стандартизованном формате **RFC 7807 `ProblemDetails`** (`application/problem+json`) с полями `traceId` и `correlationId`.

| Метод | Маршрут | Доступ | Описание |
|---|---|---|---|
| `POST` | `/api/v1/auth/register` | Public | Регистрация пользователя, выдача `accessToken` + `refreshToken` (`201 Created`) |
| `POST` | `/api/v1/auth/login` | Public | Аутентификация по `email` и `password` (`200 OK`) |
| `POST` | `/api/v1/auth/refresh` | Public | Ротация пары токенов по `refreshToken` (с детектом повторного использования) |
| `POST` | `/api/v1/auth/revoke` | Public | Отзыв семейства `refreshToken` (`FamilyId`) |
| `GET` | `/api/v1/users/me` | `Bearer JWT` | Профиль текущего пользователя и список его активных котов |
| `POST` | `/api/v1/cats` | `Bearer JWT` | Создание нового кота (валидация лимита `3` кота → `409 Conflict` при превышении) |
| `GET` | `/api/v1/cats/my` | `Bearer JWT` | Список всех котов текущего владельца |
| `GET` | `/api/v1/cats/{id}` | Public | Детальная карточка кота по `Guid` |
| `POST` | `/api/v1/cats/{id}/feed` | `Bearer JWT` (Owner) | Покормить своего кота (`403` чужой кот, `400` если сыт `Hunger < 10`, `429` кулдаун `< 3с`) |
| `POST` | `/api/v1/cats/{id}/pet` | `Bearer JWT` (Owner) | Погладить своего кота (`403` чужой кот, `429` кулдаун `< 3с`) |
| `GET` | `/api/v1/cafe/map` | Public | Параметры зала кафе (`id`, `name`, `width`, `height`) |
| `GET` | `/api/v1/cafe/cats` | Public | Активные (живые) коты кафе с пагинацией `?limit=&offset=` (`limit`: `1..1000`, `offset`: `>= 0`, иначе `400`) |

### События SignalR (`/hubs/cafe`)

Подключение к хабу защищено атрибутом `[Authorize]` (передача JWT в заголовке `Authorization: Bearer` или query-параметре `access_token`). Во всех **7** серверных событиях пробрасывается W3C `traceParent` активной трассы:

- **Клиент → Сервер:** `JoinCafe()`, `LeaveCafe()`.
- **Сервер → Клиент:**
  - `CatCreated(CatDto)` — в кафе появился новый кот (`traceParent`);
  - `CatMoved(CatMovementDto)` — изменение вектора движения (`startPosition`, `targetPosition`, `speed`, `movementVersion`, `traceParent`);
  - `CatActionStarted(CatActionDto)` — начало анимации/взаимодействия (`Eat`, `Pet`, `Fight`, `Lick`, `traceParent`);
  - `CatFed(catId, userId, traceParent?)` / `CatPetted(catId, userId, traceParent?)` — визуальные эффекты кормления и сердечек;
  - `CatStateUpdated(catId, CatStateDto)` — актуальные показатели `health`, `hunger`, `happiness`, `energy`, `deathTime`, `traceParent`;
  - `CatDied(catId, traceParent?)` — уведомление о гибели питомца.

### Безопасность, валидация и обработка ошибок
- **Аутентификация и авторизация:** JWT Access Token (`Bearer`) + ротируемые `RefreshToken` с обнаружением повторного использования, проверкой владельца кота (`Forbid`) и `[Authorize]` на `/hubs/cafe`; внутренний эндпоинт `POST /api/v1/cafe/sync-cats` защищён `X-Internal-Api-Key`.
- **Валидация входных данных:** `ValidationActionFilter` + **FluentValidation** на все DTO (`RegisterUserRequestValidator`, `LoginUserRequestValidator`, `RefreshTokenRequestValidator`, `RevokeTokenRequestValidator`, `CreateCatRequestValidator`, `UpdateCatMovementRequestValidator`) и проверка границ пагинации (`limit`, `offset`).
- **Глобальный middleware исключений и защита от спама:** `GlobalExceptionHandler` (`IExceptionHandler`) преобразует все необработанные исключения в **RFC 7807 `ProblemDetails`** с `traceId` и `correlationId`; на кормление и поглаживание действует серверный rate/cooldown-контроль (`3 сек` → `429 Too Many Requests`).
- **Секреты и периметр:** секреты хранятся только в GitHub Actions Secrets / `catcafe-secrets` (`K8s`), дизайн-тайм `CatCafeDbContextFactory` также читает строку подключения только из конфигурации без хардкода; диагностические панели без аутентификации (`Prometheus`, `Jaeger`, `Kibana`, `/metrics`) изолированы от публичного Ingress.

---

## 5. Очереди и топология RabbitMQ

Декларативная конфигурация брокера расположена в `deployments/rabbitmq/definitions.json` и `deployments/k8s/04-rabbitmq.yaml`, а также дублируется конфигурацией MassTransit при старте сервисов.

### Обменники (Exchanges)
- **`catcafe.events`** (`type: topic`, `durable: true`) — единая шина доменных/интеграционных событий системы.
- **`catcafe.events.dlx`** (`type: direct`, `durable: true`) — Dead-Letter Exchange для изоляции сбойных сообщений.

### Очереди (Quorum Queues) и привязки (Bindings)

Все рабочие очереди имеют тип **`quorum`** (`x-queue-type: quorum`), лимит доставок **`x-delivery-limit: 5`** и автоматическое перенаправление в `catcafe.events.dlx` при исчерпании попыток:

| Рабочая очередь | Dead-Letter Queue (DLQ) | Привязанные Routing Keys (`catcafe.events`) | Сервис-потребитель |
|---|---|---|---|
| `cats-brain.events` | `cats-brain.events.dlq` | `cat.created`<br/>`cat.interaction.*`<br/>`cat.died` | `catcafe-cats-brain` |
| `cats-worker.events` | `cats-worker.events.dlq` | `cat.created`<br/>`cat.interaction.*`<br/>`cat.vitals.effect` | `catcafe-cats-worker` |
| `catcafe-server.events` | `catcafe-server.events.dlq` | `cat.movement.*`<br/>`cat.state.*`<br/>`cat.died` | `catcafe-server` |

### Реестр интеграционных событий (`CatCafe.Contracts`)

| Routing Key | Контракт C# | Публикует | Потребляют | Бизнес-сценарий |
|---|---|---|---|---|
| `cat.created` | `CatCreatedIntegrationEvent` | `server` | `cats-brain`, `cats-worker` | Регистрация созданного кота в симуляции и в расчёте виталов |
| `cat.interaction.fed` | `CatFedIntegrationEvent` | `server` | `cats-brain`, `cats-worker` | Кормление кота владельцем |
| `cat.interaction.petted` | `CatPettedIntegrationEvent` | `server` | `cats-brain`, `cats-worker` | Поглаживание кота владельцем |
| `cat.movement.trajectory-changed` | `CatTrajectoryChangedIntegrationEvent` | `cats-brain` | `server` | Обновление маршрута кота → запись в БД и рассылка `CatMoved` в SignalR |
| `cat.movement.action-changed` | `CatActionChangedIntegrationEvent` | `cats-brain` | `server` | Начало действия (`Fight`, `Lick`, `Eat`, `Pet`) и трансляция `CatActionStarted` в SignalR |
| `cat.vitals.effect` | `CatVitalsEffectIntegrationEvent` | `cats-brain` | `cats-worker` | Применение дельт здоровья/голода/счастья от событий симуляции |
| `cat.state.updated` | `CatStateUpdatedIntegrationEvent` | `cats-worker` | `server` | Синхронизация пересчитанных показателей и `DeathTime` с БД и SignalR |
| `cat.died` | `CatDiedIntegrationEvent` | `cats-worker` | `server`, `cats-brain` | Фиксация гибели кота, освобождение слота у владельца, удаление из комнаты |

### Обработка ошибок, Retry, DLQ и Poison-сообщений
1. **На стороне публикации (Transactional Outbox в `server`):** интеграционные доменные события (`IIntegrationOutboxEvent`) сохраняются в одной транзакции БД с бизнес-сущностью (и одновременно в `event_logs`). При ошибке публикации в RabbitMQ `OutboxProcessorBackgroundService` переводит запись в статус `Failed`, назначает экспоненциальный backoff `2^attempts` секунд (`2s, 4s, 8s, 16s`) с параметрами `RabbitMq:Retry` и после `MaxRetryAttempts = 5` переводит сообщение в статус `DeadLetter` с сохранением текста ошибки в колонке `error`.
2. **На стороне потребления (MassTransit Retry + RabbitMQ Quorum Queues):** на всех трёх приёмных очередях (`catcafe-server.events`, `cats-brain.events`, `cats-worker.events`) сконфигурирован локальный retry-конвейер MassTransit (`UseMessageRetry`), интервалы которого задаются через `RabbitMq:Retry:ConsumerRetryIntervalsMs` (по умолчанию `150ms`, `350ms`, `750ms`), и `RethrowFaultedMessages()`. Кратковременные сбои устраняются локальными повторами без потери сообщения; если ошибка сохраняется после серии локальных попыток, сообщение возвращается брокеру (`x-delivery-count`) и по достижении квоты `x-delivery-limit: 5` маршрутизируется через `catcafe.events.dlx` в изолированную очередь `*.dlq`, не блокируя обработку остальных событий.

---

## 6. База данных, схема, индексы и Lease-механизм

В качестве СУБД используется **PostgreSQL 16** (`CatCafeDbContext`, миграции в `apps/server/src/CatCafe.Server.Infrastructure/Persistence/Migrations`). Базовая модель покрывает сущности **Users** (`users`, `refresh_tokens`), **Tasks/Jobs** (`outbox_messages` с состоянием, счётчиком попыток и lease) и **Events/Logs** (`event_logs` в PostgreSQL + структурированные логи контейнеров в EFK), дополняя их доменными таблицами `cats` и `maps`.

### ER-диаграмма схемы данных

```mermaid
erDiagram
    users ||--o{ cats : "owns (Restrict)"
    users ||--o{ refresh_tokens : "has (Cascade)"

    users {
        uuid id PK
        varchar username
        varchar email UK
        varchar password_hash
        xid xmin "RowVersion"
    }

    refresh_tokens {
        uuid id PK
        uuid user_id FK
        varchar token_hash UK
        uuid family_id
        boolean is_used
        boolean is_revoked
        timestamptz created_at_utc
        timestamptz expires_at_utc
        uuid replaced_by_token_id
    }

    cats {
        uuid id PK
        uuid owner_id FK
        varchar name
        varchar gender
        varchar color
        varchar breed
        varchar character_type
        timestamptz birthday
        timestamptz last_interacted_at_utc
        int state_health
        int state_hunger
        int state_happiness
        timestamptz state_death_time
        timestamptz last_state_updated_at_utc
        bigint movement_version
        varchar movement_action
        real movement_speed
        timestamptz movement_started_at
        real start_pos_x
        real start_pos_y
        real target_pos_x
        real target_pos_y
        xid xmin "ConcurrencyToken"
    }

    maps {
        uuid id PK
        varchar name
        int width
        int height
    }

    outbox_messages {
        uuid id PK
        varchar type
        jsonb content
        timestamptz occurred_on_utc
        timestamptz processed_on_utc
        varchar status "Pending|Processing|Completed|Failed|DeadLetter"
        int attempts
        timestamptz last_updated_utc
        varchar leased_by
        timestamptz lease_expires_at_utc
        text error
        varchar trace_parent
        varchar trace_state
        varchar correlation_id
    }

    event_logs {
        uuid id PK
        uuid aggregate_id
        varchar event_type
        jsonb payload
        varchar trace_id
        varchar correlation_id
        timestamptz occurred_on_utc
    }
```

### Индексы для частых запросов

| Таблица | Имя / состав индекса | Тип / Условие | Какие запросы оптимизирует |
|---|---|---|---|
| `users` | `IX_users_email (email)` | `UNIQUE` B-Tree | Поиск пользователя при логине (`POST /auth/login`) и контроль уникальности email при регистрации |
| `refresh_tokens` | `IX_refresh_tokens_token_hash (token_hash)` | `UNIQUE` B-Tree | Мгновенный поиск токена по SHA-256 хэшу при `POST /auth/refresh` и `/auth/revoke` |
| `refresh_tokens` | `IX_refresh_tokens_family_id (family_id)` | B-Tree | Групповой отзыв всей цепочки токенов одного логина при обнаружении кражи/повторного использования |
| `refresh_tokens` | `IX_refresh_tokens_user_id (user_id)` | B-Tree | Выборка и каскадное удаление токенов пользователя |
| `cats` | `IX_cats_owner_id (owner_id)` | B-Tree | Выборка котов пользователя (`GET /api/v1/cats/my`) и проверка лимита живых котов владельца |
| `outbox_messages` | `IX_outbox_messages_status_lease (status, lease_expires_at_utc, occurred_on_utc)` | Частичный индекс `WHERE "status" IN ('Pending', 'Processing', 'Failed')` | Опрос очереди необработанных задач и поиск истёкших lease без сканирования исторических записей `Completed` и `DeadLetter` |
| `event_logs` | `IX_event_logs_occurred_on_utc (occurred_on_utc)` | B-Tree | Хронологический аудит доменных событий в БД |
| `event_logs` | `IX_event_logs_aggregate_id (aggregate_id)` | B-Tree | Выборка всех событий по конкретному агрегату (коту / пользователю) |

### Транзакционность, оптимистичная блокировка и Lease-механизм

- **Атомарность бизнес-операций и Outbox:** перехватчик `OutboxSaveChangesInterceptor` собирает доменные события агрегатов внутри `SavingChangesAsync` и записывает строки в `outbox_messages` в рамках **той же транзакции PostgreSQL**, что и изменение таблиц `cats` / `users`.
- **Конкурентный доступ (`xmin`):** таблицы `cats` и `users` используют системную колонку PostgreSQL `xmin` как токен оптимистичной конкурентности (`IsConcurrencyToken` / `IsRowVersion`), предотвращая потерю обновлений при одновременном изменении кота пользователем и фоновым consumer-ом виталов (`CatStateUpdatedConsumer`).
- **State Management и Lease для фонового воркера (`OutboxProcessorBackgroundService`):**
  - Каждая задача проходит жизненный цикл состояний `Pending → Processing → Completed` (либо `Failed → Processing → DeadLetter`), сопровождаясь полями `attempts` и `last_updated_utc`.
  - Воркер имеет уникальный идентификатор `WorkerId` (`MachineName:ProcessId:Guid`) и захватывает пачку задач на `LeaseDuration = 30s` одним атомарным SQL-запросом с пропуском заблокированных строк:
    ```sql
    UPDATE "outbox_messages"
    SET "status" = 'Processing',
        "leased_by" = @workerId,
        "lease_expires_at_utc" = @leaseExpiresAt,
        "attempts" = "attempts" + 1,
        "last_updated_utc" = @now
    WHERE "id" IN (
        SELECT "id" FROM "outbox_messages"
        WHERE "status" = 'Pending'
           OR ("status" IN ('Processing', 'Failed') AND "lease_expires_at_utc" < @now)
        ORDER BY "occurred_on_utc" ASC
        LIMIT 20
        FOR UPDATE SKIP LOCKED
    )
    RETURNING *;
    ```
  - Если экземпляр воркера аварийно завершится во время публикации, по истечении `lease_expires_at_utc` другой живой воркер автоматически перехватит задачу и доведёт доставку до конца.

---

## 7. Телеметрия и наблюдаемость (Serilog, EFK, Prometheus, OpenTelemetry, Jaeger)

### 7.1 Структурированное логирование (Serilog → JSON stdout & EFK)
- Все три микросервиса (`catcafe-server`, `catcafe-cats-brain`, `catcafe-cats-worker`) используют **Serilog** (уровни из `Logging:LogLevel` / `Serilog`) с кастомным JSON-форматтером `CatCafeJsonFormatter`, выводящим однострочный JSON в `stdout`.
- Каждая запись обогащается полями ECS и плоскими алиасами: `@timestamp`, `log.level`/`level`, `service.name`/`service`, `service.version`, `service.environment`/`environment`, `event.name`/`event`, `message`, `trace.id`/`traceId`, `span.id`/`spanId`, `correlation.id`/`correlationId`, `error.*` и `metadata` (с маскированием чувствительных полей). `CorrelationIdMiddleware` и MassTransit `CorrelationIdConsumeFilter<T>` / `CorrelationIdPublishFilter` сохраняют `correlationId` через `CorrelationContext` даже при несэмплированных запросах.
- Для сбора логов выбран стек **EFK (Elasticsearch + Fluent Bit + Kibana)**: вместо тяжёлого Logstash намеренно используется лёгкий **Fluent Bit**, чтобы снизить потребление CPU и оперативной памяти на ВМ. В `deployments/docker-compose.yml` развёрнуты **Elasticsearch 8.16.1** (`:9200`), **Kibana 8.16.1** (`:5601`) и **Fluent Bit** (`deployments/observability/fluent-bit.conf` + `parsers.conf`), собирающий JSON-логи контейнеров с тегом `catcafe.*` (через logging driver `fluentd`, с зависимостью `depends_on: fluent-bit`) в индекс `catcafe-logs-*`; в Kubernetes (`deployments/k8s/17-elasticsearch.yaml`, `18-kibana.yaml`, `19-fluent-bit.yaml`) запускается DaemonSet **Fluent Bit** (`Parser cri`, `Merge_Log On`, `Suppress_Type_Name On`), собирающий JSON-логи контейнеров из `/var/log/containers/*_catcafe_*.log` в внутренний Elasticsearch (без публикации Kibana/Prometheus/Jaeger на публичный Ingress без аутентификации).

### 7.2 Метрики (Prometheus + Grafana)
Каждый микросервис публикует эндпоинт `/metrics` (`prometheus-net`), а Prometheus (`deployments/observability/prometheus.yml` и `deployments/k8s/11-observability-config.yaml`) опрашивает каждые 5 секунд 7 групп целей: `catcafe-server`, `cats-brain`, `cats-worker`, `rabbitmq (:15692, prometheus.return_per_object_metrics = true)`, `postgres-exporter (:9187)`, `otel-collector (:8889)` и `prometheus (:9090)`.

Ключевые прикладные метрики (`CatCafeMetrics`):
- `http_request_duration_seconds` (`method`, `route`, `status_code`) — гистограмма латентности HTTP-запросов с нормализацией шаблонов маршрутов;
- `http_requests_total` (`method`, `route`, `status_code`, `status_family`) — счётчик успешных и ошибочных запросов (`2xx`/`4xx`/`5xx`);
- `background_task_duration_seconds` (`task_name`, `status`) — длительность выполнения фоновых батчей и тиков (`outbox_batch` и др.);
- `outbox_messages_pending` / `tasks_pending` / `tasks_pending_total` (`status="ready"|"dead_letter"`) — текущая длина очереди ожидающих и dead-letter задач;
- метрики очередей RabbitMQ (`rabbitmq_queue_messages`, `rabbitmq_queue_messages_ready`, `rabbitmq_queue_messages_unacked`) и соединений/транзакций PostgreSQL (`pg_stat_database_*`).

В `deployments/grafana/` и K8s ConfigMap автоматически провиженятся источники данных Prometheus/Jaeger, правила алертов (`alert.rules.yml`) и готовые дашборды Grafana.

### 7.3 Распределённая трассировка (OpenTelemetry → Jaeger)
Во всех сервисах подключён **OpenTelemetry Tracing** (`AspNetCore`, `HttpClient`, `MassTransit`, `Npgsql` + кастомные `ActivitySource`) с фильтрацией шумовых polling-спанов (`OrphanNpgsqlPollingFilterProcessor` и фильтрация `/health`, `/metrics`) и экспортом по OTLP gRPC (`:4317`) в `otel-collector` → `jaeger`.

#### Пример сквозной трассы: `WebAPI → Outbox → RabbitMQ → Worker → Server DB → SignalR`

```mermaid
sequenceDiagram
    participant C as Browser (SPA)
    participant API as catcafe-server (HTTP)
    participant DB as PostgreSQL
    participant OB as OutboxProcessor
    participant MQ as RabbitMQ
    participant WK as cats-worker
    participant HUB as SignalR / Browser Console

    C->>API: POST /api/v1/cats/{id}/feed<br/>(X-Correlation-ID, traceparent T1)
    Note over API,DB: Span: POST api/v1/cats/{id}/feed (TraceId = T1)<br/>INSERT outbox_messages & event_logs (trace_parent = T1)
    OB->>DB: SELECT/UPDATE FOR UPDATE SKIP LOCKED
    Note over OB,MQ: Span: Outbox.Publish CatFedDomainEvent<br/>(Parent -> T1, headers: traceparent, x-correlation-id)
    OB->>MQ: Publish CatFedIntegrationEvent (cat.interaction.fed)
    MQ->>WK: Consume (MassTransit extracts traceparent)
    Note over WK: Span: Consume CatFedIntegrationEvent -> VitalsEngine<br/>Publish CatStateUpdatedIntegrationEvent
    WK->>MQ: cat.state.updated (traceparent propagated)
    MQ->>API: CatStateUpdatedConsumer
    API->>DB: Span: Npgsql UPDATE cats SET state_hunger...
    API->>HUB: SignalR Broadcast (CatFed / CatStateUpdated / CatMoved + traceParent)
    Note over HUB,C: Все 7 событий SignalR содержат traceParent:<br/>00-<traceId>-<spanId>-01
```

---

## 8. Тестирование

Тестовый контур включает **9 проектов (454 автоматических теста: 445 .NET + 9 Frontend)**:

| Проект | Количество тестов | Область проверки |
|---|---:|---|
| `CatCafe.Server.UnitTests` | 190 | Доменная логика `Cat`/`User`, валидаторы FluentValidation (включая `RevokeTokenRequestValidator`), `CatService`, `UserService`, `OutboxProcessor` (lease, backoff, `DeadLetter`), `RabbitMqPublisher`, фильтры корреляции, middleware корреляции/метрик/ошибок, SignalR телеметрия, JSON-логгер |
| `CatCafe.Server.IntegrationTests` | 63 | Интеграционные тесты REST endpoints (`WebApplicationFactory` + реальный **PostgreSQL** и **RabbitMQ**), пагинация, конкурентность `xmin`, `OutboxProcessor` (`FOR UPDATE SKIP LOCKED`), таблица `event_logs`, защита `/api/v1/cafe/sync-cats`, JWT/CORS/Refresh-ротация, `/metrics`, регистрация OpenTelemetry |
| `CatCafe.CatsBrain.UnitTests` | 104 | Поведение `CatAgent`, расчёт траекторий, встречи `Fight`/`Lick`, feature-флаги скорости и урона, `SimulationEngine` |
| `CatCafe.CatsBrain.Tests` | 7 | Интеграция consumers и публикации событий `CatsBrain` |
| `CatCafe.CatsWorker.UnitTests` | 42 | Математическая модель `CatVitals`, деградация голода/счастья, причины смерти, прогноз `DeathTime`, per-cat блокировки и идемпотентность |
| `CatCafe.CatsWorker.Tests` | 15 | Обработчики `VitalsEngine`, идемпотентность по `ActionId`, очистка умерших котов |
| `CatCafe.Contracts.Tests` | 11 | Совместимость JSON-сериализации контрактов и маршрутных ключей |
| `CatCafe.E2E.Tests` | 13 | Сквозные сценарии против реальных контейнеров **PostgreSQL** и **RabbitMQ** (REST → Outbox → RabbitMQ → Worker/Brain → SignalR, `UseMessageRetry` и маршрутизация poison-сообщений `CatsWorker`/`Server` в `*.events.dlq`) и проверка конфигураций наблюдаемости |
| `apps/frontend` (`Vitest`) | 9 | Unit-тесты клиентского стора `catStore.test.ts` и интерполяции `lerp.test.ts` |

### Покрытие бизнес-логики unit-тестами (`XPlat Code Coverage` / Cobertura)

В CI на каждом PR и при деплое запускается гейт [verify-unit-coverage.ps1](tests/verify-unit-coverage.ps1), проверяющий минимум **60%** покрытия строк для каждой сборки бизнес-логики (`Domain` и `Application`):

| Сервис / Слой | Покрытые строки | Всего строк | Line Coverage |
|---|---:|---:|---:|
| `CatCafe.CatsBrain.Domain` | 840 | 880 | **95.45%** |
| `CatCafe.CatsBrain.Application` | 308 | 376 | **81.91%** |
| `CatCafe.CatsWorker.Domain` | 286 | 310 | **92.26%** |
| `CatCafe.CatsWorker.Application` | 350 | 378 | **92.59%** |
| `CatCafe.Server.Domain` | 584 | 690 | **84.64%** |
| `CatCafe.Server.Application` | 762 | 966 | **78.88%** |
| **Итого бизнес-логика (`Domain` + `Application`)** | **3130** | **3600** | **86.94%** |

*(Инфраструктурный и HTTP-слой дополнительно покрываются 85 интеграционными и 13 сквозными E2E-тестами против реальных PostgreSQL и RabbitMQ.)*

Запуск всех тестов, линтеров и инфраструктурных проверок:

```bash
# Проверка форматирования и все unit, integration, contract и E2E тесты .NET
dotnet format CatCafe.sln --verify-no-changes
dotnet test CatCafe.sln

# Замер unit-покрытия бизнес-логики (>60%)
dotnet test apps/server/tests/CatCafe.Server.UnitTests/CatCafe.Server.UnitTests.csproj -c Release --collect:"XPlat Code Coverage" --results-directory TestResults/server-unit
dotnet test apps/cats-brain/tests/CatCafe.CatsBrain.UnitTests/CatCafe.CatsBrain.UnitTests.csproj -c Release --collect:"XPlat Code Coverage" --results-directory TestResults/brain-unit
dotnet test apps/cats-worker/tests/CatCafe.CatsWorker.UnitTests/CatCafe.CatsWorker.UnitTests.csproj -c Release --collect:"XPlat Code Coverage" --results-directory TestResults/worker-unit
pwsh tests/verify-unit-coverage.ps1 -ResultsDir TestResults -MinPercent 60

# Проверка ESLint, unit-тестов Vitest, типов и сборки фронтенда
npm --prefix apps/frontend run lint
npm --prefix apps/frontend test
npm --prefix apps/frontend run build

# Проверка конфигураций Docker Compose (--env-file), Prometheus, RabbitMQ и OTel Collector
pwsh tests/verify-observability-infra.ps1
```

---

## 9. Деплой в Kubernetes / Яндекс Облако и CI/CD

### Пайплайны GitHub Actions (`.github/workflows/`)
- **`server-ci.yml`, `cats-worker-ci.yml`, `cats-brain-ci.yml`, `frontend-ci.yml`** — форматирование / ESLint (`dotnet format --verify-no-changes`, `npm run lint`), сборка (`Release` с `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`), прогон unit-тестов (`.NET` с гейтом покрытия бизнес-логики `>60%` и `vitest run`), интеграционных тестов и проверка сборки Docker-образа соответствующего сервиса на каждый `push` и `pull_request`.
- **`e2e.yml`** — PR/push-валидация: проверка форматирования, сквозной прогон тестов `CatCafe.sln` (включая `CatCafe.E2E.Tests` против реальных контейнеров PostgreSQL и RabbitMQ), проверка порога unit-покрытия бизнес-логики (`>60%`), `verify-observability-infra.ps1`, `kubectl kustomize deployments/k8s`, `docker compose --env-file .env.example config` и линт/тесты/сборка фронтенда.
- **`deploy.yml` (`Deploy and Infrastructure Validation`)** (запускается только при `push` в `main` или вручную через `workflow_dispatch`):
  1. **`validate-infrastructure`**: запускает `dotnet format --verify-no-changes`, `dotnet build -c Release`, полный прогон `dotnet test CatCafe.sln`, `npm run lint && npm test && npm run build`, валидирует `docker compose --env-file .env.example config`, рендерит `kubectl kustomize deployments/k8s` и запускает `verify-observability-infra.ps1`.
  2. **`deploy-to-k3s`**:
     - проверяет наличие всех обязательных секретов в **GitHub Actions Secrets** (без дефолтных фоллбэков);
     - однократно собирает и пушит образы всех 4 сервисов в **GitHub Container Registry (`ghcr.io`)** с тегами `${{ github.sha }}` и `latest`, подставляя точные SHA-теги в бандл манифестов (`06`–`09`);
     - динамически формирует Kubernetes Secret `catcafe-secrets` (`01-secrets.yaml`) и SHA-256 хэш пароля RabbitMQ (`04-rabbitmq.yaml`) из **GitHub Actions Secrets**;
     - передаёт конфиг-бандл `deployments/` по SSH на ВМ в **Яндекс Облаке** и запускает `deployments/k3s/remote-deploy.sh`;
     - на ВМ образы подтягиваются напрямую из `ghcr.io` (`k3s ctr -n k8s.io images pull`), манифесты с `strategy: type: Recreate` применяются и перекатываются строго последовательно, выполняется синхронизация котов и очистка неиспользуемых образов (`k3s crictl rmi --prune`);
     - финальные smoke-checks проверяют публичный Ingress (`/`, `/api/v1/cafe/map`, `/grafana/api/health`) и внутренние кластерные эндпоинты (`/health/ready` и `/metrics` всех сервисов, `rabbitmq:15692/metrics`, `prometheus:9090/prometheus/-/ready`, `jaeger:16686/jaeger`, `kibana:5601/kibana/api/status`).

### Локальное развёртывание в Kubernetes (`minikube` / Docker Desktop K8s)

```bash
# 1. (Для minikube) включить ingress и переключить Docker CLI на демон внутри minikube
# minikube addons enable ingress
# eval $(minikube -p minikube docker-env)

# 2. Собрать образы микросервисов
make k8s-build

# 3. Подготовить секреты и definitions.json из .env / окружения (в deployments/k8s/.rendered/) и применить манифесты Kustomize
cp .env.example .env
make k8s-up

# 4. Проверить статус подов, сервисов, PVC и Ingress в namespace catcafe
make k8s-status
```
