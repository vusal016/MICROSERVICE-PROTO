# Microservice Platform & Command API 🚀

A .NET 10 microservices sample built around two independent ASP.NET Core Web APIs: `PlatformService` owns platform records, while `CommandsService` stores commands associated with those platforms. The services communicate synchronously through HTTP and gRPC, and asynchronously through RabbitMQ fanout events. Entity Framework Core uses an in-memory database for local development; `PlatformService` is configured to use SQL Server in Production.

---

## 📖 Table of Contents

- [🏛 Architecture Overview](#-architecture-overview)
- [🔥 Key Flow (Showcase Feature)](#-key-flow-showcase-feature)
- [✨ Features](#-features)
- [🏗 Service Boundaries & Data](#-service-boundaries--data)
- [⚙️ Communication & Runtime Behavior](#️-communication--runtime-behavior)
- [🧩 Design Patterns Used](#-design-patterns-used)
- [💻 Technologies Used](#-technologies-used)
- [📂 Project Structure](#-project-structure)
- [🚀 Getting Started](#-getting-started)
- [🛠 Usage & API Endpoints (8 Endpoints)](#-usage--api-endpoints-8-endpoints)
- [✨ About the Author](#-about-the-author)
- [🤝 Contributing](#-contributing)
- [📝 License](#-license)

---

## 🏛 Architecture Overview

`PlatformService` exposes platform endpoints and a gRPC server. `CommandsService` exposes command endpoints and a RabbitMQ subscriber. On startup, the command service requests the platform list over gRPC and seeds its own local platform records. When a platform is created, the platform service attempts an HTTP call to the command service and publishes a `Platform_Published` event to RabbitMQ's `trigger` fanout exchange.

```mermaid
flowchart LR
	Client([Client / HTTP]) --> PlatformApi
	Client --> CommandsApi

	subgraph PlatformService[PlatformService]
		PlatformApi[REST API<br/>/api/platforms]
		PlatformRepo[PlatformRepo]
		PlatformDb[(EF Core AppDbContext<br/>Development: InMemory<br/>Production: SQL Server)]
		GrpcServer[gRPC: GetAllPlatforms]
		EventPublisher[RabbitMQ publisher<br/>trigger fanout exchange]
	end

	subgraph CommandsService[CommandsService]
		CommandsApi[REST API<br/>/api/c/platforms]
		CommandsRepo[CommandRepo]
		CommandsDb[(EF Core AppDbContext<br/>InMemory)]
		GrpcClient[gRPC client]
		EventSubscriber[RabbitMQ background subscriber]
		EventHandler[EventProcessor]
	end

	PlatformApi --> PlatformRepo --> PlatformDb
	PlatformRepo --> GrpcServer
	PlatformApi -->|HTTP POST| CommandsApi
	PlatformApi --> EventPublisher
	EventPublisher -->|Platform_Published| EventSubscriber --> EventHandler --> CommandsRepo
	CommandsRepo --> CommandsDb
	CommandsService -. startup platform sync .-> GrpcClient
	GrpcClient -->|GetAllPlatforms| GrpcServer
```

---

## 🔥 Key Flow (Showcase Feature)

### Platform Creation, gRPC Startup Sync & RabbitMQ Event Delivery

1. **Create a platform** → `POST /api/platforms` maps the request DTO to a `Platform`, stores it through `IPlatformRepo`, and saves the change.
2. **Synchronous HTTP notification** → The platform service posts the returned platform DTO to the configured `CommandService` URL. The command service's `/api/c/platforms` endpoint is currently an inbound-connection test endpoint; it responds successfully but does not persist the posted DTO.
3. **Asynchronous event publication** → The platform service publishes a `PlatformPublishedDto` with event name `Platform_Published` to RabbitMQ's `trigger` fanout exchange.
4. **Event consumption** → `MessageBusSubscriber` creates and binds a queue to the exchange, then passes received messages to `EventProcessor`. For a recognized platform event, the processor maps and stores the platform unless its external platform ID already exists.
5. **Startup synchronization** → When `CommandsService` starts, `PrepDb` calls `PlatformService`'s gRPC `GetAllPlatforms` method and imports platforms missing from its local data store.

---

## ✨ Features

- **Platform Service:** List platforms, retrieve a platform by ID, and create a platform with required `Name`, `Publisher`, and `Cost` fields.
- **Command Service:** List platforms known to the command service, list commands for a platform, retrieve a command by ID, and create a command for an existing platform.
- **Synchronous service communication:** HTTP notification from the platform API and a protobuf-defined gRPC endpoint used for startup synchronization.
- **Asynchronous messaging:** RabbitMQ `fanout` exchange with `Platform_Published` event handling.
- **Persistence configuration:** Platform data uses EF Core InMemory in Development and SQL Server in Production; command-service data uses EF Core InMemory in its current configuration.
- **Seed data:** Platform service seeds .NET, SQL Server Express, and Kubernetes when its database is empty.
- **Container and Kubernetes assets:** Multi-stage Dockerfiles and Kubernetes manifests for both services, SQL Server, RabbitMQ, Services, PVC, and Ingress.
- **OpenAPI document:** Both services register the built-in OpenAPI services and map the OpenAPI document in Development. The code does not configure a Swagger UI.

---

## 🏗 Service Boundaries & Data

This repository is a two-service microservices sample, not a modular monolith. Each service has its own ASP.NET Core host, model classes, `AppDbContext`, repository, DTOs, and AutoMapper profile.

1. **`PlatformService`:** Owns `Platform` (`Id`, `Name`, `Publisher`, `Cost`), its REST API, its gRPC server, and its RabbitMQ publisher. It includes a SQL Server migration for the `Platforms` table.
2. **`CommandsService`:** Owns its local `Platform` representation and `Command` (`HowTo`, `CommandLine`, `PlatformId`) records. Its EF Core model configures the platform-to-commands relationship.
3. **Shared gRPC contract:** Both projects include `platforms.proto`, which defines `GrpcPlatform.GetAllPlatforms`, `GetAllRequest`, and `PlatformResponse`. The platform project generates the server implementation; the command project generates a client.
4. **No shared application library:** HTTP DTOs and service models are defined inside their owning projects. The protobuf definition is the shared synchronous gRPC contract.

---

## ⚙️ Communication & Runtime Behavior

| Concern | Implementation in This Codebase |
|---|---|
| **Platform HTTP API** | `PlatformService.Controllers.PlatformsController` exposes `/api/platforms`. |
| **Command HTTP API** | `CommandsService` exposes `/api/c/platforms` and nested `/commands` routes. |
| **HTTP integration** | `PlatformService` posts a platform DTO to the configured `CommandService` URL. The current receiver endpoint is a connection test and does not save the payload. |
| **gRPC integration** | `CommandsService` calls `GrpcPlatform.GetAllPlatforms` to synchronize platform data during startup. The configured development target is `https://localhost:7055`; the production config targets the in-cluster platform service. |
| **RabbitMQ integration** | Publisher and subscriber declare the `trigger` fanout exchange. The subscriber binds an automatically named queue and processes messages with `autoAck: true`. |
| **Development storage** | `PlatformService` uses the `InMem` EF Core database in Development. `CommandsService` always registers an `InMem` database in its current `Program.cs`. |
| **Production storage** | `PlatformService` selects SQL Server in Production using `ConnectionStrings:PlatformsConn` and attempts to apply EF Core migrations at startup. |
| **Tests** | No test project is included in the current solution. |

---

## 🧩 Design Patterns Used

1. **Microservices:** Platform and command capabilities are hosted and deployed as separate services.
2. **Repository pattern:** `IPlatformRepo` and `ICommandRepo` isolate controller and service logic from EF Core access.
3. **DTO and mapping pattern:** AutoMapper profiles map API payloads and internal models.
4. **Synchronous HTTP integration:** `HttpCommandDataClient` sends platform notifications to the command service.
5. **gRPC request/response:** A protobuf contract supports command-service startup synchronization with the platform service.
6. **Publisher-subscriber messaging:** RabbitMQ fanout events decouple platform creation from command-service event processing.
7. **Startup seeding:** Platform sample records and command-service platform copies are populated during application startup.

---

## 💻 Technologies Used

- **Runtime & Framework:** .NET 10 (`net10.0`), ASP.NET Core Web API
- **Database & ORM:** Entity Framework Core 10, EF Core InMemory, SQL Server provider and migrations for `PlatformService`
- **Synchronous communication:** gRPC (`Grpc.AspNetCore`, `Grpc.Net.Client`, Protocol Buffers)
- **Asynchronous communication:** RabbitMQ (`RabbitMQ.Client`)
- **Object mapping:** AutoMapper 17
- **API description:** ASP.NET Core OpenAPI and Swashbuckle package references
- **Containers & orchestration:** Docker, Kubernetes YAML manifests
- **Central package management:** `Directory.Packages.props`

---

## 📂 Project Structure

```text
MICROSERVICE-PROTO/
├── Directory.Build.props                   # Shared .NET target and compiler settings
├── Directory.Packages.props                # Central package versions
├── MICROSERVICE-PROTO.slnx                 # Solution with both service projects
├── K8S/
│   ├── commands-depl.yaml                  # Commands Deployment and ClusterIP Service
│   ├── ingress-srv.yaml                    # NGINX Ingress routes
│   ├── local-pvc.yaml                      # SQL Server persistent volume claim
│   ├── mssql-plat-depl.yaml                # SQL Server Deployment and Services
│   ├── platforms-depl.yaml                 # Platforms Deployment and ClusterIP Service
│   ├── platforms-np-srv.yaml               # Platforms NodePort Service
│   └── rabbitmq-depl.yaml                  # RabbitMQ Deployment and Services
└── src/Services/
	├── CommandService/CommandsService/
	│   ├── AsyncDataServices/               # RabbitMQ subscriber
	│   ├── Controllers/                     # Platform and command endpoints
	│   ├── Data/                            # DbContext, repository, startup seeding
	│   ├── Dtos/                            # API and event DTOs
	│   ├── EventProcessing/                 # Platform event dispatch and handling
	│   ├── Models/                          # Command and local platform models
	│   ├── Protos/platforms.proto            # gRPC client contract
	│   ├── SyncDataServices/Grpc/            # Platform gRPC client
	│   ├── Dockerfile
	│   └── CommandsService.csproj
	└── PlatformService/PlatformService/
		├── AsyncDataServices/               # RabbitMQ publisher
		├── Controllers/                     # Platform endpoints
		├── Data/                            # DbContext, repository, seeding
		├── Dtos/                             # API and event DTOs
		├── Migrations/                       # SQL Server EF Core migration
		├── Models/                           # Platform model
		├── Protos/platforms.proto             # gRPC server contract
		├── SyncDataServices/                 # HTTP and gRPC services
		├── Dockerfile
		└── PlatformService.csproj
```

---

## 🚀 Getting Started

### 1. Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Docker Desktop or a local RabbitMQ server (RabbitMQ is required for platform event publishing and command-service subscription)
- SQL Server for Production runs; local Development uses the in-memory database for the platform service

### 2. Start RabbitMQ for Local Development

```bash
docker run -d --name microservice-proto-rabbitmq \
  -p 5672:5672 -p 15672:15672 \
  rabbitmq:4.4.2-management
```

The Development appsettings point both services at `localhost:5672`. The RabbitMQ management interface is available at `http://localhost:15672` with the image's default development credentials; do not use default credentials in a production deployment.

### 3. Run the Services

Start `PlatformService` first so its gRPC endpoint is available when `CommandsService` performs its startup synchronization. Run each service in a separate terminal from the repository root:

```bash
dotnet run --project src/Services/PlatformService/PlatformService/PlatformService.csproj --launch-profile https
```

```bash
dotnet run --project src/Services/CommandService/CommandsService/CommandsService.csproj --launch-profile https
```

The checked-in Development settings configure the platform HTTP/gRPC endpoints and local RabbitMQ addresses. In Development, the platform service uses an in-memory database and seeds sample records.

For Production, configure `ConnectionStrings:PlatformsConn` for SQL Server and set the service connection values (`RabbitMQHost`, `RabbitMQPort`, `CommandService`, and `GrpcPlatform`) through the deployment environment. Use Kubernetes Secrets or another secrets manager for credentials; do not commit passwords.

### 4. Build

```bash
dotnet build MICROSERVICE-PROTO.slnx --configuration Release
```

The solution currently contains the two service projects and no test project.

### 5. Deploy the Kubernetes Manifests (Optional)

The YAML files under `K8S/` describe the application services, SQL Server, RabbitMQ, storage claim, NodePort, and NGINX Ingress. Create the `mssql` secret expected by `mssql-plat-depl.yaml` before applying the manifests, then apply them to a configured cluster:

```bash
kubectl create secret generic mssql --from-literal=SA_PASSWORD="<strong-password>"
kubectl apply -f K8S/
```

The Ingress manifest uses the host `acme.com`; configure DNS or a local hosts entry and an NGINX Ingress Controller if you plan to access it through that hostname.

---

## 🛠 Usage & API Endpoints (8 Endpoints)

### Complete Endpoint Reference

| Service / Controller | Method | Route | Behavior |
|---|---|---|---|
| **Platform — Platforms** | `GET` | `/api/platforms` | List platforms |
| | `GET` | `/api/platforms/{id}` | Get a platform; `404` when not found |
| | `POST` | `/api/platforms` | Create a platform, then attempt HTTP notification and RabbitMQ event publication |
| **Commands — Platforms** | `GET` | `/api/c/platforms` | List platforms in the command service |
| | `POST` | `/api/c/platforms` | Inbound connectivity test; does not persist the submitted body |
| **Commands — Commands** | `GET` | `/api/c/platforms/{platformId}/commands` | List commands for a platform |
| | `GET` | `/api/c/platforms/{platformId}/commands/{commandId}` | Get a command; `404` when platform or command is not found |
| | `POST` | `/api/c/platforms/{platformId}/commands` | Create a command for an existing platform |

### Example API Calls

**1. Create a Platform**

```http
POST /api/platforms
Content-Type: application/json

{
  "name": "Kubernetes",
  "publisher": "Cloud Native Computing Foundation",
  "cost": "Free"
}
```

**2. List Platforms**

```http
GET /api/platforms
Accept: application/json
```

**3. Create a Command for a Platform**

```http
POST /api/c/platforms/1/commands
Content-Type: application/json

{
  "howTo": "Create a Kubernetes deployment",
  "commandLine": "kubectl apply -f deployment.yaml"
}
```

**4. List Commands for a Platform**

```http
GET /api/c/platforms/1/commands
Accept: application/json
```

---

## ✨ About the Author

Repository: [vusal016/MICROSERVICE-PROTO](https://github.com/vusal016/MICROSERVICE-PROTO).

---

## 🤝 Contributing

Contributions are welcome. Before opening a pull request:

1. Create a feature branch.
2. Keep changes within the relevant service and update this README when behavior or configuration changes.
3. Build the solution with `dotnet build MICROSERVICE-PROTO.slnx`.
4. Include focused tests when adding behavior; the repository does not currently contain a test project.

---

## 📝 License

No `LICENSE` file is currently present in this repository. Add an appropriate license before redistributing the project.
