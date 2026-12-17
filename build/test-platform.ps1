$ErrorActionPreference = 'Stop'
$projects = @(
    'Aero.Services.Mail.Tests'
    'Aero.Auth.Sable.Tests'
    'Aero.Core.AzureStorage.Tests'
    'Aero.SignalR.Tests'
    'Aero.Documents.Tests'
    'Aero.Storage.Tests'
    'Aero.DataStructures.Tests'
)
foreach ($project in $projects) {
    dotnet run --project "$PSScriptRoot/../Tests/$project/$project.csproj" --configuration Release
    if ($LASTEXITCODE) { throw "$project failed" }
}
