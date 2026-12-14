# DistroFlow

Ordering, stock, credit and payments for small FMCG distributors. A multi-tenant B2B SaaS built with ASP.NET Core 10, EF Core, PostgreSQL and React.

![API CI](https://github.com/navaneeth06/DistroFlow/actions/workflows/dotnet.yml/badge.svg)
![Web CI](https://github.com/navaneeth06/DistroFlow/actions/workflows/web.yml/badge.svg)

> **Status:** portfolio project, in active development. The backend for ordering, stock, order lifecycle, invoices, payments and reports is done and tested. Screens for payments and reports are next; see [Roadmap](#roadmap).

## Contents

- [The problem](#the-problem)
- [What it does](#what-it-does)
- [How an order flows](#how-an-order-flows)
- [Engineering highlights](#engineering-highlights)
- [Architecture](#architecture)
- [Tech stack](#tech-stack)
- [Getting started](#getting-started)
- [Testing](#testing)
- [API overview](#api-overview)
- [Roadmap](#roadmap)
- [Out of scope](#out-of-scope)

## The problem

A small distributor supplies dozens of shops. Orders arrive by phone and WhatsApp, which leads to wrong prices, forgotten offers, stock promised twice, shops running past their credit limit, and nobody knowing who owes what.

DistroFlow gives the distributor one system for all of this:

- **Pricing:** each shop's own price list and offers.
- **Credit:** checked before an order is accepted.
- **Stock:** reserved safely, even when orders arrive at the same moment.
- **After the order:** tracked through approval, dispatch, invoicing and payment.

**One tenant = one distributor.** Shops (retailers) are records owned by a distributor. They have no login. A retailer orders from a **secure link** the distributor sends over WhatsApp or SMS.

## What it does

| Area | What works today |
|---|---|
| **Accounts and roles** | Distributor sign-up, employee invites by email, five roles, deactivate and reactivate employees |
| **Catalogue** | Products with brand, category and photo; trigram search; filters with counts (like an online store) |
| **Pricing** | Price lists per retailer; offers: *Buy X get Y free* and *volume discount* (the best single offer wins) |
| **Retailers** | Credit limit (set by an Approver only), payment terms, revocable ordering link |
| **Ordering** | Staff place orders for a retailer; retailers order from their link on a phone. Both use the same pricing, credit and stock rules |
| **Stock** | On hand, reserved and available per product, reserved atomically when an order is placed |
| **Order lifecycle** | Placed → Approved → Dispatched → Delivered, or Cancelled before dispatch. Each step is limited to the role that does it |
| **Invoices** | Created automatically on dispatch, with gapless numbers per distributor and a due date from the retailer's payment terms |
| **Payments** | Recorded on account per retailer; outstanding, overdue and available credit are computed |
| **Reports** | Outstanding by retailer, and sales by product for a date range in the distributor's time zone |
| **Branding** | The distributor's logo appears in the staff app and the retailer's shop |

### Roles

| Role | Can do |
|---|---|
| Administrator | Everything: employees, catalogue, price lists, offers, stock, settings |
| Sales Staff | Retailers, ordering links, placing orders |
| Approver | Credit limits, approving and cancelling orders |
| Dispatch Staff | Dispatching and delivering orders |
| Accounts Staff | Recording payments, reports |

Every endpoint has an explicit role or policy. The fallback policy only lets employees in, so a retailer's link token can never reach staff endpoints.

## How an order flows

```mermaid
flowchart TD
    A[Order from staff or from the retailer's link] --> B[Server prices every line from the retailer's price list and offers]
    B --> C{Outstanding + order total over the credit limit?}
    C -- yes --> X[409: rejected, nothing saved]
    C -- no --> D{Enough available stock for every line?}
    D -- no --> Y[409: rejected, all reservations rolled back]
    D -- yes --> E[Placed: stock reserved, gapless order number]
    E -- Approver --> F[Approved]
    E -- Approver --> Z[Cancelled: reserved stock released]
    F -- Approver --> Z
    F -- Dispatch Staff --> G[Dispatched: stock deducted + invoice issued]
    G -- Dispatch Staff --> H[Delivered]
    G --> I[Payments reduce the retailer's outstanding]
```

## Engineering highlights

These are the parts the project is built to get right. Each one has an integration test against a real PostgreSQL database.

### Multi-tenancy that fails closed
- Every tenant-owned table has a `TenantId`, and **every query is filtered by an EF Core global query filter**. No one has to remember a `Where`. ([AppDbContext.cs](src/DistroFlow.Infrastructure/Persistence/AppDbContext.cs))
- The tenant comes **only from the JWT claim**, never from the body, route or headers. With no tenant, filtered queries return nothing.
- The one documented exception is the login lookup. A test asserts that every entity with a `TenantId` has a filter, and every feature has a "distributor A can't see B's data" test.

### Stock can't be oversold under concurrency
- Reserving stock is one atomic conditional `UPDATE … SET reserved = reserved + n WHERE on_hand - reserved >= n`. The check and the change happen in a single statement. ([ProductRepository.cs](src/DistroFlow.Infrastructure/Repositories/ProductRepository.cs))
- Lines are reserved in a fixed product order, so two orders can't deadlock. A check constraint `0 <= reserved <= on_hand` backs it up in the database.
- **Proof:** with 5 in stock, 10 orders sent at the same moment give exactly 5 successes and 5 × 409. With a naive read-check-write version, the same test accepts all 10. ([StockReservationTests.cs](tests/DistroFlow.IntegrationTests/Controllers/StockReservationTests.cs))

### Credit limit with no race
- Orders for the same retailer **lock the retailer row** (`SELECT … FOR UPDATE`) during the credit check. Two simultaneous orders can't both fit into the same remaining credit.
- Outstanding is **computed, never stored**: open orders not yet invoiced + invoices − payments. There's no running balance to drift or race on. ([RetailerBalance.cs](src/DistroFlow.Domain/Billing/RetailerBalance.cs))

### Order state machine with optimistic concurrency
- Allowed moves live in one table inside the `Order` entity. Status has a private setter, so no controller can set it freely. ([Order.cs](src/DistroFlow.Domain/Entities/Order.cs))
- The order row uses PostgreSQL's `xmin` as a row version. If two staff cancel the same order at once, exactly one wins and the other gets 409. So stock is released **once**. With the row version removed, the test sees stock released twice. ([OrderLifecycleTests.cs](tests/DistroFlow.IntegrationTests/Controllers/OrderLifecycleTests.cs))
- Dispatch updates the status, deducts stock and issues the invoice in **one transaction**.

### Gapless document numbers
- Order and invoice numbers come from `UPDATE tenants SET last_number = last_number + 1 … RETURNING`, inside the transaction. A rollback gives the number back.
- 10 concurrent dispatches get INV-000001 to INV-000010 with no gaps.
- Each invoice stores its full number, so renaming the prefix later never changes an issued invoice.

### Retailer ordering links
- Each link has a random token. **Only its SHA-256 hash is stored**, and creating a new link revokes the old one.
- Opening a link exchanges it for a short-lived, retailer-scoped JWT. It can only use `/shop` endpoints and only sees that retailer's prices.

### Background work where it belongs
- Invitation emails go through a bounded `Channel<T>` read by a `BackgroundService`. The request returns immediately, and a failing mail server can't slow the API.
- Orders, stock and payments stay synchronous on purpose, so the caller gets a real 201 or 409.

### Correct money, time and input
- Money:
  - `decimal` only, stored as `numeric(18,2)`, with check constraints on totals.
  - Prices and offers are **snapshotted on each order line**, so later price changes never alter an order.
  - All prices are calculated on the server; client totals are never trusted.
- Time:
  - Instants are stored in UTC.
  - Date-range reports convert "a day" using the distributor's own time zone. In India, 5 Dec starts at 4 Dec 18:30 UTC.
- Input and errors:
  - Validation happens at the API boundary; business rules live in the domain.
  - Errors come back as RFC 7807 ProblemDetails.
  - Image uploads are checked by magic bytes, with a size limit and random file names.

## Architecture

A layered ("clean") modular monolith. Dependencies point inwards only:

```
Api  →  Application  →  Domain
Infrastructure  →  Application, Domain
```

| Project | Contains |
|---|---|
| `DistroFlow.Domain` | Entities and business rules (pricing, offers, order state machine, balance). No EF Core, no ASP.NET |
| `DistroFlow.Application` | Use-case services, DTOs and validation, repository and service interfaces, `Result<T>` errors |
| `DistroFlow.Infrastructure` | EF Core `DbContext`, configurations, migrations, repositories, Identity, JWT, SMTP, file storage, email queue |
| `DistroFlow.Api` | Controllers, auth policies, rate limiting, ProblemDetails, Serilog, health checks |
| `web/` | React + TypeScript staff app and mobile-first retailer shop |

```
src/
  DistroFlow.Domain/            Entities/, Pricing/, Billing/
  DistroFlow.Application/       Services/, DTOs/, Interfaces/, Errors/, Common/
  DistroFlow.Infrastructure/    Persistence/ (DbContext, Configurations/, Migrations/), Repositories/, Identity/, Email/
  DistroFlow.Api/               Controllers/, Extensions/, Program.cs
tests/
  DistroFlow.UnitTests/         domain rules and helpers
  DistroFlow.IntegrationTests/  API + real PostgreSQL via Testcontainers
web/                            React + TypeScript (Vite)
docs/interview-notes.md         design decisions as Q&A
```

## Tech stack

| Layer | Technology |
|---|---|
| Backend | .NET 10, C# 14, ASP.NET Core Web API |
| Data | EF Core 10, PostgreSQL 18 (Npgsql), `pg_trgm` for search; UUID keys everywhere |
| Auth | ASP.NET Core Identity, JWT bearer, role-based authorization, rate-limited login |
| Frontend | React 19, TypeScript, React Router, Vite, handwritten CSS |
| Testing | xUnit, Testcontainers (real PostgreSQL), Vitest |
| Ops | Docker Compose (PostgreSQL + Mailpit), GitHub Actions, Serilog, health checks, OpenAPI |

## Getting started

### Prerequisites
.NET 10 SDK, Docker, Node.js 20+.

### 1. Start PostgreSQL and the local mail catcher
```bash
cp .env.example .env          # set POSTGRES_PASSWORD
docker compose up -d          # PostgreSQL on localhost:5433, Mailpit UI on http://localhost:8025
```

### 2. Set the API's secrets (user-secrets, never committed)
```bash
cd src/DistroFlow.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5433;Database=distroflow_dev;Username=distroflow;Password=<your POSTGRES_PASSWORD>"
dotnet user-secrets set "Jwt:SigningKey" "<at least 32 random characters>"
cd ../..
```

### 3. Create the database and run the API
```bash
dotnet ef database update -p src/DistroFlow.Infrastructure -s src/DistroFlow.Api
dotnet run --project src/DistroFlow.Api      # http://localhost:5035
```

### 4. Run the web app
```bash
cd web
npm install
npm run dev                                  # http://localhost:5173 (proxies /api to the API)
```

### 5. Create your first distributor
There's no sign-up screen yet, so register through the API, then log in at http://localhost:5173:
```bash
curl -X POST http://localhost:5035/api/v1/auth/register \
  -H "Content-Type: application/json" \
  -d '{"businessName":"Demo Traders","ownerFullName":"Owner","email":"owner@demo.test","password":"Demo@12345"}'
```
The person who registers becomes the Administrator. Invite other employees from the Employees screen; their emails show up in Mailpit.

## Testing

```bash
dotnet test                 # unit + integration (Docker must be running)
cd web && npm test          # frontend unit tests
```

- **133 unit tests:** pricing and offers, order totals, the state machine, invoices, balance and overdue rules, tokens, time zones.
- **313 integration tests:** HTTP requests against the real API and a throwaway PostgreSQL container. They cover:
  - every role allowed and forbidden on each endpoint
  - tenant isolation for every feature
  - validation errors
  - the concurrency cases:

| Test | Proves |
|---|---|
| `Concurrent_orders_cannot_oversell` | 10 parallel orders for 5 units: exactly 5 succeed |
| `Concurrent_orders_cannot_overspend_the_credit_limit` | Parallel orders from one retailer can't jointly exceed the limit |
| `Concurrent_cancels_give_stock_back_only_once` | 5 parallel cancels: 1 succeeds, stock released once |
| `Concurrent_dispatches_get_unique_consecutive_invoice_numbers` | 10 parallel dispatches: INV-000001 to 000010, no gaps |
| `Concurrent_orders_get_unique_consecutive_numbers` | Gapless order numbers under load |

CI runs the .NET build and tests, and the web lint, tests and build, on every push.

## API overview

All endpoints are under `/api/v1`. Records are deactivated, never deleted. The OpenAPI document is at `/openapi/v1.json` in Development; health checks at `/health/live` and `/health/ready`.

| Resource | Endpoints |
|---|---|
| Auth | `POST auth/register`, `auth/login`, `auth/set-password` |
| Employees | list, invite, update, `PUT {id}/roles`, `POST {id}/deactivate \| reactivate \| resend-invite` |
| Products | list with search and filters, create, update, `GET facets`, `POST {id}/activate \| deactivate`, `PUT {id}/stock`, `PUT/DELETE {id}/image` |
| Price lists, offers | list, create, update, `PUT/DELETE price-lists/{id}/items/{productId}` |
| Retailers | list, create, update, `PUT {id}/credit-limit`, `POST/DELETE {id}/order-link`, `GET {id}/balance`, `GET {id}/catalogue` |
| Orders | `GET`, `POST`, `POST {id}/approve \| cancel \| dispatch \| deliver` |
| Invoices | `GET`, `GET {id}` (read-only: dispatch creates them) |
| Payments | `GET`, `POST` |
| Reports | `GET reports/outstanding`, `GET reports/sales?from=&to=` |
| Retailer shop | `POST shop/session` (link → retailer token), `GET shop/products`, `POST shop/orders` |
| Tenant | `GET/PUT tenant`, `PUT/DELETE tenant/logo` |

## Roadmap

| # | Step | Status |
|---|---|---|
| 1 | Skeleton: solution, Docker, CI, Serilog | ✅ |
| 2 | Login, employees, roles | ✅ |
| 3 | Catalogue, price lists, offers, retailers | ✅ |
| 4 | Place order with credit check, retailer ordering link | ✅ |
| 5 | Frontend: staff app and retailer shop, search, cart, images, logo | ✅ |
| 6 | Stock reservation (concurrency-safe) | ✅ |
| 7 | Order lifecycle (state machine, `xmin` concurrency) | ✅ |
| 8 | Invoices, payments, reports | ✅ API · ⏳ screens |
| 9 | Polish: deploy (Dockerfile, persisted Data Protection keys, forwarded headers), sign-up screen | ⏳ |

## Out of scope

- GST/tax filing and e-invoicing, invoice PDFs
- Payment gateways, WhatsApp API integration
- Returns and credit notes, partial dispatch
- Multiple warehouses
- Retailer accounts or dashboards

DistroFlow is a portfolio project. It makes no claims about production scale beyond what its tests demonstrate.

## Author

Navaneeth T
