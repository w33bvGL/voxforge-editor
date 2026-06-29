ARG DOTNET_VERSION=10.0
ARG ALPINE_VERSION=3.22
ARG RID=linux-musl-x64

# ----------------------------------------------------------------------------
# restore — only project manifests are copied so this layer is reused until a
#           .csproj / .sln actually changes.
# ----------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION}-alpine AS restore
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props ./

COPY VoxForge.sln .
COPY src/VoxForge.Core/VoxForge.Core.csproj                src/VoxForge.Core/
COPY src/VoxForge.Render/VoxForge.Render.csproj            src/VoxForge.Render/
COPY src/VoxForge.App/VoxForge.App.csproj                  src/VoxForge.App/
COPY src/VoxForge.AI/VoxForge.AI.csproj                    src/VoxForge.AI/
COPY tests/VoxForge.Core.Tests/VoxForge.Core.Tests.csproj  tests/VoxForge.Core.Tests/

RUN --mount=type=cache,target=/root/.nuget/packages,sharing=locked \
    dotnet restore -p:Configuration=Release

# ----------------------------------------------------------------------------
# build — compile everything.
# ----------------------------------------------------------------------------
FROM restore AS build
COPY . .
RUN --mount=type=cache,target=/root/.nuget/packages,sharing=locked \
    dotnet build -c Release --no-restore

# ----------------------------------------------------------------------------
# lint — check formatting without modifying sources (fails on drift).
# ----------------------------------------------------------------------------
FROM build AS lint
RUN dotnet format --verify-no-changes

# ----------------------------------------------------------------------------
# test — run the test projects. Results land in /test-results.
# ----------------------------------------------------------------------------
FROM build AS test
RUN --mount=type=cache,target=/root/.nuget/packages,sharing=locked \
    dotnet test tests/VoxForge.Core.Tests \
        -c Release \
        --no-build \
        --logger "console;verbosity=minimal" \
        --logger "trx;LogFileName=VoxForge.Core.Tests.trx" \
        --results-directory /test-results

# ----------------------------------------------------------------------------
# publish — self-contained single-file build for the target RID.
#           Does its own RID-specific restore+build (reliable for --self-contained).
# ----------------------------------------------------------------------------
FROM build AS publish
ARG RID
ARG PUBLISH_TRIMMED=false
RUN --mount=type=cache,target=/root/.nuget/packages,sharing=locked \
    dotnet publish src/VoxForge.App \
        -c Release \
        -r "${RID}" \
        --self-contained true \
        -p:PublishSingleFile=true \
        -p:PublishTrimmed=${PUBLISH_TRIMMED} \
        -p:IncludeNativeLibrariesForSelfExtract=true \
        -o /out

# ----------------------------------------------------------------------------
# runtime — minimal image that can launch the Avalonia/OpenGL GUI.
#           Run with X11 forwarding (the launcher script wires this up).
# ----------------------------------------------------------------------------
FROM alpine:${ALPINE_VERSION} AS runtime
RUN apk add --no-cache \
        libstdc++ libgcc icu-libs \
        fontconfig ttf-dejavu \
        libx11 libice libsm libxext libxi libxrandr libxcursor libxrender \
        mesa-gl mesa-egl mesa-dri-gallium
WORKDIR /app
COPY --from=publish /out/ ./
RUN addgroup -S vox && adduser -S vox -G vox && chown -R vox:vox /app
USER vox
ENV DOTNET_EnableWriteXorExecute=0 \
    DOTNET_gcServer=1
ENTRYPOINT ["/app/VoxForge.App"]

# ----------------------------------------------------------------------------
# artifacts — nothing but the published binaries, for host extraction:
#             docker build --target artifacts -o dist .
# ----------------------------------------------------------------------------
FROM scratch AS artifacts
COPY --from=publish /out/ /
