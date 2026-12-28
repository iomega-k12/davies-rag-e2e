# Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY . .
RUN dotnet publish src/Rag.Cli -c Release -o /app

# Run
FROM mcr.microsoft.com/dotnet/runtime:10.0
# The Tesseract package brings its own Linux files, and they need these libraries from Ubuntu.
RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        libarchive13t64 libcurl4t64 libgif7 libgomp1 libjpeg-turbo8 libopenjp2-7 \
        libpng16-16t64 libtiff6 libwebp7 libwebpmux3 \
    && rm -rf /var/lib/apt/lists/*

# The data folder is mounted here by docker-compose.yml. The settings arrive as environment variables.
ENV RAG_ROOT=/rag
WORKDIR /app
COPY --from=build /app .
# A user without administrator rights, defined by Microsoft's image.
USER $APP_UID
ENTRYPOINT ["dotnet", "Rag.Cli.dll"]
CMD ["schedule"]
