# Phase 8: REST API

**What's new:** the assistant is a service. An agent writes the answers and has tools for weather, time and preferences. Chats are saved, and survive a restart.

## Open these files

| File | Shows |
|---|---|
| `src\api\Rag.Api\Chats\ChatService.cs` | One message from start to end. Both message endpoints use it |
| `src\api\Rag.Api\Agent\RagContextProvider.cs` | Where RAG meets the agent |
| `src\api\Rag.Api\Agent\AgentAnswerWriter.cs` | The only step that the agent replaces |
| `src\api\Rag.Api\Agent\AssistantTools.cs` | Tools whose results are numbered and checked like documents |
| `src\Rag.Core\Answering\IAnswerWriter.cs` | How the command line and the API share everything else |

## Try it

In the browser: <http://127.0.0.1:5080/swagger>. The users are `maria.lopez` (US), `lukas.weber` (EU) and `ananya.rao` (executive).

In PowerShell, follow a reply as a stream:

```powershell
$chat = New-Guid
$api = "http://127.0.0.1:5080/api/users/maria.lopez/chats/$chat/messages"
curl.exe -N "$api/stream" -H "Content-Type: application/json" -d '{"text":"What is the deductible for hail in the home policy?"}'
docker compose restart api
docker compose up -d --no-build --wait api
curl.exe -N "$api/stream" -H "Content-Type: application/json" -d '{"text":"And for wind?"}'
```

Then try the tools and the access rules:

```powershell
$body = { param($text) @{ text = $text } | ConvertTo-Json }
(Invoke-RestMethod $api -Method Post -ContentType application/json -Body (& $body 'Remember that I prefer Fahrenheit')).text
(Invoke-RestMethod $api -Method Post -ContentType application/json -Body (& $body 'Weather in Pune?')).text
(Invoke-RestMethod $api -Method Post -ContentType application/json -Body (& $body 'What was the net profit in 2025?')).text
Invoke-RestMethod "http://127.0.0.1:5080/api/users/lukas.weber/chats/$chat" -SkipHttpErrorCheck
Invoke-RestMethod http://127.0.0.1:5080/health/ready
```

**Point out:**

- The first step arrives at once. The text comes only after the step "Check".
- After the restart, "And for wind?" still works: the chat was read from SQL Server.
- Maria doesn't learn the net profit, and Lukas gets 404 for her chat, as if it didn't exist.
- `docker compose logs api` shows steps and times, but no question and no answer.

**Next:** `/phase-09` puts a user interface in front of it.
