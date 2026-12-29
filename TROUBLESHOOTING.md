# Troubleshooting

Find the message you see, or the closest one.

## Settings and Azure

| Message | What to do |
|---|---|
| `No settings found` | Copy `.env.example` to `.env` and fill in your values |
| `Missing in .env: ...` | Fill in the settings it names. A value that still contains `<` counts as missing |
| `AZURE_OPENAI_ENDPOINT in .env isn't a valid address` | Use the full address, as in `.env.example`: it starts with `https://` and ends with `/openai/v1/` |
| `Azure rejected the key` | Copy the key again. Check that the key and the endpoint belong to the same resource |
| `Azure can't find the deployment` | Use the deployment's name, which can differ from the model's name. Check that the endpoint ends with `/openai/v1/` |
| `Your question couldn't be checked` or `The answer couldn't be checked` | Try again. If it happens often, the limit of a deployment in Azure is too low. Unchecked answers are never shown |
| `Azure is receiving too many requests` | Wait a minute. If it happens often, raise the limit of the deployment in Azure |
| `Can't reach Azure` | Check your connection, VPN or proxy, and the endpoint |

## Docker, Qdrant and Redis

First look at `docker compose ps --all`. `database-setup` and `first-ingest` are jobs: "Exited (0)" is right for them, and any other number is a problem.

| Message | What to do |
|---|---|
| `service "first-ingest" didn't complete successfully` | `docker compose logs first-ingest` says why. Often it is the Azure key, the endpoint or the name of a deployment |
| `service "database-setup" didn't complete successfully` | The passwords are missing or don't fit the stored database. Run `pwsh scripts\setup.ps1`, and see "SQL Server never becomes ready" below |
| `Can't reach Qdrant` | Run `docker compose up -d`. Then check `QDRANT_HOST` and `QDRANT_PORT`, if you set them |
| `Can't reach Redis` | Run `docker compose up -d`. Then check `REDIS_HOST` and `REDIS_PORT`, if you set them. `ask` also works without Redis |
| `Can't use the customer database` | Run `docker compose up -d`. The first time, run `pwsh scripts\database\initialize.ps1`. Only questions about customers need it |
| `Missing in .env: SQL_READER_PASSWORD` or `SQL_APP_PASSWORD` | Run `pwsh scripts\database\initialize.ps1` |
| The API answers 502 | `docker compose logs api` names the kind of error, and <http://127.0.0.1:5080/health/ready> shows which service is down |
| The build says that `Rag.Core.dll` is used by another process | The API is still running from the same folder. Stop it, then build again |
| SQL Server never becomes ready | If you changed or lost `SQL_SA_PASSWORD`, the stored database still has the old one. `docker compose rm -sf sqlserver`, then `docker volume rm enterprise-rag_sqlserver_data` deletes it. Then run the script again |
| "Online search is switched off" in an answer | Write your key into `.env` as `SERPER_API_KEY`, and don't use `--no-web` |
| The step "Online" says "not available" | Check the key, your connection, and whether your free searches at Serper are used up. The other sources still answer |
| Docker can't connect, or mentions a missing pipe or daemon | Start Docker Desktop and wait until it is ready |
| `port is already allocated` | Another program uses port 3000, 5080, 6333, 6334, 6379 or 14330. `docker ps` shows whether it is another Qdrant or Redis |
| Compose can't find `.env` | Create it first. The pipeline container needs it |

## Storing documents

| Message or problem | What to do |
|---|---|
| `Unchanged`, but you changed the code that splits documents | Run `ingest --force`, then `purge --yes`. The app compares PDFs, not code |
| `The folder '...' isn't listed in folders.json` | Move the PDF to a known folder, or add its folder to `src\Rag.Core\Configuration\folders.json` |
| `File not found: ....json` | Every PDF needs a JSON file with the same name and at least a title. Copy one from the same folder |
| `No PDFs found in ... Nothing was changed.` | The `data` folder is missing or empty. Restore it with Git |
| `Not read, only an image: page ...` | That page is a picture in a normal PDF. OCR runs only when the whole PDF has no text |
| `Tesseract can't start` | Outside Windows, install the libraries listed in the `Dockerfile`, or use the container |
| A file is in use or can't be opened | Close the PDF in other programs and try again |

## Searching

| Message or problem | What to do |
|---|---|
| `Nothing is stored yet` or `The keyword index is missing` | Run `ingest` |
| `No relevant results` | The documents may not contain the answer, or this user may not see it. Try `--user exec` to find out |
| A code such as `HO-120` isn't first | Add `--mode keyword`, or ask a full question |
| Old amounts appear | Read the title. The 2009 edition of the home policy is stored on purpose |
| The help appears instead of results | Put the options before the question, and the question in quotes. `--user` is required |

## Asking

| Message or problem | What to do |
|---|---|
| `Cache ... not available, so not used` | Redis isn't running. The answer is still right, only slower. Run `docker compose up -d` |
| You want a new answer, not a stored one | Add `--no-cache`, or run `cache --clear` to delete all of them |
| The same question isn't answered from the cache | Another user or filter, a changed document or prompt, or a restart of Redis. All of these are intended |

## The user interface

| Problem | What to do |
|---|---|
| "Cannot reach the server" | The API isn't running or not ready. Look at `docker compose ps`, then `docker compose logs api` |
| "There is no user with this ID" | Use `maria.lopez`, `lukas.weber` or `ananya.rao`. New users can't be created |
| `http://127.0.0.1:3000` doesn't open | Another program may use port 3000. Stop it, or change the port of `ui` in `docker-compose.yml` |
| It doesn't show a change to the code | `docker compose up -d --build ui`. While you develop, run `npm ci` once and `npm run dev` in `src\ui`, with the container `ui` stopped |

## The container

| Problem | What to do |
|---|---|
| It didn't start with `docker compose up -d` | It starts only with `docker compose --profile pipeline up -d --build` |
| It ignores changes to the code or `folders.json` | Run the same command again. `--build` makes a new image |
| It ignores changes to `.env` | Run the same command again. A restart isn't enough |
| It runs at the wrong hour | The default time zone is UTC. Set `PIPELINE_TIME_ZONE`, for example to `Europe/Berlin` |

See what it is doing:

```powershell
docker compose logs -f pipeline
```

## Start again from nothing

This deletes everything stored in Qdrant, the customer database, and all chats and preferences. Your PDFs stay, and are stored again:

```powershell
docker compose --profile pipeline down -v
pwsh scripts\setup.ps1
```

## Still stuck?

Open an issue with the command you ran and the full message. Remove keys, endpoints and personal data first.
