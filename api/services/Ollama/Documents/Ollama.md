# Ollama (service)

**Formål:** Klient direkte til en Ollama-server (lokale LLM'er): generering, chat, embeddings og modelstyring.
**Brug det når:** opgaven skal tale direkte med en Ollama-server uden om AiGateway.
**Brug det ikke til:** AI gennem den fælles gateway (brug `AiGateway`, som også har tale, RAG og nøgler).
**Eksternt system og konfiguration:** Ollamas REST-API (`/api/...`, snake_case JSON). Sektionen `Ollama` i `appsettings.json`: `BaseUrl` (inkl. `/api`), `ApiKey` (secret, sendes som `Authorization: Bearer`), `RequestTimeoutSeconds`, `UseStreamingByDefault` og standardværdierne `DefaultChatModel`, `DefaultGenerateModel`, `DefaultEmbeddingModel`, `DefaultKeepAlive` og `DefaultLanguage`. Full pattern.

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `GenerateAsync(GenerateRequestDto)` | `POST generate` | Ét svar på en prompt. Sætter `Stream = false`, hvis den ikke er sat. |
| `ChatAsync(ChatRequestDto)` | `POST chat` | Ét chatsvar ud fra en beskedhistorik, evt. med tools. |
| `ChatStreamAsync(ChatRequestDto)` | `POST chat` | Chatsvaret i bidder som `IAsyncEnumerable<ChatResponseDto>`. |
| `EmbedAsync(EmbedRequestDto)` | `POST embed` | Embeddings for én eller flere tekster. |
| `ListModelsAsync()` | `GET tags` | Lokalt installerede modeller. |
| `ListRunningModelsAsync()` | `GET ps` | Modeller, der er indlæst i hukommelsen. |
| `ShowModelAsync(ShowModelRequestDto)` | `POST show` | Detaljer om én model. |
| `CreateModelAsync(CreateModelRequestDto)` | `POST create` | Opretter en model. |
| `CopyModelAsync(CopyModelRequestDto)` | `POST copy` | Kopierer en model. `true` ved succes. |
| `PullModelAsync(PullModelRequestDto)` | `POST pull` | Henter en model fra registret. |
| `PushModelAsync(PushModelRequestDto)` | `POST push` | Sender en model til registret. |
| `DeleteModelAsync(DeleteModelRequestDto)` | `DELETE delete` | Sletter en model. `true` ved succes. |
| `GetVersionAsync()` | `GET version` | Serverens version. |

DTO-grupper: `Dtos/Chat`, `Dtos/Generate`, `Dtos/Embed`, `Dtos/Models`, `Dtos/Version`, `Dtos/Errors` og fælles typer i `Dtos/Common` (runtime-options, usage-metrics, logprobs).

## Faldgruber
- Alle fejl kastes som `OllamaException`. `StatusCode` er den status, appen svarer med, og `UpstreamStatusCode` er Ollamas egen. Fang den aldrig lokalt: `GlobalExceptionHandler` laver den om til ProblemDetails med beskeden som `detail`. Oversættelsen sker i `OllamaHttpClientFactory`, `SendAsync`, `EnsureSuccessAsync` og `Deserialize`:
  - `Ollama:BaseUrl` er tom → **500** med nøglens navn.
  - Ollama kan ikke nås → **502**. Timeout (`Ollama:RequestTimeoutSeconds`) → **504**.
  - Ollama svarer 401 (nøglen i `Ollama:ApiKey` mangler eller er forkert) → **502**. Det er en fejl i serverens opsætning, ikke i klientens `x-api-key`.
  - Ollama svarer 403 → **403** med en dansk besked.
  - Svaret kan ikke læses som DTO'en → **502** med endpoint og typenavn. Det gælder også hver linje i `ChatStreamAsync`. Linjer, der allerede er leveret, er gyldige. Afbrydes forbindelsen under streaming, giver det også **502**.
  - Alle andre statuskoder sendes videre med Ollamas `error`-tekst (fx 404 "model 'x' not found").
- Lange kald (pull, push, store modeller) kan ramme `RequestTimeoutSeconds`. Hæv værdien i konfigurationen i stedet for i koden.
- Standardværdierne (`DefaultChatModel` osv.) læses ind i `OllamaSettings`, men servicen udfylder dem ikke automatisk i requests.
