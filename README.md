# CircuitBreakerDemo

Et lille demonstrationsprojekt, der undersøger, hvordan **Retry, Timeout og Circuit Breaker** kan øge robustheden i en synkron HTTP-integration mellem to microservices.

Projektet er udviklet i C# med ASP.NET Core Minimal APIs og Docker Compose som en del af faget System Integration.

## Formål

I distribuerede systemer kan en service blive langsom eller utilgængelig. Hvis andre services fortsætter med at sende requests til en service, der allerede fejler, kan det øge belastningen og føre til længere svartider.

Projektet demonstrerer tre mekanismer:

- **Retry:** Forsøger automatisk et request igen, hvis det fejler.
- **Timeout:** Begrænser, hvor længe systemet venter på et svar.
- **Circuit Breaker:** Stopper midlertidigt requests til en service, hvis den gentagne gange fejler.

## Arkitektur

Projektet består af to selvstændige services:

### Downstream API
Simulerer en service, som kan returnere forskellige resultater:

- `success`: Returnerer HTTP 200.
- `failure`: Returnerer HTTP 503.
- `slow`: Forsinker svaret.

### Resilience API
Kalder Downstream API og implementerer de to strategier:

- **Basic Retry:** Op til 3 forsøg i alt.
- **Protected Retry:** Op til 3 forsøg, en timeout på 200 ms pr. forsøg og en Circuit Breaker.

Circuit Breaker åbner efter 2 fejlede operationer og forbliver åben i 15 sekunder.

## Teknologier

- C#
- ASP.NET Core Minimal APIs
- HTTP
- Docker
- Docker Compose
- Swagger

## Sådan startes projektet

### Krav
- Docker Desktop
- Git (hvis projektet hentes fra GitHub)

### 1. Hent projektet

```bash
git clone [INDSÆT GITHUB-LINK]
cd CircuitBreakerDemo
```

Hvis projektet allerede ligger lokalt, skal du blot åbne projektets rodmappe i terminalen.

### 2. Start services

Kør følgende kommando fra mappen med `docker-compose.yml`:

```bash
docker compose up --build -d
```

Docker bygger images og starter begge services i separate containere.

### 3. Åbn Swagger

Når containerne kører, kan de to services tilgås her:

- Resilience API: http://localhost:5001/swagger
- Downstream API: http://localhost:5002/swagger

### 4. Stop projektet

```bash
docker compose down
```

## API-endpoints

### Resilience API – port 5001

| Endpoint | Funktion |
|---|---|
| `GET /demo/basic` | Tester Basic Retry |
| `GET /demo/protected` | Tester Retry med Timeout og Circuit Breaker |
| `GET /circuit/status` | Viser Circuit Breakers aktuelle tilstand |
| `POST /circuit/reset` | Nulstiller Circuit Breaker |

### Downstream API – port 5002

| Endpoint | Funktion |
|---|---|
| `GET /data` | Returnerer et simuleret svar |
| `POST /admin/mode` | Ændrer service-tilstand |
| `GET /stats` | Viser antal modtagne requests |

## Test og evaluering

Projektet er testet manuelt gennem Swagger. Der er anvendt tre scenarier for at undersøge forskellen mellem Basic Retry og Protected Retry.

### Test 1 – Normal situation

Downstream API blev sat til `success`.

- Basic Retry returnerede HTTP 200 med en målt svartid på 9 ms.
- Protected Retry returnerede HTTP 200 med en målt svartid på 30 ms.
- Circuit Breaker forblev i tilstanden Closed.

### Test 2 – Vedvarende fejl

Downstream API blev sat til `failure`, så den returnerede HTTP 503.

- Basic Retry sendte 3 requests i alt, før operationen fejlede.
- Antallet af requests steg fra 21 til 24 i Downstream API's statistik.
- Protected Retry åbnede Circuit Breaker efter 2 fejlede operationer.
- Efterfølgende requests blev afvist af Circuit Breaker uden at kalde Downstream API.

Circuit Breaker beskytter dermed den fejlende service mod gentagne requests.

### Test 3 – Langsomme svar

Downstream API blev sat til `slow` med en forsinkelse på 1000 ms.

- Protected Retry returnerede HTTP 503 efter cirka 623 ms.
- Timeout var sat til 200 ms pr. forsøg.
- Den samlede svartid skyldes de gentagne forsøg samt lidt ekstra overhead.
- Circuit Breaker forblev Closed efter den første fejlede operation, da grænsen er 2 fejlede operationer.

### Resultater

| Scenarie | Basic Retry | Protected Retry |
|---|---|---|
| Normal | HTTP 200, 9 ms | HTTP 200, 30 ms |
| Vedvarende fejl | HTTP 503, 3 requests | Breaker åbner efter 2 fejlede operationer |
| Langsom service | Ikke målt | HTTP 503, 623 ms |

Svartiderne er enkeltmålinger fra et lokalt Docker-miljø og skal ikke betragtes som generelle performance-målinger.

## Circuit Breaker-tilstande

Circuit Breaker har tre tilstande:

- **Closed:** Requests tillades normalt.
- **Open:** Requests afvises i 15 sekunder uden at kontakte Downstream API.
- **Half-Open:** Efter den åbne periode tillades ét testrequest. Hvis det lykkes, lukkes Circuit Breaker igen. Hvis det fejler, åbnes den igen.

## Begrænsninger

Projektet er en mindre prototype og har følgende begrænsninger:

- Circuit Breaker-tilstanden gemmes kun i hukommelsen.
- Tilstanden deles ikke mellem flere instanser af Resilience API.
- Der er ikke udført belastningstest.
- Testene er udført manuelt med enkelte målinger.
- Timeout og fejlgrænser er faste værdier og ikke tilpasset et produktionsmiljø.

## Konklusion

Projektet demonstrerer, hvordan Retry, Timeout og Circuit Breaker kan supplere hinanden i en distribueret HTTP-integration.

Retry håndterer midlertidige fejl, Timeout begrænser ventetiden, og Circuit Breaker forhindrer gentagne requests til en service, der bliver ved med at fejle.