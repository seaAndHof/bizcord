# Failure points

- RabbitMQ is down or slow while a message is posted. The publish can hang or fail after the message is saved, so the client gets an error and the event is lost.
- Publishing to RabbitMQ has no timeout and no retry.
- Messages are only kept in memory, so a restart loses them.
- If the messaging service is down, the gateway answers 502. Nothing takes over.
