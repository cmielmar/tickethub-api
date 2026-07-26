FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["TicketHub.Api/TicketHub.Api.csproj", "TicketHub.Api/"]
COPY ["TicketHub.Domain/TicketHub.Domain.csproj", "TicketHub.Domain/"]
COPY ["TicketHub.Infrastructure/TicketHub.Infrastructure.csproj", "TicketHub.Infrastructure/"]
RUN dotnet restore "TicketHub.Api/TicketHub.Api.csproj"

COPY . .
WORKDIR /src/TicketHub.Api
RUN dotnet publish -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "TicketHub.Api.dll"]
