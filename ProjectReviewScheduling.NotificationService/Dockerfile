FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5300

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ProjectReviewScheduling.NotificationService/ProjectReviewScheduling.NotificationService.csproj", "ProjectReviewScheduling.NotificationService/"]
RUN dotnet restore "ProjectReviewScheduling.NotificationService/ProjectReviewScheduling.NotificationService.csproj"
COPY . .
WORKDIR "/src/ProjectReviewScheduling.NotificationService"
RUN dotnet publish "ProjectReviewScheduling.NotificationService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ProjectReviewScheduling.NotificationService.dll"]
