FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY OfferSystem.sln ./
COPY src/OfferSystem.Api/OfferSystem.Api.csproj src/OfferSystem.Api/
COPY src/OfferSystem.BuildingBlocks/OfferSystem.BuildingBlocks.csproj src/OfferSystem.BuildingBlocks/
COPY src/OfferSystem.Modules.Approvals/OfferSystem.Modules.Approvals.csproj src/OfferSystem.Modules.Approvals/
COPY src/OfferSystem.Modules.Offers/OfferSystem.Modules.Offers.csproj src/OfferSystem.Modules.Offers/
COPY src/OfferSystem.Modules.Pricing/OfferSystem.Modules.Pricing.csproj src/OfferSystem.Modules.Pricing/

RUN dotnet restore OfferSystem.sln

COPY src/ src/

RUN dotnet publish src/OfferSystem.Api/OfferSystem.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
EXPOSE 5175
ENV ASPNETCORE_URLS=http://0.0.0.0:5175
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "OfferSystem.Api.dll"]
