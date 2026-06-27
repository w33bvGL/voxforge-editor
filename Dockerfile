FROM mcr.microsoft.com/dotnet/sdk:9.0-alpine AS restore
WORKDIR /src

COPY VoxForge.sln .
COPY src/VoxForge.Core/VoxForge.Core.csproj               src/VoxForge.Core/
COPY src/VoxForge.Render/VoxForge.Render.csproj           src/VoxForge.Render/
COPY src/VoxForge.App/VoxForge.App.csproj                 src/VoxForge.App/
COPY src/VoxForge.AI/VoxForge.AI.csproj                   src/VoxForge.AI/
COPY tests/VoxForge.Core.Tests/VoxForge.Core.Tests.csproj tests/VoxForge.Core.Tests/

RUN dotnet restore --locked-mode

FROM restore AS build
COPY . .
RUN dotnet build -c Release --no-restore

FROM build AS test
RUN dotnet test tests/VoxForge.Core.Tests \
        -c Release \
        --no-build \
        --logger "console;verbosity=minimal" \
        --results-directory /test-results \

FROM build AS release
ARG RID=linux-musl-x64
RUN dotnet publish src/VoxForge.App \
        -c Release \
        --no-build \
        -r "$RID" \
        --self-contained true \
        -p:PublishSingleFile=true \
        -p:PublishTrimmed=true \
        -o /out

FROM alpine:3.21 AS artifacts
WORKDIR /out
COPY --from=release /out .
