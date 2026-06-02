# ── Stage 1: build .NET ──────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/ .
RUN dotnet publish FineTuning.API/FineTuning.API.csproj -c Release -o /app/publish

# ── Stage 2: runtime (.NET + Python) ─────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final

# Install Python 3 (mock mode only; real training needs GPU base image)
RUN apt-get update && \
    apt-get install -y --no-install-recommends python3 python3-pip curl && \
    apt-get clean && rm -rf /var/lib/apt/lists/*

# Ollama CLI for model registration
RUN curl -fsSL https://ollama.com/install.sh | sh || true

WORKDIR /app
COPY --from=build /app/publish .
COPY finetune/ /app/finetune/
COPY data/     /data/

RUN mkdir -p /data

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "FineTuning.API.dll"]
