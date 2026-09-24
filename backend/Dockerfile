# syntax=docker/dockerfile:1

# ─── Stage 1: Build ──────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution + project files trước để tận dụng layer cache
COPY backend.slnx ./
COPY Domain/Domain.csproj Domain/
COPY Application/Application.csproj Application/
COPY Infrastructure/Infrastructure.csproj Infrastructure/
COPY WebApi/WebApi.csproj WebApi/

RUN dotnet restore WebApi/WebApi.csproj

COPY . .
RUN dotnet publish WebApi/WebApi.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ─── Stage 2: Dev (hot-reload) ───────────────────────────────
# Dùng bởi docker-compose.yml. Mount ./backend vào /src để `dotnet watch`
# biên dịch lại khi file thay đổi — không cần rebuild image.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS dev
WORKDIR /src

RUN dotnet tool install --global dotnet-ef --version 9.0.6
# DOTNET_WATCH_RESTART_ON_RUDE_EDIT: container không có TTY để trả lời prompt
# "Restart is needed" ⇒ không có biến này, app tiếp tục chạy code CŨ (F-023).
ENV PATH="$PATH:/root/.dotnet/tools" \
    DOTNET_USE_POLLING_FILE_WATCHER=1 \
    DOTNET_WATCH_RESTART_ON_RUDE_EDIT=true \
    ASPNETCORE_URLS=http://+:5000 \
    ASPNETCORE_ENVIRONMENT=Development

EXPOSE 5000
CMD ["dotnet", "watch", "--project", "WebApi/WebApi.csproj", "run", "--urls", "http://+:5000"]

# ─── Stage 3: Runtime (production) ───────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

# curl dùng cho healthcheck của compose. Cài lúc CÒN là root.
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/*

# Tài khoản không đặc quyền.
# aspnet:10.0 dựa trên Ubuntu 24.04: KHÔNG có addgroup/adduser (Debian/Alpine),
# dùng groupadd/useradd của gói passwd có sẵn.
RUN groupadd --system --gid 1001 appgroup \
 && useradd  --system --uid 1001 --gid appgroup --no-create-home --shell /usr/sbin/nologin appuser

WORKDIR /app
COPY --from=build --chown=appuser:appgroup /app/publish .

# BẮT BUỘC: Serilog ghi vào /var/log/vitale (xem Program.cs).
# Không tạo + chown thư mục này thì app sẽ crash khi chạy non-root.
RUN mkdir -p /var/log/vitale \
 && chown -R appuser:appgroup /var/log/vitale

USER appuser

EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000 \
    DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE=false \
    DOTNET_RUNNING_IN_CONTAINER=true

# Migration KHÔNG chạy ở đây — nó là bước riêng trong pipeline deploy
# (xem scripts/migrate.sh và TASK-09).
ENTRYPOINT ["dotnet", "WebApi.dll"]
