# LLD: Order Service Cancellation Endpoint & Outbox Publisher (PROJ-104)

* **Jira Story:** PROJ-104 — Customer Self-Service Order Cancellation
* **Related HLD:** HLD-PROJ-104-order-cancellation.md
* **Related ADR:** ADR-014-order-cancellation-pattern.md
* **Target Component:** `OrderService.Api` (.NET 8)

---

## 1. API Contract (`OrderService.Api`)

* **Endpoint:** `POST /api/v1/orders/{orderId}/cancel`
* **Headers:**
  * `Authorization: Bearer <JWT>`
  * `Idempotency-Key: <UUID>`
* **Request Body:**
  ```json
  {
    "reasonCode": "CHANGED_MIND",
    "comments": "Ordered the wrong size"
  }
  ```
* **Responses:**
  * **`202 Accepted`:**
    ```json
    {
      "orderId": "ord_987",
      "status": "CancellationRequested",
      "estimatedRefundDays": 5
    }
    ```
  * **`409 Conflict`:**
    ```json
    {
      "error": "ORDER_ALREADY_SHIPPED",
      "message": "Orders in Shipped status cannot be cancelled."
    }
    ```

---

## 2. Database Schema Changes (`OrdersDb`)

### Table `dbo.Orders`
Add cancellation tracking columns:
* `CancelledAtUtc DATETIME2 NULL`
* `CancellationReason VARCHAR(50) NULL`

### Table `dbo.OutboxMessages`
Insert event row inside the same SQL transaction as the `Orders` status update:
* **`EventType`:** `"OrderCancelled.v1"`
* **`Payload`:**
  ```json
  {
    "orderId": "ord_987",
    "customerId": "cust_12",
    "refundAmount": 1499.00,
    "currency": "INR"
  }
  ```

---

## 3. Service & Domain Logic (`CancelOrderCommandHandler.cs`)

1. Fetch the `Order` aggregate with `WITH (UPDLOCK)` to prevent concurrent shipment race conditions.
2. Call `order.RequestCancellation(command.ReasonCode, _clock.UtcNow)`.
   * Domain rule throws `DomainException` if `order.Status` is not in `[Confirmed, Processing]`.
3. Persist the updated `Order` entity and `OutboxMessage` via `IUnitOfWork.SaveChangesAsync()`.
4. Background `OutboxProcessor` publishes `OrderCancelled.v1` to Azure Service Bus topic `sbt-orders`.

---

## 4. Unit & Integration Test Cases

* `CancelOrder_WhenStatusIsProcessing_SetsCancellationRequestedAndWritesOutbox`
* `CancelOrder_WhenStatusIsShipped_ThrowsOrderAlreadyShippedConflict`
* `CancelOrder_WhenDuplicateIdempotencyKey_ReturnsCached202WithoutDuplicateEvent`

## 1. HLD System Architecture Diagram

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

## LLD Sequence Flow Diagram

```mermaid
sequenceDiagram
    autonumber
    actor Customer
    participant Portal as Web Portal
    participant OrderAPI as OrderService API
    participant DB as OrdersDb SQL
    participant Bus as Azure Service Bus
    participant Pay as PaymentService
    participant Inv as InventoryService

    Customer->>Portal: Click Cancel Order
    Portal->>OrderAPI: POST /api/v1/orders/{id}/cancel
    OrderAPI->>DB: Begin TX Lock and Check Status
    alt Order Already Shipped
        DB-->>OrderAPI: Status = Shipped
        OrderAPI-->>Portal: 409 Conflict Cannot Cancel
    else Eligible for Cancellation
        OrderAPI->>DB: Update Status + Insert Outbox Row and Commit
        OrderAPI-->>Portal: 202 Accepted CancellationRequested
        DB--)Bus: Outbox Relay publishes OrderCancelledEvent
        par Parallel Consumers
            Bus->>Pay: Consume OrderCancelledEvent and Refund
        and
            Bus->>Inv: Consume OrderCancelledEvent and Release Stock
        end
    end
```
