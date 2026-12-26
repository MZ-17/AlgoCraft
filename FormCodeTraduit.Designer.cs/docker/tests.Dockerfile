# Tests du coeur d'AlgoCraft : langage, exécution, et traductions compilées puis exécutées
# en C, C++, C#, Java, JavaScript et Python. Rien d'autre que Docker à installer.
FROM mcr.microsoft.com/dotnet/sdk:8.0
RUN apt-get update \
 && apt-get install -y --no-install-recommends gcc g++ libc6-dev nodejs python3 default-jdk-headless \
 && rm -rf /var/lib/apt/lists/*
ENV LANG=C.UTF-8 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
WORKDIR /src
COPY Directory.Build.props Directory.Build.targets PlateformeWindows.cs ./
COPY AlgoCraft.Core/ AlgoCraft.Core/
COPY AlgoCraft.Core.Tests/ AlgoCraft.Core.Tests/
COPY ["AlgoCraft version 2.0/Examples/", "AlgoCraft version 2.0/Examples/"]
COPY ["AlgoCraft version 2.0/Exercices/", "AlgoCraft version 2.0/Exercices/"]
RUN dotnet build AlgoCraft.Core.Tests/AlgoCraft.Core.Tests.csproj -c Release
CMD ["dotnet", "test", "AlgoCraft.Core.Tests/AlgoCraft.Core.Tests.csproj", "-c", "Release", "--no-build"]
