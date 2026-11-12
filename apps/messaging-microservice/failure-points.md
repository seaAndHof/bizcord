# Failure points

- RabbitMQ is down or slow while a message is posted. The publish can hang or fail after the message is saved, so the client gets an error and the event is lost. The retry covers short outages.
- Publishing to RabbitMQ had no timeout and no retry. Fixed in `EasyNetQMessageClient`.
- Messages are only kept in memory, so a restart loses them.
- If the messaging service is down, the gateway answers 502. Nothing takes over.
- If the quota service is down, a message with an attachment stays pending until it comes back. There is no saga timeout.
- If Vault is sealed or down, or the token has expired (1 hour), the service doesn't start. That is on purpose: better down than running without authentication.
