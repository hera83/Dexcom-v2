# AiGateway (service)

**Formål:** Klient til den interne AiGateway, som samler Ollama (LLM), Speaches (tale/lyd), en knowledge base (RAG) og administration af gatewayens egne API-nøgler bag ét HTTP-API.
**Brug det når:** opgaven skal bruge AI gennem gatewayen: chat, generering, embeddings, tale-til-tekst, tekst-til-tale, dokumentsøgning eller RAG-chat.
**Brug det ikke til:** direkte kald til en Ollama-server uden gatewayen (brug `Ollama`-servicen).
**Eksternt system og konfiguration:** AiGateway-API'et, spec i `Documents/swagger.json`. Sektionen `AiGateway` i `appsettings.json`: `BaseUrl`, `ApiKey` (secret, sendes som `X-Api-Key`), `RequestTimeoutSeconds` og standardværdierne `DefaultChatModel`, `DefaultLanguage`, `DefaultTtsModel`, `DefaultTtsVoice` og `DefaultSttModel`. Full pattern.

## Metoder
| Gruppe (`Dtos/<Gruppe>/`) | Metoder | Beskrivelse |
|---|---|---|
| Health | `CheckHealthAsync` | Gatewayens og de underliggende systemers helbred. |
| Keys | `CreateKeyAsync`, `ListKeysAsync`, `GetKeyByIdAsync`, `UpdateKeyAsync`, `RolloverKeyAsync`, `ActivateKeyAsync`, `DeactivateKeyAsync`, `DeleteKeyAsync`, `GetKeyAuditLogAsync` | Administration af gatewayens egne API-nøgler. Kræver en admin-nøgle i gatewayen (ellers 403). `GetKeyAuditLogAsync` returnerer `List<AuditLogEntryResponseDto>`. |
| KnowledgeBase | `CreateGroupAsync`, `ListGroupsAsync`, `DeleteGroupAsync`, `UploadDocumentAsync`, `ListDocumentsAsync`, `DeleteDocumentAsync`, `DownloadDocumentAsync`, `GetDocumentTextAsync`, `ExportDocumentMarkdownAsync`, `SearchKnowledgeBaseAsync`, `RagChatAsync`, `AgentChatAsync` | Dokumentgrupper, upload/download, udtrukket tekst og Markdown-eksport, semantisk søgning, chat med svar ud fra dokumenterne (RAG) og en research-agent, der selv søger flere gange og henviser til kilderne med `[n]`. `SearchKnowledgeBaseAsync`, `RagChatAsync` og `AgentChatAsync` kan begrænses til én gruppe med `GroupId`. `ListGroupsAsync`, `ListDocumentsAsync` og `SearchKnowledgeBaseAsync` returnerer `List<…>` direkte. Kræver KB-rettighed i gatewayen: den almindelige nøgle har den, admin-nøglen har den ikke (403). |
| Logs | `SearchLogsAsync` | Søgning i gatewayens egne logs. Kræver en admin-nøgle i gatewayen (ellers 403). |
| Ollama | `OllamaGenerateAsync`, `OllamaGenerateStreamAsync`, `OllamaChatAsync`, `OllamaChatStreamAsync`, `OllamaEmbedAsync`, `OllamaListModelsAsync`, `OllamaListRunningModelsAsync`, `OllamaShowModelAsync`, `OllamaCopyModelAsync`, `OllamaDeleteModelAsync`, `OllamaPullModelAsync`, `OllamaPushModelAsync`, `OllamaCreateModelAsync`, `OllamaGetVersionAsync` | Ollama gennem gatewayen. `…StreamAsync` returnerer `IAsyncEnumerable`. |
| Speaches | `SpeachesChatCompletionsAsync`, `SpeachesTranscribeAsync`, `SpeachesTranscribeRealtimeAsync`, `SpeachesTranslateAsync`, `SpeachesListModelsAsync`, `SpeachesListAudioModelsAsync`, `SpeachesListVoicesAsync`, `SpeachesGetModelAsync`, `SpeachesDownloadModelAsync`, `SpeachesDeleteModelAsync`, `SpeachesGetRegistryAsync`, `SpeachesListRunningModelsAsync`, `SpeachesLoadModelAsync`, `SpeachesStopModelAsync`, `SpeachesSynthesizeSpeechAsync`, `SpeachesCreateSpeechEmbeddingAsync`, `SpeachesDetectSpeechTimestampsAsync`, `SpeachesDiarizeAsync` | Tale-til-tekst, oversættelse, tekst-til-tale, speaker-embeddings, taledetektion, diarisering og modelstyring. |

## Faldgruber
- Alle fejl kastes som `AiGatewayException`. `StatusCode` er den status, appen svarer med, og `UpstreamStatusCode` er gatewayens egen. Fang den aldrig lokalt: `GlobalExceptionHandler` laver den om til ProblemDetails med `StatusCode` og `Message` som `detail` (se `errorhandling.md`). Oversættelsen sker i `EnsureSuccessAsync`/`SendAsync` i `AiGatewayService.cs`:
  - Gatewayen svarer 401 (nøglen i `AiGateway:ApiKey` mangler, er ugyldig eller udløbet) → **502**. Det er en fejl i serverens opsætning, ikke i klientens `x-api-key`.
  - Gatewayen svarer 403 (nøglen mangler rettighed, fx admin til `Keys`/`Logs`) → **403** med en dansk besked, der nævner endpointet.
  - `AiGateway:BaseUrl` er tom → **500** med nøglens navn (tjekkes i `AiGatewayHttpClientFactory`, før der kaldes).
  - Gatewayen kan ikke nås → **502**. Timeout (`AiGateway:RequestTimeoutSeconds`) → **504**.
  - Svaret kan ikke læses som DTO'en (fx fordi gatewayen har ændret format) → **502** med endpoint og typenavn.
  - Alle andre statuskoder sendes uændret videre med gatewayens besked.
- Den almindelige nøgle har ikke admin-rettighed, så `Keys`- og `Logs`-metoderne giver 403 med den. Byg ikke funktioner til den primære bruger oven på dem.
- `SpeachesTranscribeRealtimeAsync` er midlertidigt deaktiveret på grund af en fejl i Speaches og kaster altid `AiGatewayException` med **501**. Se kommentaren i `AiGatewayService.Speaches.cs`.
- `DownloadDocumentAsync` og `SpeachesSynthesizeSpeechAsync` returnerer `FileResultDto` (`Dtos/Common/`) med en åben `Stream`. Kalderen skal disponere den. Skal filen gemmes, gælder `files.md`.
- Gruppen `Ollama` og gruppen `Speaches` har begge en `ListModelsResponseDto`. Brug et alias i `using`, når begge skal bruges i samme fil (som i `IAiGatewayService`).
- Standardværdierne (`DefaultChatModel` osv.) læses ind i `AiGatewaySettings`, men servicen udfylder dem ikke automatisk i requests.
- Gatewayens spec beskriver ikke 200-svaret for flere endpoints (fx `Keys/GetById`, `Rollover`, `GetAuditLog`, `KnowledgeBase/CreateGroup`, `GetDocumentText`, `RagChat`, `AgentChat`). DTO'erne er i stedet testet mod den kørende gateway (13-10-2026).
- **Dokumentbehandling er asynkron:** `UploadDocumentAsync` svarer straks (202) med `Status = "Processing"`. Senere bliver status `Indexed` eller `Failed` (med `ErrorMessage`). Et lille dokument tog over 2 minutter under testen. Indtil dokumentet er `Indexed`, findes det ikke i `Search`/`RagChat`/`AgentChat`, `GetDocumentTextAsync` giver `Text = null`, og `ExportDocumentMarkdownAsync` kaster `AiGatewayException` med 409.
- `ExportDocumentMarkdownAsync` returnerer `DocumentMarkdownResponseDto` med teksten og gatewayens headers: `Source` er `Structure`, `LlmPending` (en LLM forbedrer layoutet om lidt) eller `Llm`, og `LlmProgress` (fx `12/50`), mens LLM'en arbejder.
- **`AgentChatAsync` er langsom:** 400-560 sekunder pr. kald under testen (13-10-2026), derfor er `AiGateway:RequestTimeoutSeconds` sat til 900. Klienten, der kalder et endpoint oven på den, skal også have en lang nok timeout. Svaret har `Status = "NeedsClarification"` (spørgsmål i `Message` og `Questions`, og så skal brugerens svar sendes med hele samtalen igen) eller `"Answered"`. Med `SkipClarification = true` stiller agenten ingen spørgsmål.
- `SpeachesLoadModelAsync` hang i 600 sekunder og tog Speaches ned under testen (12-10-2026). Brug den med forsigtighed.
- `OllamaEmbedAsync` giver 501 med en chatmodel som `gemma4:12b`. Brug en embedding-model (fx `nomic-embed-text`).
- Fejl i Speaches selv (12-10-2026): `SpeachesChatCompletionsAsync` giver 500, og `SpeachesCreateSpeechEmbeddingAsync` og `SpeachesDiarizeAsync` giver 404, fordi Speaches-versionen bag gatewayen ikke har de endpoints.
