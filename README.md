# Retail POS: Microservices & Store Management System

A distributed Point of Sale (POS) ecosystem built with **.NET 10**, **Angular**, and **RabbitMQ**. This project demonstrates a scalable microservices architecture, implementing an API Gateway, Event-Driven synchronization, and Domain-Driven Design (DDD) principles.

## 🏗 Architecture Overview

The system is decomposed into specialized services to ensure independent scalability and data sovereignty:

* **API Gateway (Ocelot):** Centralized entry point for request routing, JWT validation, and Correlation ID propagation for distributed tracing.
* **Auth Service:** Manages Identity, RBAC, store assignments, and secure sessions using Refresh Tokens and RSA-signed JWTs.
* **Catalog Service:** Handles product lifecycles, category hierarchies, and price history foundations.
* **Billing Service:** The core transactional engine managing bill aggregates, multi-modal payments, and receipt generation.
* **Admin Service:** Manages back-office operations, including inventory reservations, automated stock deductions, and low-stock alerts.
* **Angular SPA:** A responsive dashboard for real-time billing and store management.

---

## 📩 RabbitMQ Integration & Infrastructure

The system uses a shared messaging infrastructure to ensure reliable, asynchronous communication between services. Each service utilizes a strongly typed `RabbitMQSettings` configuration (in `src/Shared/RetailPOS.Shared`) to bind to a unified exchange.

### Configuration
Every service calls `builder.Services.AddRabbitMQ(builder.Configuration)` to register a shared `IRabbitMQConnectionManager` and `IRabbitMQPublisher`.

```json
{
  "RabbitMQ": {
    "HostName": "localhost",
    "UserName": "guest",
    "Password": "guest",
    "Port": 5672,
    "Exchange": "retailpos.events"
  }
}
```

### Event Flow Visualization
The following flow illustrates how a transaction in the Billing domain triggers downstream actions in Inventory and Catalog:

1.  **Billing Service**
    * Publishes `BillCreatedEvent` (line items + totals).
    * **Routing key:** `billing.bill.created`
2.  **Admin Service (`RabbitMQConsumerService`)**
    * Consumes from `admin.inventory.queue`.
    * Calls `InventoryService.DeductStockAsync` based on event data.
    * If stock falls below reorder levels, it publishes a `LowStockTriggeredEvent`.
    * **Routing key:** `inventory.low-stock.triggered`
3.  **Catalog Service (`LowStockRabbitMQConsumerService`)**
    * Consumes from `catalog.lowstock.queue`.
    * Updates product metadata (`IsLowStockAlerted`) via `LowStockService` for real-time UI updates.

---

## 🛠 Local Setup & Execution

### 1. Database Initialization
The system follows a **Database-per-Service** pattern. Create four SQL Server 2022 databases: `POS_AuthDB`, `POS_CatalogDB`, `POS_BillingDB`, and `POS_AdminDB`.

Apply EF Core migrations for each service:
```bash
dotnet ef database update --project src/Services/RetailPOS.AuthService
dotnet ef database update --project src/Services/RetailPOS.CatalogService
dotnet ef database update --project src/Services/RetailPOS.BillingService
dotnet ef database update --project src/Services/RetailPOS.AdminService
```

### 2. Security Setup
The services require **RSA Asymmetric Keys** for secure communication:
* Place `private.pem` strictly in the `keys/` folder of the **Auth Service**.
* Place `public.pem` in the `keys/` folder of the **Gateway** and **all other services**.

### 3. Run Order
Open separate terminals and execute the following:
1.  **Microservices:** Run Auth, Catalog, Billing, and Admin projects.
2.  **Gateway:** `dotnet run --project src/Gateway/RetailPOS.Gateway`
3.  **Frontend:** `npm install` and `npm start` inside `retail-pos-app`.

---

## 🧪 Testing & Notes
* **Testing:** Comprehensive NUnit test projects are located in the `tests/` directory.
* **SDK Version:** This solution is scaffolded on **.NET 10**. If your environment requires .NET 8, the project is designed for an easy downgrade pass.
* **Extensibility:** Reporting and Dashboard endpoints are currently lightweight placeholders to demonstrate architectural boundaries; logic can be deepened within each module.
