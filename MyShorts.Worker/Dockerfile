FROM mcr.microsoft.com/dotnet/runtime:8.0 AS base
WORKDIR /app
RUN apt-get update && apt-get install -y ffmpeg && rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["MyShorts.Worker/MyShorts.Worker.csproj", "MyShorts.Worker/"]
COPY ["MyShorts.Data/MyShorts.Data.csproj", "MyShorts.Data/"]
COPY ["MyShorts.ML/MyShorts.ML.csproj", "MyShorts.ML/"]
RUN dotnet restore "MyShorts.Worker/MyShorts.Worker.csproj"
COPY . .
WORKDIR "/src/MyShorts.Worker"
RUN dotnet build "MyShorts.Worker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "MyShorts.Worker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
RUN mkdir -p /app/storage/videos /app/storage/thumbnails /app/storage/derivatives /app/storage/models
ENTRYPOINT ["dotnet", "MyShorts.Worker.dll"]
