FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY house-training-tracking.csproj .

RUN dotnet restore "house-training-tracking.csproj"

COPY . .


RUN dotnet publish "house-training-tracking.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

RUN mkdir -p /app/data && \
    touch /app/data/training.db && \
    chmod 666 /app/data/training.db && \
    chmod -R 777 /app/data

RUN apt-get update && apt-get install -y libldap-2.5-0

EXPOSE 8200

ENV ASPNETCORE_ENVIRONMENT Production

ENTRYPOINT ["dotnet", "house-training-tracking.dll", "--urls", "http://0.0.0.0:8200"]
