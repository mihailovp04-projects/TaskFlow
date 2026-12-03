# ---------- Этап 1: сборка (SDK ~900 МБ, в финальный образ не попадает) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Сначала только файлы проектов: слой restore берётся из кэша,
# пока не изменились зависимости (PackageReference / ProjectReference)
COPY src/TaskFlow.Domain/TaskFlow.Domain.csproj src/TaskFlow.Domain/
COPY src/TaskFlow.Shared/TaskFlow.Shared.csproj src/TaskFlow.Shared/
COPY src/TaskFlow.Infrastructure/TaskFlow.Infrastructure.csproj src/TaskFlow.Infrastructure/
COPY src/TaskFlow.Api/TaskFlow.Api.csproj src/TaskFlow.Api/
RUN dotnet restore src/TaskFlow.Api/TaskFlow.Api.csproj

# Теперь исходный код только нужных проектов (изменения в TaskFlow.Web не сбрасывают кэш API)
COPY src/TaskFlow.Domain/ src/TaskFlow.Domain/
COPY src/TaskFlow.Shared/ src/TaskFlow.Shared/
COPY src/TaskFlow.Infrastructure/ src/TaskFlow.Infrastructure/
COPY src/TaskFlow.Api/ src/TaskFlow.Api/

# Публикация Release-сборки; restore уже выполнен выше
RUN dotnet publish src/TaskFlow.Api/TaskFlow.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Этап 2: среда выполнения (только ASP.NET Core runtime) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Порт по умолчанию в образах .NET 8+ уже 8080; задаём явно, чтобы было видно в Dockerfile
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Копируем только результат публикации из этапа build
COPY --from=build /app/publish .

# Непривилегированный пользователь app (UID 1654), переменная APP_UID определена в базовом образе
USER $APP_UID

# Exec-форма: процесс dotnet получает PID 1 и корректно обрабатывает SIGTERM от docker stop
ENTRYPOINT ["dotnet", "TaskFlow.Api.dll"]
