# Built from the repository folder: docker compose build api
# Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY . .
# The cache keeps the packages between builds, so only the first one downloads them.
RUN --mount=type=cache,target=/root/.nuget/packages dotnet publish src/api/Rag.Api -c Release -o /app

# Run
FROM mcr.microsoft.com/dotnet/aspnet:10.0
# docker-compose.yml mounts the reranker model here. The settings arrive as environment variables.
ENV RAG_ROOT=/rag
WORKDIR /app
COPY --from=build /app .
# A user without administrator rights, defined by Microsoft's image. It listens on port 8080.
USER $APP_UID
ENTRYPOINT ["dotnet", "Rag.Api.dll"]
