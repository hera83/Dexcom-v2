# Dexcom v2

Et API og en MCP-server til familier, hvor et eller flere medlemmer bærer en Dexcom-sensor (CGM). Dexcom v2 henter medlemmernes glukoseværdier fra Dexcom Share, gemmer dem, beregner statistik og lader familien styre medlemmernes følgere. Det hele kan bruges via et REST-API med Swagger UI og fra AI-assistenter (fx Claude) via Model Context Protocol (MCP).

> Dexcom v2 er et uafhængigt projekt og er ikke tilknyttet eller godkendt af Dexcom, Inc. Integrationen bruger Dexcom Shares uofficielle API, som kan ændre sig uden varsel. Værdier og statistik er data og ikke en lægefaglig vurdering.

## Funktioner

- **Familier og medlemmer:** en API-nøgle er en familie. Familien tilføjer sine medlemmer med deres eget Dexcom-login, som tjekkes hos Dexcom og gemmes krypteret (AES-GCM).
- **Automatisk opdatering:** API'et henter selv nye værdier ca. et minut efter hver måling (sensoren måler hvert 5. minut). Er en værdi forsinket, spørger det igen hvert 30. sekund. Manglende værdier fra det seneste døgn hentes automatisk.
- **Værdier og statistik:** værdier i mmol/L med trendpil, Time in Range med valgfrit målområde, gennemsnit, spredning, variationskoefficient og estimeret HbA1c (GMI).
- **Følgere:** se, invitér og fjern følgere i Dexcom Follow med valgfrie alarmer.
- **MCP til AI-assistenter:** de samme funktioner som tools på `/mcp` med samme adgang som i API'et, også administration med master-nøglen, og med instruktioner, guide og færdige prompts på dansk. Dexcom-adgangskoder sendes aldrig gennem MCP, så nye medlemmer og nyt login tilføjes kun via API'et.
- **Drift:** API-nøgler med rollover og udløb, log-søgning, health check, Swagger UI og Docker.

## Teknik

ASP.NET Core (.NET 10), SQLite med EF Core, Serilog, OpenAPI med Swagger UI og den officielle C# SDK til MCP (`ModelContextProtocol.AspNetCore`). Data ligger i to SQLite-filer: `app.db` (familier, medlemmer og værdier) og `log.db` (logs). Databasen migreres automatisk ved opstart.

| Adresse | Indhold |
|---|---|
| `/api/swagger` | Swagger UI med alle endpoints (`/` og `/api` sender dertil) |
| `/api/<område>/<handling>` | REST-API'et, fx `/api/Family/GetAll` |
| `/mcp` | MCP-serveren (Streamable HTTP) |
| `/api/Health/Get` | Health check uden nøgle |

### Adgang

Kald til `/api` kræver nøglen i headeren `x-api-key`. MCP-serveren på `/mcp` følger MCP-standarden og kræver den samme nøgle som Bearer-token: `Authorization: Bearer <nøgle>`. Health check og Swagger UI kræver ingen nøgle.

| Nøgle | Hvor kommer den fra | Giver adgang til |
|---|---|---|
| Master-nøgle | Indstillingen `ApiKeys:MasterKey` | Administration: familiernes nøgler (`/api/Keys`, i MCP `keys_*`) og log-søgning (`/api/Logs`, i MCP `logs_search`). Ikke familiens data. |
| Familiens nøgle | Oprettes med master-nøglen via `POST /api/Keys/Create` | Familiens medlemmer (`/api/Family`, i MCP `family_*`), følgere (`/api/Follow`, i MCP `follow_*`) og MCP-serverens prompts |

Swagger UI viser linjen `Adgang:` ved hvert endpoint, og hvert MCP-tool har den samme linje i sin beskrivelse. En AI-klient ser kun de tools, nøglen har adgang til.

## Sæt i produktion med Docker

### Krav

- En server med Docker og Docker Compose v2 (`docker compose version`).
- Et domæne og en reverse proxy med https foran containeren, fx nginx, Caddy eller Traefik. Containeren kører kun http, og API-nøgler og Dexcom-adgangskoder må ikke sendes ukrypteret.
- Udgående adgang fra serveren til `https://shareous1.dexcom.com` (port 443).

### 1. Hent koden og lav `.env`

```bash
git clone <repository-url> dexcom-v2
cd dexcom-v2
cp .env.example .env
```

Udfyld de tre værdier i `.env`:

| Værdi | Indhold | Sådan laves den |
|---|---|---|
| `ApiKeys__MasterKey` | Master-nøglen til administration | `openssl rand -hex 32` |
| `Family__EncryptionKey` | Nøglen, som medlemmernes Dexcom-login krypteres med: 32 bytes i base64 | `openssl rand -base64 32` |
| `Dexcom__ApplicationId` | Dexcom Share-appens application ID (et GUID) | Det offentligt kendte id, som open source-klienter til Dexcom Share bruger |

`.env` indeholder secrets og må aldrig i git. Tag backup af `Family__EncryptionKey`: uden den kan de gemte login ikke læses.

### 2. Start

```bash
docker compose up -d --build
```

Containeren kører på port 5000 i miljøet `Production`, som en bruger uden administratorrettigheder og i dansk tid. Tjek, at den kører:

```bash
curl http://localhost:5000/api/Health/Get     # {"status":"Healthy",...}
docker compose exec api date                  # dansk tid (CET/CEST)
docker compose logs -f api                    # loggen
```

### 3. Reverse proxy med https

Proxyen sender alle kald videre til port 5000. MCP svarer med server-sent events, så buffering skal være slået fra for `/mcp`.

**nginx:**

```nginx
server {
    listen 443 ssl;
    server_name dexcom.example.dk;
    ssl_certificate     /etc/letsencrypt/live/dexcom.example.dk/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/dexcom.example.dk/privkey.pem;

    location / {
        proxy_pass http://127.0.0.1:5000;
        proxy_set_header Host $host;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }

    location /mcp {
        proxy_pass http://127.0.0.1:5000;
        proxy_http_version 1.1;
        proxy_set_header Host $host;
        proxy_set_header Connection "";
        proxy_buffering off;
        proxy_cache off;
        proxy_read_timeout 300s;
    }
}
```

**Caddy** (henter selv et certifikat og flusher server-sent events automatisk):

```caddy
dexcom.example.dk {
    reverse_proxy 127.0.0.1:5000
}
```

Kører proxyen på samme server, så lad port 5000 kun lytte lokalt: ret `"5000:5000"` til `"127.0.0.1:5000:5000"` i `docker-compose.yml`. Docker åbner ellers porten for alle, også uden om en firewall som ufw.

### 4. Opret familien og medlemmerne

Brug https-adressen herfra. Opret en familie med master-nøglen. Svaret indeholder familiens nøgle i feltet `key`, og den vises kun denne ene gang:

```bash
curl -X POST https://dexcom.example.dk/api/Keys/Create \
  -H "x-api-key: <master-nøgle>" -H "Content-Type: application/json" \
  -d '{ "name": "Familien Hansen" }'
```

Tilføj et medlem med familiens nøgle. Det skal være sensorbærerens eget Dexcom-login, og **Del** skal være slået til i Dexcom-appen med mindst én følger:

```bash
curl -X POST https://dexcom.example.dk/api/Family/Create \
  -H "x-api-key: <familiens-nøgle>" -H "Content-Type: application/json" \
  -d '{ "name": "Emma", "accountName": "<dexcom-brugernavn>", "password": "<dexcom-adgangskode>" }'
```

Det seneste døgns værdier hentes med det samme, og derefter holdes de opdateret automatisk. Alt kan også gøres i Swagger UI på `https://dexcom.example.dk/api/swagger` (klik **Authorize**, og indsæt nøglen).

### 5. Forbind en AI-assistent (valgfrit)

Brug familiens nøgle som Bearer-token. Det er den samme nøgle som i `/api`, men på `/mcp` sendes den i headeren `Authorization` og ikke i `x-api-key`. Nøglen giver samme adgang som i API'et: familiens nøgle giver familiens tools og prompts, og master-nøglen giver kun administration (nøgler og log-søgning). Giv derfor AI-assistenten familiens nøgle, medmindre den skal administrere.

```bash
claude mcp add --transport http dexcom https://dexcom.example.dk/mcp --header "Authorization: Bearer <familiens-nøgle>"
```

Eller i en `.mcp.json`:

```json
{ "mcpServers": { "dexcom": { "type": "http", "url": "https://dexcom.example.dk/mcp", "headers": { "Authorization": "Bearer <familiens-nøgle>" } } } }
```

Har klienten et felt til et "Bearer token", "API key" eller "Authorization", så indsæt nøglen dér. Klienter, der kun kan OAuth, kan ikke bruges.

Spørg fx "Hvad er Emmas blodsukker?" eller "Hvad er Emmas gennemsnit?". Svarene indeholder helbredsdata, så brug kun en AI-tjeneste, familien har tillid til.

## Drift

### Opdatering

```bash
git pull
docker compose up -d --build
```

Databasen migreres automatisk, og data bevares.

### Data og backup

`app.db` og `log.db` ligger i volumen `api_app_dbs` og app-filer i `api_app_files`. Docker sætter mappens navn foran, fx `dexcom-v2_api_app_dbs` (se `docker volume ls`). Volumes overlever genstart og nye versioner, men `docker compose down -v` sletter dem.

`app.db` indeholder helbredsdata og krypterede login. Tag backup af volumen sammen med `.env`, og stop API'et imens:

```bash
docker compose stop api
docker run --rm -v dexcom-v2_api_app_dbs:/data -v "$PWD":/backup alpine tar czf /backup/app_dbs-$(date +%F).tgz -C /data .
docker compose start api
```

Dexcom Share giver højst det seneste døgn, så værdier fra en periode på mere end et døgn, hvor API'et ikke har kørt, kan ikke hentes senere.

### Valgfri indstillinger

Alle indstillinger i `api/appsettings.json` kan overskrives i `.env` med `__` i stedet for `:`, fx:

| Indstilling | Standard | Betydning |
|---|---|---|
| `Dexcom__BaseUrl` | `https://shareous1.dexcom.com/ShareWebServices/Services/` | Dexcom Share-serveren uden for USA |
| `Family__WorkerIntervalSeconds` | `5` | Hvor ofte API'et ser efter medlemmer, der skal opdateres |
| `Family__PassiveRetryMinutes` | `360` | Hvor længe der går, før et medlem med afvist login prøves igen |

### Fejlfinding

| Symptom | Løsning |
|---|---|
| Dexcom-kald giver 500, og loggen nævner `Dexcom:ApplicationId` | Sæt `Dexcom__ApplicationId` i `.env`, og kør `docker compose up -d`. |
| 401 på `/api` | Headeren `x-api-key` mangler, eller nøglen er forkert, slået fra eller udløbet. |
| 401 på `/mcp` | Headeren `Authorization: Bearer <nøgle>` mangler, eller nøglen er forkert, slået fra eller udløbet. `x-api-key` bruges ikke på `/mcp`. |
| AI-assistenten har ingen `family_*`-tools, eller et kald giver "Access forbidden" | Master-nøglen er brugt. Den giver kun administration. Brug familiens nøgle. |
| 403 på `/api/Family` eller `/api/Follow` | Master-nøglen er brugt. Brug familiens nøgle. |
| AI-klienten hænger på `/mcp` | Proxyen buffer svarene. Slå buffering fra for `/mcp`. |
| Et medlem står som `Passive` | Dexcom afviser medlemmets login, fx efter en ny adgangskode. Send adgangskoden igen med `PUT /api/Family/UpdateLogin/{id}`. |
| `importedReadings` er 0 | Slå **Del** til i Dexcom-appen med mindst én følger. |

## Udvikling

Kræver .NET 10 SDK. Opret `api/appsettings.Development.json` (kommer ikke i git) med mindst:

```json
{
  "ApiKeys": { "MasterKey": "<lokal-master-nøgle>" },
  "Dexcom": { "ApplicationId": "<dexcom-application-id>" },
  "Family": { "EncryptionKey": "<32-bytes-i-base64>" }
}
```

```bash
dotnet run --project api
```

API'et kører på `http://localhost:5193`, og Swagger UI ligger på `http://localhost:5193/api/swagger`.
