FROM oven/bun:1 AS client-build
WORKDIR /src/Client
COPY Client/package.json Client/bun.lock ./
RUN bun install --frozen-lockfile
COPY Client/ ./
RUN bun run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api-build
WORKDIR /src
COPY Api/ Api/
COPY Infrastructure/ Infrastructure/
COPY Service/ Service/
RUN dotnet publish Api/Api.csproj --configuration Release --output /app/publish
COPY --from=client-build /src/Client/dist/ /app/publish/wwwroot/

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=api-build /app/publish/ ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "dotnet Api.dll --urls http://0.0.0.0:${PORT:-8080}"]
