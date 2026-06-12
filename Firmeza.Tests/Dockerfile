FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Firmeza.sln ./
COPY Firmeza/Firmeza.csproj Firmeza/
COPY Firmeza.Api/Firmeza.Api.csproj Firmeza.Api/
COPY Firmeza.Frontend/Firmeza.Frontend.csproj Firmeza.Frontend/
COPY Firmeza.Tests/Firmeza.Tests.csproj Firmeza.Tests/

RUN dotnet restore Firmeza.sln

COPY . .
RUN dotnet build Firmeza.Tests/Firmeza.Tests.csproj -c Release --no-restore

ENTRYPOINT ["dotnet", "test", "Firmeza.Tests/Firmeza.Tests.csproj", "-c", "Release", "--no-build", "--verbosity", "normal"]
