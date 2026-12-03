# ---------- Этап 1: сборка клиента Blazor WebAssembly ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Файлы проектов для кэширования restore (Web ссылается на Shared, Shared может ссылаться на Domain)
COPY src/TaskFlow.Domain/TaskFlow.Domain.csproj src/TaskFlow.Domain/
COPY src/TaskFlow.Shared/TaskFlow.Shared.csproj src/TaskFlow.Shared/
COPY src/TaskFlow.Web/TaskFlow.Web.csproj src/TaskFlow.Web/
RUN dotnet restore src/TaskFlow.Web/TaskFlow.Web.csproj

# Исходный код
COPY src/TaskFlow.Domain/ src/TaskFlow.Domain/
COPY src/TaskFlow.Shared/ src/TaskFlow.Shared/
COPY src/TaskFlow.Web/ src/TaskFlow.Web/

# Результат: статические файлы в /app/publish/wwwroot
RUN dotnet publish src/TaskFlow.Web/TaskFlow.Web.csproj -c Release -o /app/publish

# ---------- Этап 2: nginx отдаёт статические файлы ----------
FROM nginx:1.27-alpine AS final

# Наша конфигурация сайта заменяет конфигурацию по умолчанию
COPY src/TaskFlow.Web/nginx.conf /etc/nginx/conf.d/default.conf

# Опубликованный клиент
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html

# Конфигурация клиента для Docker: пустой ApiBaseUrl = тот же origin;
# удаляем предсжатые копии исходного appsettings.json, чтобы не отдать старое значение
COPY src/TaskFlow.Web/appsettings.Docker.json /usr/share/nginx/html/appsettings.json
RUN rm -f /usr/share/nginx/html/appsettings.json.br /usr/share/nginx/html/appsettings.json.gz

EXPOSE 80
