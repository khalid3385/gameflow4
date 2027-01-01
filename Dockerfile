# GameFlow: one image with the React frontend and the ASP.NET Core API.
# Build from the repository root:  docker build -t gameflow .

# 1) Build the React app
FROM node:24-slim AS frontend
WORKDIR /app
COPY RestaurantSim-frontend/package*.json ./
RUN npm ci
COPY RestaurantSim-frontend/ ./
RUN npm run build

# 2) Publish the API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src
COPY RestaurantSim-backend/RestaurantSim.csproj RestaurantSim-backend/
RUN dotnet restore RestaurantSim-backend/RestaurantSim.csproj
COPY RestaurantSim-backend/ RestaurantSim-backend/
RUN dotnet publish RestaurantSim-backend/RestaurantSim.csproj -c Release -o /app/publish --no-restore

# 3) Runtime image
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /app/publish .
COPY --from=frontend /app/dist ./wwwroot

# Azure terminates HTTPS in front of the container and forwards plain HTTP.
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
EXPOSE 8080

ENTRYPOINT ["dotnet", "RestaurantSim.dll"]
