# Run and verify

You need Docker and, for the tests, the .NET 10 SDK.

## First time: set up Vault

```sh
docker compose up -d vault
docker compose exec vault vault operator init -key-shares=3 -key-threshold=2
docker compose exec vault vault operator unseal    # run twice, with two different keys
docker compose exec vault sh
```

Inside the Vault shell:

```sh
vault login                                        # the root token
vault secrets enable -path=secret kv-v2
vault kv put secret/messaging JwtSigningKey=local-classroom-demo-key-only-change-before-any-real-deployment-2026
echo 'path "secret/data/messaging" { capabilities = ["read"] }' | vault policy write messaging-read -
vault token create -policy=messaging-read -no-default-policy -ttl=1h
exit
```

The key has to match the one in `apps/api-gateway/src/appsettings.Development.json`.

## Start

```sh
read -s VAULT_TOKEN && export VAULT_TOKEN          # the token from "token create"
docker compose up -d --build
```

The app token lasts one hour. After a Vault restart, unseal it again.

## Get tokens

```sh
token() { curl -s localhost:8080/faucet -H 'Content-Type: application/json' \
  -d "{\"claims\":{\"sub\":\"22222222-2222-2222-2222-222222222222\",\"role\":\"$1\"}}" | sed -E 's/.*"value":"([^"]+)".*/\1/'; }
MEMBER=$(token member)
INTERNAL=$(token internal-service)
```

## Gateway

```sh
curl -i localhost:8080/messages                                          # 401, no token
curl -i localhost:8080/messages -H "Authorization: Bearer $MEMBER"       # 200
curl -i localhost:8080/messages -H "Authorization: Bearer $MEMBER" -H 'Content-Type: application/json' \
  -d '{"channelId":"11111111-1111-1111-1111-111111111111","content":"Hello"}'   # 201, author taken from the token
```

Posting with a token whose role isn't `member` gives 403.

## Reliability

Run `docker compose stop rabbitmq` and post again. It fails after about 14 seconds of retrying. If you run `docker compose start rabbitmq` while it is still retrying, the post succeeds.

## Security

Set `ID` to the `messageId` of a message you posted:

```sh
curl -i -X DELETE localhost:8000/api/messages/$ID                                          # 401, direct
curl -i -X DELETE localhost:8080/internal/messages/$ID -H "Authorization: Bearer $MEMBER"    # 403
curl -i -X DELETE localhost:8080/internal/messages/$ID -H "Authorization: Bearer $INTERNAL"  # 204
```

Vault returns 403 if you use the app token on another path:

```sh
curl -i localhost:8200/v1/secret/data/other -H "X-Vault-Token: $VAULT_TOKEN"
```

With a wrong token, or while Vault is sealed, the messaging service doesn't start.

## Saga

Post with an attachment size, once small and once over the 10 MB quota. Both answer 202.

```sh
for size in 1024 20000000; do
  curl -i localhost:8080/messages -H "Authorization: Bearer $MEMBER" -H 'Content-Type: application/json' \
    -d "{\"channelId\":\"11111111-1111-1111-1111-111111111111\",\"content\":\"file of $size bytes\",\"attachmentBytes\":$size}"
done
curl localhost:8080/messages -H "Authorization: Bearer $MEMBER"    # only the small one is there
docker compose logs fluentd | grep "quota exceeded"
```

## Logging sidecar

```sh
docker compose logs fluentd
```

## GraphQL

```sh
curl localhost:8080/graphql -H "Authorization: Bearer $MEMBER" -H 'Content-Type: application/json' \
  -d '{"query":"{ messages(channelId: \"11111111-1111-1111-1111-111111111111\") { content } }"}'
```

## Tests

```sh
dotnet test
```
