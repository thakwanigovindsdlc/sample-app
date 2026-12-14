# HLD: Customer Self-Service Order Cancellation (PROJ-104)

## 1. System Overview & Flow
1. **Frontend Portal (React)** sends `POST /api/v1/orders/{orderId}/cancel` via **API Gateway (APIM)**.
2. **Order Service (.NET 8 API)** validates order eligibility (`Status == Paid || Processing`), updates status to `CancellationRequested`, and writes an `OrderCancelledEvent` to its Outbox table.
3. **Azure Service Bus** broadcasts `OrderCancelledEvent` to subscribed domain consumers.
4. **Payment Service** processes the refund via Stripe/Razorpay and emits `PaymentRefundedEvent`.
5. **Inventory Service** releases reserved stock and emits `StockReleasedEvent`.
6. **Notification Service** sends the cancellation email to the customer.

## 2. Component Catalog & Impact Radius Check
* **Primary Modified Component:** `OrderService.Api` (Tier-1 Core)
* **Downstream Impacted Components (Radius: 4 services):**
  * `PaymentService.Worker` (New topic subscription)
  * `InventoryService.Worker` (New topic subscription)
  * `NotificationService.Worker` (New email template)
  * `CustomerWebPortal` (New "Cancel Order" modal + status badge)

## 3. Architectural Warnings (Automated Catalog Guardrails)
* ⚠️ **SHARED DATABASE WARNING:** `OrderService.Api` and `ReportingService.Batch` both read/write directly to `OrdersDb.dbo.Orders`. Changing the `Status` enum values without updating `ReportingService` will break nightly reconciliation jobs.
* ⚠️ **IDEMPOTENCY REQUIREMENT:** `PaymentService.Worker` must check `RefundTransactionId` before calling the payment gateway to prevent duplicate refunds on Service Bus retries.

## System Architecture Diagram

```mermaid
flowchart LR
    Portal[Customer Web Portal] -->|POST /cancel| APIM[API Gateway]
    APIM --> OrderAPI[OrderService API]
    OrderAPI -->|Read and Write| OrdersDB[(OrdersDb)]
    Reporting[ReportingService Batch] -.->|Shared DB Warning| OrdersDB
    OrderAPI -->|OrderCancelledEvent| ASB[[Azure Service Bus]]
    ASB --> Payment[PaymentService Worker]
    ASB --> Inventory[InventoryService Worker]
```

## Messaging & Broker Contract (Azure Service Bus)
* **Namespace / SKU:** `sb-ecommerce-prod` (Standard Tier — required for Topics/Subscriptions)
* **Topic Name:** `sbt-orders` (Enable Duplicate Detection: `10 minutes` window using `MessageId`)
* **Subscriptions & Routing Rules:**
  * `sub-payment-cancel` — SQL Filter: `EventType = 'OrderCancelled.v1'` (`MaxDeliveryCount: 10`, Lock Duration: `1 min`)
  * `sub-inventory-cancel` — SQL Filter: `EventType = 'OrderCancelled.v1'` (`MaxDeliveryCount: 10`, Lock Duration: `1 min`)
* **Dead-Letter Queue (DLQ) Strategy:** Poison messages move to `$DeadLetterQueue` after 10 failed retries and trigger an Azure Monitor alert to the On-Call Ops channel.
* **Event JSON Contract (`OrderCancelled.v1`):**
  ```json
  {
    "eventId": "evt_778899",
    "eventType": "OrderCancelled.v1",
    "occurredAtUtc": "2026-12-14T10:30:00Z",
    "data": {
      "orderId": "ord_987",
      "customerId": "cust_12",
      "refundAmount": 1499.00,
      "currency": "INR"
    }
  }
