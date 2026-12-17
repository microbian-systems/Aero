# .NET SDK 11.0.100, pinned by digest rather than a mutable tag.
FROM mcr.microsoft.com/dotnet/sdk:11.0.100@sha256:df45bb838cf806ad4436aac1bf2246187824dd6b87c7c6d08b35238a33a57112
RUN apt-get update && apt-get install -y --no-install-recommends \
    tesseract-ocr tesseract-ocr-eng libfontconfig1 fonts-dejavu-core \
    && apt-get clean
WORKDIR /work
COPY Directory.Packages.props ./
COPY src/Directory.Build.props ./src/
COPY src/Aero.Documents/ ./src/Aero.Documents/
COPY src/Aero.Documents.Ocr/ ./src/Aero.Documents.Ocr/
COPY src/Aero.Documents.PdfToImage/ ./src/Aero.Documents.PdfToImage/
COPY Tests/Aero.Documents.Ocr.Smoke/ ./tests/Aero.Documents.Ocr.Smoke/
RUN dotnet restore tests/Aero.Documents.Ocr.Smoke/Aero.Documents.Ocr.Smoke.csproj --locked-mode \
    && dotnet build tests/Aero.Documents.Ocr.Smoke/Aero.Documents.Ocr.Smoke.csproj \
        -c Release --no-restore --nologo -warnaserror \
    && tesseract --version
# Only trusted source/dependency installation runs as root; OCR execution never does.
USER 65532:65532
ENTRYPOINT ["dotnet", "tests/Aero.Documents.Ocr.Smoke/bin/Release/net11.0/Aero.Documents.Ocr.Smoke.dll"]
