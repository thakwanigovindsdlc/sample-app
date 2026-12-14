# ADR-014: Asynchronous Event-Driven Order Cancellation vs. Synchronous Orchestration

* **Status:** Proposed (Awaiting Tech Lead Option Selection at Gate-2)
* **Date:** 2026-12-14
* **Jira Story:** PROJ-104 — Customer Self-Service Order Cancellation
* **Deciders:** Tech Lead, Solution Architect

## Context & Problem Statement
Customers need to cancel orders before warehouse shipment. Cancelling an order requires reverting inventory stock, voiding or refunding payment, and sending a confirmation email. Downstream services (Inventory, Payments, Notifications) have varying latency and occasional downtime.

## Vendor & Policy Check (Automated Guardrail)
* **Approved Messaging Stack:** Azure Service Bus (Standard/Premium) — ✅ Compliant with Cloud Architecture Policy v3.2.
* **Prohibited Tools:** RabbitMQ self-hosted clusters or third-party external brokers — ❌ Blocked by vendor policy.

## Options Considered

### Option A: Synchronous REST Orchestration (Order Service calls Inventory & Payment APIs directly)
* **Pros:** Simple to trace in a single HTTP request; immediate UI feedback.
* **Cons:** High coupling; if Payment Gateway times out, the entire cancellation fails or leaves inventory in an inconsistent state.

### Option B: Choreography via Azure Service Bus Events (Recommended)
* **Pros:** Loose coupling; automatic retries with Dead-Letter Queue (DLQ); Order Service responds to the user immediately with `CancellationPending`.
* **Cons:** Eventual consistency; requires idempotency keys on consumers.

## Decision Outcome
* **Selected Option:** `[Pending Gate-2 Approval — Option B Recommended]`
* **Consequences:** Order Service will publish an `OrderCancelledEvent` to Azure Service Bus. Inventory and Payment services must implement idempotent event consumers.
