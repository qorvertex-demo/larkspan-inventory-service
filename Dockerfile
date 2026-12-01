FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Larkspan.Inventory.sln ./
COPY src/Larkspan.Inventory/Larkspan.Inventory.csproj src/Larkspan.Inventory/
COPY tests/Larkspan.Inventory.Tests/Larkspan.Inventory.Tests.csproj tests/Larkspan.Inventory.Tests/
RUN dotnet restore
COPY . .
RUN dotnet test --no-restore && \
    dotnet publish src/Larkspan.Inventory -c Release --no-restore -o /out

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Larkspan.Inventory.dll"]
