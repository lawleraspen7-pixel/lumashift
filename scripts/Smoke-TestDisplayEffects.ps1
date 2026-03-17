$ErrorActionPreference = "Stop"

$tempDir = Join-Path $env:TEMP "qs-smoketest"
if (Test-Path $tempDir) {
    Remove-Item $tempDir -Recurse -Force
}

dotnet new console -n qs-smoketest -o $tempDir -f net9.0 | Out-Null

$projectFile = Join-Path $tempDir "qs-smoketest.csproj"
$programFile = Join-Path $tempDir "Program.cs"

Set-Content -Path $projectFile -Value @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net9.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="C:\Users\lawle\OneDrive\Desktop\nvidia quick swapper\NvidiaQuickSwapper\NvidiaQuickSwapper.csproj" />
  </ItemGroup>
</Project>
'@

Set-Content -Path $programFile -Value @'
using NvidiaQuickSwapper.Models;
using NvidiaQuickSwapper.Services;

var service = new GammaRampColorService();
try
{
    var preset = new NvidiaPreset
    {
        Name = "Smoke Test",
        Brightness = 50,
        Contrast = 50,
        Gamma = 1.0,
        DigitalVibrance = 55,
        Hue = 0,
        Warmth = 0,
        Grayscale = 0,
        BlueReduction = 0
    };

    var apply = await service.ApplyPresetAsync(preset);
    await Task.Delay(400);
    var restore = await service.RestoreDefaultAsync();

    Console.WriteLine($"ApplySuccess={apply.Success}");
    Console.WriteLine($"ApplyPartial={apply.IsPrototypeMode}");
    Console.WriteLine($"ApplyMessage={apply.Message}");
    Console.WriteLine($"RestoreSuccess={restore.Success}");
    Console.WriteLine($"RestoreMessage={restore.Message}");
}
finally
{
    service.Dispose();
}
'@

dotnet run --project $tempDir
