FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ProjectReviewScheduling.API/ProjectReviewScheduling.API.csproj", "ProjectReviewScheduling.API/"]
COPY ["ProjectReviewScheduling.Application/ProjectReviewScheduling.Application.csproj", "ProjectReviewScheduling.Application/"]
COPY ["ProjectReviewScheduling.Infrastructure/ProjectReviewScheduling.Infrastructure.csproj", "ProjectReviewScheduling.Infrastructure/"]
COPY ["ProjectReviewScheduling.Domain/ProjectReviewScheduling.Domain.csproj", "ProjectReviewScheduling.Domain/"]
RUN dotnet restore "ProjectReviewScheduling.API/ProjectReviewScheduling.API.csproj"
COPY . .
WORKDIR "/src/ProjectReviewScheduling.API"
RUN dotnet publish "ProjectReviewScheduling.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ProjectReviewScheduling.API.dll"]