FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY *.csproj ./
RUN dotnet restore

COPY . .

RUN dotnet publish -c Release -o /app/publish

RUN dotnet tool install --tool-path /tools dotnet-ef --version 10.0.13

RUN mkdir -p /app/migrations

RUN ASPNETCORE_ENVIRONMENT=Production \
    ConnectionStrings__DefaultConnection="Server=localhost;Database=RestaurantSim;Integrated Security=True;TrustServerCertificate=True;" \
    /tools/dotnet-ef migrations bundle --output /app/migrations/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app

COPY --from=build /app/publish .
COPY --from=build /app/migrations/efbundle .

EXPOSE 8080

ENTRYPOINT ["dotnet", "RestaurantSim.dll"]