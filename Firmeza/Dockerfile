FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Firmeza.sln ./
COPY Firmeza/Firmeza.csproj Firmeza/
COPY Firmeza.Api/Firmeza.Api.csproj Firmeza.Api/
COPY Firmeza.Frontend/Firmeza.Frontend.csproj Firmeza.Frontend/
COPY Firmeza.Tests/Firmeza.Tests.csproj Firmeza.Tests/

RUN dotnet restore Firmeza/Firmeza.csproj

COPY . .
RUN dotnet publish Firmeza/Firmeza.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .

RUN mkdir -p /app/wwwroot/recibos && chown -R $APP_UID /app
USER $APP_UID

ENTRYPOINT ["dotnet", "Firmeza.dll"]
