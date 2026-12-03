FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props Finance.slnx ./
COPY src/Finance.Api/Finance.Api.csproj src/Finance.Api/
RUN dotnet restore src/Finance.Api/Finance.Api.csproj
COPY src/ src/
RUN dotnet publish src/Finance.Api/Finance.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_RUNNING_IN_CONTAINER=true
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Finance.Api.dll"]
