FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
RUN apt-get update && apt-get install -y ffmpeg && rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["MyShorts.API/MyShorts.API.csproj", "MyShorts.API/"]
COPY ["MyShorts.Data/MyShorts.Data.csproj", "MyShorts.Data/"]
COPY ["MyShorts.ML/MyShorts.ML.csproj", "MyShorts.ML/"]
RUN dotnet restore "MyShorts.API/MyShorts.API.csproj"
COPY . .
WORKDIR "/src/MyShorts.API"
RUN dotnet build "MyShorts.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "MyShorts.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
RUN mkdir -p /app/storage/videos /app/storage/thumbnails /app/storage/derivatives /app/storage/models
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "MyShorts.API.dll"]
