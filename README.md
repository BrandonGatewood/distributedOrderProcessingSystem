Distributed Order Processing System

A distributed order processing system built with .NET and RabbitMQ, exploring microservices architecture, event-driven communication, and reliable asynchronous messaging.

The system consists of independent services that communicate through a message broker to coordinate order processing workflows. Each service manages its own data and responsibilities, with PostgreSQL providing persistent storage.

Tech Stack

* Language: C#
* Framework: .NET 10
* ORM: Entity Framework Core
* Message Broker: RabbitMQ
* Database: PostgreSQL
* Containerization: Docker

⸻

Architecture

The system follows an event-driven microservices architecture. Services communicate asynchronously through events published to RabbitMQ rather than directly depending on one another.

Each service maintains its own database and is responsible for its respective business operations.

flowchart LR
    Client --> OrderService
    OrderService <--> RabbitMQ
    RabbitMQ <--> InventoryService

Services

Order Service

Responsible for order creation, persistence, and order lifecycle management.

Responsibilities:

* Accept order creation requests.
* Create and persist orders.
* Generate and publish OrderCreatedEvent.
* Consume InventoryProcessedEvent.
* Update order status based on inventory processing results.

Example OrderCreatedEvent:

{
    "UserId": "8b3f1d7e-6a9a-4d9f-bb8f-8c6b8f4c2e11",
    "OrderId": "9j3d1z7q-6a9a-4d9f-ba7f-8c6c8f4c2e22",
    "Items": [
        {
            "productId": "2a5c9e8f-7c41-4e2a-9b52-4d1e8c3f9012",
            "unitPrice": 89.99,
            "quantity": 1
        },
        {
            "productId": "6f9e2b44-3a1d-4c6b-a6d7-5e8f90123456",
            "unitPrice": 29.99,
            "quantity": 2
        }
    ]
}

Inventory Service

Responsible for inventory availability checks and stock reservations.

Responsibilities:

* Consume OrderCreatedEvent.
* Verify product availability.
* Reserve inventory when sufficient stock is available.
* Publish InventoryProcessedEvent indicating the processing result.

Example InventoryProcessedEvent:

Successful inventory processing:

{
    "UserId": "8b3f1d7e-6a9a-4d9f-bb8f-8c6b8f4c2e11",
    "OrderId": "9j3d1z7q-6a9a-4d9f-ba7f-8c6c8f4c2e22",
    "Status": "Completed"
}

Failed inventory processing:

{
    "UserId": "8b3f1d7e-6a9a-4d9f-bb8f-8c6b8f4c2e11",
    "OrderId": "9j3d1z7q-6a9a-4d9f-ba7f-8c6c8f4c2e22",
    "Status": "Failed"
}

⸻

Order Processing Workflow

1. A client submits an order creation request.
2. The Order Service creates an order with an initial Pending status.
3. The Order Service persists the order and prepares an OrderCreatedEvent.
4. The event is published to RabbitMQ.
5. The Inventory Service consumes the event and checks product availability.
6. The Inventory Service reserves available inventory and publishes an InventoryProcessedEvent.
7. The Order Service consumes the resulting event and updates the order status.

Order processing is asynchronous. An order can be created successfully before inventory processing has completed.

⸻

Reliability & Fault Tolerance

The system incorporates messaging patterns designed to improve reliability, prevent duplicate processing, and maintain consistency across distributed services.

Transactional Outbox Pattern

The Transactional Outbox pattern addresses the dual-write problem that occurs when an application needs to update its database and publish a message to a broker.

When an order is created, the Order Service persists both the order and its corresponding outbox message within the same database transaction.

A background worker periodically retrieves unpublished messages from the outbox and publishes them to RabbitMQ.

This ensures that an event is not lost if the application successfully saves an order but encounters a failure before publishing its corresponding message.

Inbox Pattern

The Inbox pattern provides idempotent message consumption by tracking previously processed messages.

When a service receives an event, it checks its Inbox to determine whether that message has already been processed.

The Inbox record and corresponding business database changes are committed within the same transaction. This prevents duplicate message deliveries from executing the same business operation multiple times.

At-Least-Once Message Delivery

The system is designed around at-least-once message delivery.

Messages can be delivered more than once due to broker redelivery, network interruptions, or consumer failures. The Outbox and Inbox patterns work together to provide reliable message publishing and protect consumers against duplicate processing.

⸻

Planned Improvements

* [ ]	Complete Inbox and Outbox implementation across services
* [ ]	Implement retry handling for transient failures
* [ ]	Configure RabbitMQ dead-letter exchanges and queues
* [ ]	Implement distributed tracing
* [ ]	Add Payment Service
* [ ]	Add Notification Service
* [ ]	Configure Docker Compose for local development

⸻

Project Goals

This project explores practical distributed systems concepts, including:

* Microservices architecture and service boundaries
* Event-driven architecture and asynchronous communication
* Database transactions and concurrency control
* Transactional Outbox and Inbox patterns
* Idempotent message processing
* Fault tolerance and message delivery guarantees