# Saga: posting a message with an attachment

The scenario is "a user sends a file that turns out to be too large". We build the two steps that involve our services: the message (Messaging) and the storage quota (a small Quota service). No real file is uploaded, only its size.

## Steps

| Step | Started by | Success | Failure | Compensation |
|---|---|---|---|---|
| 1. Messaging saves the message as pending | `POST /api/messages` with `attachmentBytes` | sends `ReserveQuota` | invalid input, nothing starts | delete the pending message |
| 2. Quota reserves the space | `ReserveQuota` | `QuotaReserved` | `QuotaRejected`, undo step 1 | `ReleaseQuota` |
| 3. Messaging publishes the message | `QuotaReserved` | `MessagePostedEvent`, saga completed | undo steps 2 and 1 | none, this is the last step |

```mermaid
sequenceDiagram
    participant C as Client
    participant M as Messaging
    participant Q as Quota
    C->>M: POST message with attachment
    M->>M: save as pending
    M-->>C: 202 Accepted
    M->>Q: ReserveQuota
    alt enough quota
        Q->>M: QuotaReserved
        M->>M: show and publish the message
        opt publishing fails
            M->>Q: ReleaseQuota
            M->>M: delete the message
        end
    else too large
        Q->>M: QuotaRejected
        M->>M: delete the message
    end
```

## What if 200 users already saw the message?

They can't have. The message stays pending and hidden until the quota is reserved, so undoing it just means deleting something nobody has seen. The price is that it shows up a moment later.

## Why orchestration

Messaging gets the request and owns the pending message, so it is the natural place to run the flow and keep the saga state. One class shows every step. With choreography the flow would be spread across both services, and it would be harder to see where a message got stuck.
