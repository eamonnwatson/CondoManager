param(
    [Parameter(Mandatory=$true)]
    [string]$Version
)

docker buildx build --platform linux/arm64 -f ./src/CondoScope.Web/Dockerfile -t condoscope-web:$Version --build-arg VERSION=$Version .
docker save "condoscope-web:$Version" | gzip > condoscope-web_$Version.tar.gz

