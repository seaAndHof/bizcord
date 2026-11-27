# Bizcord: Messaging Service

The backend for posting messages in Bizcord, a Discord-like chat app. Built for System Integration (E2026) at EASV.

| Folder | What it is |
|---|---|
| `apps/messaging-microservice` | Our service ([README](apps/messaging-microservice/README.md)) |
| `apps/quota-microservice` | A tiny second service for the saga |
| `apps/api-gateway` | The lecturer's Ocelot gateway with our routes |
| `packages` | The message client and what other services share with us |
| `vault`, `fluentd` | Configuration for Vault and the logging sidecar |
| `docs` | [Analysis and design](docs/analysis-and-design.md), [design decisions](docs/design-decisions.md), [saga](docs/saga.md), [run and verify](docs/run-and-verify.md) |

To start it, follow [run and verify](docs/run-and-verify.md). Vault needs a one-time setup.

## Test

Docker must be running, because the tests start RabbitMQ in a container.

```sh
dotnet test
```
