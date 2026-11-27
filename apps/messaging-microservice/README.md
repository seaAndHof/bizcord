# Messaging Service

Stores the messages people post in Bizcord channels, and publishes `MessagePostedEvent` when a message is posted.

## API

| Method | Route | What it does |
|---|---|---|
| POST | `/api/messages` | Post a message: `channelId`, `authorId`, `content`. With `attachmentBytes` it answers 202 and goes through the [saga](../../docs/saga.md) |
| GET | `/api/messages/{id}` | Get a message |
| GET | `/api/messages?channelId={id}` | List messages |
| PUT | `/api/messages/{id}` | Edit a message: `content` |
| DELETE | `/api/messages/{id}` | Delete a message. Only for other services (`internal-service` token) |
| POST | `/graphql` | Query `messages(channelId)` |

Content can't be empty or longer than 2,000 characters.

## Configuration

| Variable | Meaning |
|---|---|
| `RABBITMQ_HOST` | Where RabbitMQ runs, `localhost` by default |
| `VAULT_ADDR`, `VAULT_TOKEN` | Read the token signing key from Vault |
| `Jwt__SigningKey` | The signing key when Vault isn't used |

## Code

`Api` has the REST controller and GraphQL query, `Application` the business logic and saga, `Domain` the message, and `Infrastructure` the in-memory storage.
