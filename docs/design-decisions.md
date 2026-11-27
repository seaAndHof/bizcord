# Design decisions

The choices behind compulsory assignment 2. How to check them is in [run-and-verify.md](run-and-verify.md).

## API gateway

We copied the lecturer's gateway ([patrickstolc/api-gateway](https://github.com/patrickstolc/api-gateway), commit `1af5ca9`) into this repository, kept only what is needed to build it, and added our routes. That way one `docker compose up` starts everything.

All routes need a token. Posting and editing also need the `member` role. We used a role rather than a scope because "is a member" describes the user, and one claim is enough.

When someone posts, the gateway puts the token's `sub` in an `X-UserId` header, and the service uses that as the author. Any member can still edit any message.

## Reliability

The [failure points](../apps/messaging-microservice/failure-points.md) we found most important were around publishing to RabbitMQ. Every publish now has a 2 second timeout and 3 retries (Polly). It sits in the message client, so all services get it. The timeout matters because a publish can otherwise hang while RabbitMQ is gone. An outbox would be needed to never lose an event.

## Security

Deleting a message is only for other services, such as moderation. It needs a token with the `internal-service` role. The gateway checks it, and so does the service itself, so calling the service directly doesn't help. We used JWT because the gateway already issues them.

The key that verifies tokens is kept in Vault and read once at startup, using Vault's HTTP API. The gateway still has its demo key in its settings file.

## Saga

See [saga.md](saga.md).

## Logging sidecar

The service logs to stdout, and Docker's `fluentd` log driver sends that to a Fluentd container, which prints it. We didn't have Fluentd read Docker's log files, because it would also read its own output, over and over.

## GraphQL

One query, `messages(channelId)`, using the same service and model as the REST API. Writing stays on REST, where the role and author rules already are.
