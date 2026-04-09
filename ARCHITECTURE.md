# Part 2 — Production Architecture Sketch

## System Architecture Diagram

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│                              CLIENTS                                            │
│   Parent Mobile App / Parent Web Portal                                         │
└──────────────────────────────┬──────────────────────────────────────────────────┘
                               │ HTTPS (JWT Bearer)
                               ▼
┌─────────────────────────────────────────────────────────────────────────────────┐
│                         API GATEWAY / BFF                                        │
│  ┌─────────────────┐  ┌──────────────────┐  ┌─────────────────────────┐         │
│  │ Rate Limiting    │  │ Auth (JWT/OAuth2) │  │ Idempotency Middleware │         │
│  │ (per-client)     │  │ Claims → ParentId │  │ Redis-backed, 24h TTL │         │
│  └─────────────────┘  └──────────────────┘  └─────────────────────────┘         │
└──────────────────────────────┬──────────────────────────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────────────────────────┐
│                      ORDERING SERVICE (this API)                                │
│                                                                                 │
│  ┌──────────────┐     ┌────────────────────┐     ┌────────────────────┐         │
│  │  Controller   │────▶│  MediatR Pipeline   │────▶│  Command Handler   │        │
│  │  (thin)       │     │  - Validation        │     │  - Business rules  │        │
│  │              │     │  - Logging           │     │  - Orchestration   │        │
│  └──────────────┘     └────────────────────┘     └────────┬───────────┘         │
│                                                           │                     │
│  ┌────────────────────────────────────────────────────────┼─────────────────┐   │
│  │                    DOMAIN LAYER                        │                  │   │
│  │  Parent (wallet)  Student (allergens)  Canteen (cutoff)│                  │   │
│  │  Order  MenuItem  DailyStock                           │                  │   │
│  └────────────────────────────────────────────────────────┼─────────────────┘   │
│                                                           │                     │
│  ┌────────────────────────────────────────────────────────▼─────────────────┐   │
│  │                 PERSISTENCE (EF Core + PostgreSQL)                        │   │
│  │                                                                           │   │
│  │  ┌─────────────────┐  ┌──────────────────┐  ┌──────────────────┐         │   │
│  │  │  Orders table    │  │  Outbox table     │  │  Idempotency     │         │   │
│  │  │  + OrderItems    │  │  (OrderConfirmed  │  │  Records table   │         │   │
│  │  │  + DailyStock    │  │   events)         │  │  (unique key)    │         │   │
│  │  └─────────────────┘  └──────────────────┘  └──────────────────┘         │   │
│  │                                                                           │   │
│  │  All writes in a single transaction:                                      │   │
│  │  BEGIN → Insert Order → Debit Wallet → Update Stock → Insert Outbox → COMMIT │
│  └───────────────────────────────────────────────────────────────────────────┘   │
│                                                                                 │
│  ┌───────────────────────────────────────────────────────────────────────────┐   │
│  │              BACKGROUND DISPATCHER (Outbox Processor)                     │   │
│  │  Polls Outbox table → Publishes to Message Bus → Marks as dispatched      │   │
│  └──────────────────────────────────┬────────────────────────────────────────┘   │
└─────────────────────────────────────┼───────────────────────────────────────────┘
                                      │
                                      ▼
┌─────────────────────────────────────────────────────────────────────────────────┐
│                        MESSAGE BUS (RabbitMQ / Azure Service Bus)                │
│                                                                                 │
│   Topic: order.confirmed      Topic: order.cancelled      Topic: order.refunded │
└──────┬────────────────────────────┬───────────────────────────────┬──────────────┘
       │                            │                               │
       ▼                            ▼                               ▼
┌──────────────┐          ┌──────────────────┐          ┌───────────────────┐
│  POS/Canteen │          │  Notification     │          │  Payment/Refund   │
│  Integration │          │  Service          │          │  Service          │
│  Service     │          │  (push to parent) │          │  (wallet topup)   │
└──────────────┘          └──────────────────┘          └───────────────────┘
```

## Key Architectural Decisions

### Idempotency
- **Where:** API Gateway middleware (Redis) + DB-level unique constraint on `IdempotencyKey`
- **How:** Redis check first (fast path). If miss, proceed with order creation. Store result in Redis with 24h TTL. DB unique index as fallback safety net.
- **Why two layers:** Redis handles the common case (fast, no DB hit). DB constraint prevents race conditions if Redis is unavailable.

### Validation & Consistency
- **Input validation:** FluentValidation in MediatR pipeline (format, required fields)
- **Business rules:** Domain layer (cut-off, stock, wallet, allergens) — enforced in command handler
- **Data consistency:** Single DB transaction wrapping order + wallet + stock + outbox. Optimistic concurrency via version columns on Parent and DailyStock.

### Cut-off Configuration & Time Zones
- **Storage:** Cut-off times stored as `TimeOnly` per canteen, paired with an IANA time zone identifier (e.g., `Australia/Sydney`)
- **Evaluation:** Use NodaTime to convert `SystemClock.Instance.GetCurrentInstant()` to the canteen's local time zone before comparing against cut-off
- **DST handling:** NodaTime handles daylight saving transitions correctly (AEST/AEDT)
- **Configuration:** Canteen administrators set cut-off per day-of-week via admin API. Changes take effect for future fulfilment dates only.

### Rollbacks & Refunds
- **Order cancellation:** Transitions order to `Cancelled`, credits wallet, restores DailyStock — all in one transaction
- **Refund flow:** `OrderCancelled` event published via outbox → Payment Service processes refund if real payment gateway is involved
- **Partial refunds:** Future enhancement — would require line-item-level cancellation and pro-rata wallet credit

### Outbox Pattern
- **Purpose:** Guarantees at-least-once delivery of domain events without distributed transactions
- **Flow:** `INSERT INTO Outbox` within the same transaction as the order. Background worker polls, publishes to message bus, marks as dispatched.
- **Failure handling:** Idempotent consumers on the receiving end. Messages include the order's idempotency key for deduplication.

### POS/Canteen Integration
- **Boundary:** Subscribes to `order.confirmed` topic. Transforms to POS-specific format and pushes via POS vendor API.
- **Decoupled:** Canteen system failures don't block order creation. Orders are eventually consistent with the POS display.
