# Production image of Equipment Booking: the ASP.NET Core API serves the built React application
# from wwwroot, so the browser uses a single origin for the pages and the API.

# 1. Frontend: install the locked dependencies and build the static files.
FROM node:26-alpine AS frontend
WORKDIR /src/frontend
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY frontend/ ./
RUN npm run build

# 2. Backend: restore with the project files only (cached layer), then publish the API.
#    The SDK version matches backend/global.json, so the image builds exactly like CI.
FROM mcr.microsoft.com/dotnet/sdk:10.0.403 AS backend
WORKDIR /src
COPY .editorconfig ./
COPY backend/global.json backend/Directory.Build.props backend/Directory.Packages.props backend/
COPY backend/src/EquipmentBooking.Domain/EquipmentBooking.Domain.csproj backend/src/EquipmentBooking.Domain/
COPY backend/src/EquipmentBooking.Application/EquipmentBooking.Application.csproj backend/src/EquipmentBooking.Application/
COPY backend/src/EquipmentBooking.Infrastructure/EquipmentBooking.Infrastructure.csproj backend/src/EquipmentBooking.Infrastructure/
COPY backend/src/EquipmentBooking.Api/EquipmentBooking.Api.csproj backend/src/EquipmentBooking.Api/
RUN dotnet restore backend/src/EquipmentBooking.Api/EquipmentBooking.Api.csproj
COPY backend/src/ backend/src/
RUN dotnet publish backend/src/EquipmentBooking.Api/EquipmentBooking.Api.csproj \
    --configuration Release --no-restore --output /app \
    -p:OpenApiGenerateDocuments=false -p:UseAppHost=false

# 3. Runtime: ASP.NET Core runtime only, running as the non-root user of the base image.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
ARG APP_VERSION=local
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    Hosting__Version=${APP_VERSION}
COPY --from=backend /app ./
COPY --from=frontend /src/frontend/dist ./wwwroot
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "EquipmentBooking.Api.dll"]
