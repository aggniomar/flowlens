# syntax=docker/dockerfile:1
# FlowLens in one image: the .NET API also serves the built React site, so both share one address
# (the refresh cookie is SameSite=Strict: it needs that).

# 1. Build the site (static files)
FROM node:lts-slim AS frontend
WORKDIR /src
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build
# /version.txt tells which commit is online.
ARG COMMIT=local
RUN echo "$COMMIT" > dist/version.txt

# 2. Build the API. The project files come first: packages are downloaded again only when they change.
# Same folders as in the repository: .editorconfig exempts the generated migrations from the strict rules by path.
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS backend
WORKDIR /repo
COPY .editorconfig ./
WORKDIR /repo/backend
COPY backend/Directory.Build.props ./
COPY backend/src/FlowLens.Domain/FlowLens.Domain.csproj src/FlowLens.Domain/
COPY backend/src/FlowLens.Application/FlowLens.Application.csproj src/FlowLens.Application/
COPY backend/src/FlowLens.Infrastructure/FlowLens.Infrastructure.csproj src/FlowLens.Infrastructure/
COPY backend/src/FlowLens.Api/FlowLens.Api.csproj src/FlowLens.Api/
RUN dotnet restore src/FlowLens.Api
COPY backend/src/ src/
RUN dotnet publish src/FlowLens.Api -c Release --no-restore -o /app

# 3. The image that runs: no SDK, no Node, no source code
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /app ./
COPY --from=frontend /src/dist ./wwwroot
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=10000 \
    Database__MigrateOnStart=true \
    ReverseProxy__Enabled=true
EXPOSE 10000
# Not root: a flaw in the app gives no control over the container.
USER $APP_UID
ENTRYPOINT ["dotnet", "FlowLens.Api.dll"]
