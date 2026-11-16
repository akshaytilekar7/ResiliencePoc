
# Resilience POC: Timeout, Retry, Circuit Breaker, Bulkhead and Fallback

A small, hands-on demo of how a .NET service stays healthy when a service it depends on is **slow, flaky or down**.

An **Order API** calls a **Payment API** over HTTP. The Payment API has a **chaos switch** you can flip at runtime (slow, flaky, 503, 429, dropped connection), so you can watch each resilience pattern react in real time.

> **Part of a set of 4 repos**
> 1. E-Commerce Microservices POC
> 2. **Resilience POC** (this repo)
> 3. Saga POC (MassTransit)
> 4. Auth POC (Keycloak)

It needs **no Docker and no database**. Everything runs with `dotnet run`.

---

## Table of contents

- [What this project demonstrates](#what-this-project-demonstrates)
- [Architecture](#architecture)
- [Repository structure](#repository-structure)
- [Prerequisites](#prerequisites)
- [How to run](#how-to-run)
- [The chaos switch](#the-chaos-switch)
- [Scenarios to try](#scenarios-to-try)
- [How the resilience pipeline is built](#how-the-resilience-pipeline-is-built)
- [Failure reasons returned](#failure-reasons-returned)
- [Metrics](#metrics)
- [Key lessons](#key-lessons)
- [Known limitations and next steps](#known-limitations-and-next-steps)

---

## What this project demonstrates

| Pattern | Problem it solves | Where |
|---|---|---|
| **Timeout** | A slow dependency makes callers wait forever | 2 s per attempt on the payment call |
| **Retry with back-off and jitter** | Short glitches (a single 503) should be invisible to the user | 2 retries, 200 ms exponential back-off, random jitter, honors `Retry-After` |
| **Circuit breaker** | Hammering a dead service wastes resources and slows recovery | Opens after 50% failures, stays open 15 s, then lets one test call through |
| **Bulkhead (concurrency limiter)** | One slow dependency eats all your threads and connections | At most 3 payment calls in flight, the 4th is rejected immediately |
| **Fallback** | A non-critical feature should degrade gracefully, not fail | Recommendations return a default list when the service fails |
| **Per-dependency policies** | Critical and non-critical calls need different rules | Payment (critical) and Recommendation (non-critical) have separate pipelines |
| **Honest failure for critical calls** | A fake success on a payment is dangerous | Payment failures return a clear `502`, never a default value |

---

## Architecture

```mermaid
flowchart LR
    U([Client]) -->|POST /orders<br/>GET /recommendations| O

    subgraph O [Order API :5058]
        direction TB
        C1[PaymentClient] --> R1["Resilience pipeline 'payment'<br/>bulkhead > retry > circuit breaker > timeout"]
        C2[RecommendationClient] --> R2["Resilience pipeline 'recommendation'<br/>fallback > timeout"]
    end

    R1 --> P
    R2 --> P

    subgraph P [Payment API :5073 - fake dependency]
        direction TB
        CH[Chaos filter<br/>ok / slow / flaky / 503 / 429 / drop]
        ST[(In-memory payments)]
    end
```

The Payment API also serves `/recommendations` so the same chaos switch breaks both calls.

---

## Repository structure

```
Demo.OrderApi/                       (solution folder)
├── Demo.OrderApi/                   # The service under test
│   ├── Controllers/                 # OrdersController, RecommendationsController
│   ├── Payments/                    # IPaymentClient, PaymentClient, failure reasons
│   ├── Recommendations/             # IRecommendationClient, RecommendationClient
│   ├── Program.cs                   # <-- the resilience pipelines are configured here
│   └── Demo.OrderApi.http           # Ready-made scenarios (click through them)
├── Demo.PaymentApi/                 # Fake dependency with the chaos switch
│   ├── Chaos/                       # ChaosMode, ChaosState, ChaosActionFilter
│   └── Controllers/                 # PaymentsController, ChaosController, RecommendationsController
└── Demo.Tests/                      # Test project (placeholder)
```

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Optional: VS Code with the **REST Client** extension, or Visual Studio (both can run `.http` files). Plain `curl` works too.

---

## How to run

Start both APIs in two terminals.

**Terminal 1: Payment API (port 5073)**
```
cd Demo.OrderApi\Demo.PaymentApi
dotnet run
```

**Terminal 2: Order API (port 5058)**
```
cd Demo.OrderApi\Demo.OrderApi
dotnet run
```

If the ports differ on your machine, check each project's `Properties/launchSettings.json`. The Order API reaches the Payment API at `http://localhost:5073` (see `PaymentApi:BaseUrl` in `appsettings.json`).

**Smoke test**
```
curl -X POST "http://localhost:5073/chaos?mode=ok"
curl -X POST http://localhost:5058/orders -H "Content-Type: application/json" -d "{\"item\":\"Laptop\",\"amount\":500}"
```
Expect `200` with an order and a payment id.

---

## The chaos switch

Set the Payment API's behaviour at runtime. It affects the next call immediately.

```
POST http://localhost:5073/chaos?mode=<mode>
GET  http://localhost:5073/chaos            (shows the current mode)
```

| Mode | Behaviour of the Payment API |
|---|---|
| `ok` | Works normally |
| `slow` | Waits 10 seconds, then works |
| `flaky` | Fails with 503 on every odd call (1st, 3rd, ...) and works on every even call |
| `503` | Always returns 503 Service Unavailable |
| `429` | Always returns 429 Too Many Requests with `Retry-After` |
| `drop` | Saves the payment, then cuts the connection so the caller gets no answer |

Other useful endpoints: `GET http://localhost:5073/payments` lists every payment the Payment API accepted (duplicates show up here).

---

## Scenarios to try

Open `Demo.OrderApi/Demo.OrderApi/Demo.OrderApi.http` and click each request from top to bottom, one scenario at a time. Watch the **Order API console**: it logs `Reason: ...` for every failed order.

| # | Scenario | Chaos mode | What you do | Expected result |
|---|---|---|---|---|
| 0 | Normal | `ok` | `POST /orders` | `200` in a few ms |
| 1 | **Timeout** | `slow` | `POST /orders` | `502` after about 6.4 s (3 attempts x 2 s + waits), `Reason: Timeout` |
| 2 | **Retry** | `flaky` | `POST /orders` | **`200`**, the retry hid the failure. Payment console shows 2 calls for 1 order |
| 3 | **Circuit breaker** | `503` | `POST /orders` three times | 1st: `502 PaymentError` (3 attempts). 2nd and 3rd: `502 CircuitOpen`, the 3rd answers instantly because Payment is not called. After 15 s a test call goes through |
| 4 | **Bulkhead** | `slow` | Send 5 orders within about 3 s | The 4th and 5th get `502 BulkheadFull` immediately. The first 3 wait and time out |
| 5 | **Fallback** | `503` | `GET /recommendations` | Still **`200`** with a default list (`Popular: USB-C cable`, ...). The failure is logged, not shown to the user |
| 6 | Critical vs non-critical | `503` | `POST /orders` | `502 PaymentError`. Payment gets an honest error, not a fake success |
| 7 | **Duplicate payments** | `drop` | `POST /orders` then `GET :5073/payments` | Retry plus a dropped response can create **duplicate** payments. This motivates idempotency keys (see next steps) |

**Tips**
- The circuit breaker remembers failures. Wait 15 seconds between scenarios or restart the Order API.
- Always finish with `mode=ok`.
- For the bulkhead test in PowerShell 7:
  ```powershell
  1..5 | ForEach-Object -Parallel { curl.exe -s -X POST http://localhost:5058/orders -H "Content-Type: application/json" -d '{\"item\":\"Laptop\",\"amount\":500}' }
  ```

---

## How the resilience pipeline is built

It uses `Microsoft.Extensions.Http.Resilience` (built on Polly v8), registered on the typed `HttpClient`, so the calling code (`PaymentClient`) contains no resilience logic.

### Payment (critical): outermost to innermost

```mermaid
flowchart LR
    REQ[Request] --> BH[Bulkhead<br/>3 concurrent, no queue]
    BH --> RT[Retry<br/>2 retries, exp. back-off + jitter]
    RT --> CB[Circuit breaker<br/>50% of >= 5 calls in 30 s<br/>open for 15 s]
    CB --> TO[Attempt timeout<br/>2 s]
    TO --> HTTP[HTTP call]
```

| Layer | Setting | Why this position |
|---|---|---|
| Bulkhead | `permitLimit: 3, queueLimit: 0` | Outside retry, so one order uses one slot however many attempts it makes |
| Retry | 2 retries (3 attempts), 200 ms exponential with jitter, `ShouldRetryAfterHeader` | Retries short glitches; respects the server's `Retry-After` on 429 |
| Circuit breaker | sampling 30 s, minimum throughput 5, failure ratio 0.5, break 15 s | Inside retry, so every single attempt counts toward opening; outside the timeout, so it sees timeouts |
| Timeout | 2 s per attempt | Innermost: limits one attempt, not the whole call |

> The demo values are small on purpose so the effects are easy to see. In production, size the bulkhead from your real traffic (calls per second x normal latency x about 2).

### Recommendations (non-critical)

| Layer | Setting | Behaviour |
|---|---|---|
| Fallback (outermost) | Triggers on exceptions, timeouts and non-success status codes | Replaces the failed result with a default list and **logs a warning** (never hide a fallback silently) |
| Timeout | 1 s, no retry | A nice-to-have feature should not make the page wait |

---

## Failure reasons returned

`PaymentClient` converts each technical exception into one clear `PaymentFailedException`. The API returns `502 Bad Gateway` with this reason in the log:

| Reason | Meaning |
|---|---|
| `PaymentError` | Payment returned an error status or the connection failed |
| `Timeout` | Payment did not answer in time |
| `CircuitOpen` | The breaker is open, Payment was **not called** |
| `BulkheadFull` | Too many payments in progress, Payment was **not called** |

---

## Metrics

The Order API exposes Prometheus metrics at `http://localhost:5058/metrics` (`prometheus-net`). You can point a Prometheus instance at it to graph retries, breaker state and latency.

---

## Key lessons

1. **Order matters.** The same four policies in a different order behave differently (for example, a breaker outside the timeout would never see timeouts).
2. **Retries can hurt.** Retrying a non-idempotent call can charge a customer twice. Retry only what is safe, or make the call idempotent.
3. **Fail fast beats failing slowly.** An open breaker answers in 0 ms and gives the dependency room to recover.
4. **Fallbacks are for non-critical paths only.** Never return a made-up value for money.
5. **Always log a fallback.** Otherwise a real outage can go unnoticed.

---

## Known limitations and next steps

- The Payment API is a fake with in-memory storage, only for the demo.
- `Demo.Tests` is a placeholder. Next step: automated tests for each scenario using a test HTTP handler.
- Next step: **idempotency keys** on payments to make retries safe (scenario 7 shows the problem).
- Next step: a Prometheus and Grafana dashboard for breaker state, retry count and rejected calls.
- Plain HTTP and no authentication, since it is a local demo.
Displaying MS.txt.
