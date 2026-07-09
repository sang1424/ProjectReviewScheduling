FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5200

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ProjectReviewScheduling.GrpcService/ProjectReviewScheduling.GrpcService.csproj", "ProjectReviewScheduling.GrpcService/"]
COPY ["ProjectReviewScheduling.Infrastructure/ProjectReviewScheduling.Infrastructure.csproj", "ProjectReviewScheduling.Infrastructure/"]
COPY ["ProjectReviewScheduling.Application/ProjectReviewScheduling.Application.csproj", "ProjectReviewScheduling.Application/"]
COPY ["ProjectReviewScheduling.Domain/ProjectReviewScheduling.Domain.csproj", "ProjectReviewScheduling.Domain/"]
RUN dotnet restore "ProjectReviewScheduling.GrpcService/ProjectReviewScheduling.GrpcService.csproj"
COPY . .
WORKDIR "/src/ProjectReviewScheduling.GrpcService"
RUN dotnet publish "ProjectReviewScheduling.GrpcService.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ProjectReviewScheduling.GrpcService.dll"]