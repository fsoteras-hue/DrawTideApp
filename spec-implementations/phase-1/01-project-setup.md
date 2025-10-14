# Phase 1.1: Project Setup and Infrastructure

## Overview
Establish the foundational project structure, CI/CD pipeline, and development environment for DrawTideApp library.

## Prerequisites
- .NET 8.0 SDK installed
- Visual Studio 2022 or VS Code with C# extension
- Git repository initialized
- NuGet account for package publishing (future)

## Implementation Steps

### Step 1: Create Solution Structure
```bash
# Create solution and projects
dotnet new sln -n DrawTideApp
dotnet new classlib -n DrawTideApp.Core
dotnet new classlib -n DrawTideApp.Algorithms
dotnet new xunit -n DrawTideApp.Tests
dotnet new console -n DrawTideApp.Samples

# Add projects to solution
dotnet sln add DrawTideApp.Core
dotnet sln add DrawTideApp.Algorithms  
dotnet sln add DrawTideApp.Tests
dotnet sln add DrawTideApp.Samples
```

### Step 2: Project References and Dependencies
```xml
<!-- DrawTideApp.Core.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <GeneratePackageOnBuild>true</GeneratePackageOnBuild>
    <PackageId>DrawTideApp.Core</PackageId>
    <Version>1.0.0-preview</Version>
    <Authors>DrawTideApp Team</Authors>
    <Description>Core library for processing hand-drawn images with line smoothing</Description>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="System.Drawing.Common" Version="8.0.0" />
    <PackageReference Include="SixLabors.ImageSharp" Version="3.0.2" />
    <ProjectReference Include="..\DrawTideApp.Algorithms\DrawTideApp.Algorithms.csproj" />
  </ItemGroup>
</Project>
```

### Step 3: Directory Structure
```
DrawTideApp/
├── src/
│   ├── DrawTideApp.Core/
│   │   ├── Interfaces/
│   │   ├── Models/
│   │   ├── Services/
│   │   └── Extensions/
│   ├── DrawTideApp.Algorithms/
│   │   ├── Detection/
│   │   ├── Smoothing/
│   │   └── Filtering/
├── tests/
│   └── DrawTideApp.Tests/
├── samples/
│   └── DrawTideApp.Samples/
├── docs/
└── assets/
    └── test-images/
```

### Step 4: Basic Logging and Configuration
```csharp
// DrawTideApp.Core/Services/Logger.cs
public interface IDrawTideLogger
{
    void LogDebug(string message);
    void LogInfo(string message);
    void LogWarning(string message);
    void LogError(string message, Exception? exception = null);
}

public class ConsoleLogger : IDrawTideLogger
{
    public void LogDebug(string message) => Console.WriteLine($"[DEBUG] {message}");
    public void LogInfo(string message) => Console.WriteLine($"[INFO] {message}");
    public void LogWarning(string message) => Console.WriteLine($"[WARN] {message}");
    public void LogError(string message, Exception? exception = null) => 
        Console.WriteLine($"[ERROR] {message} {exception?.Message}");
}
```

### Step 5: CI/CD Pipeline Setup (.github/workflows/ci.yml)
```yaml
name: CI/CD Pipeline

on:
  push:
    branches: [ main, develop ]
  pull_request:
    branches: [ main ]

jobs:
  test:
    runs-on: ubuntu-latest
    
    steps:
    - uses: actions/checkout@v4
    
    - name: Setup .NET
      uses: actions/setup-dotnet@v3
      with:
        dotnet-version: 8.0.x
        
    - name: Restore dependencies
      run: dotnet restore
      
    - name: Build
      run: dotnet build --no-restore
      
    - name: Test
      run: dotnet test --no-build --verbosity normal --collect:"XPlat Code Coverage"
      
    - name: Upload coverage to Codecov
      uses: codecov/codecov-action@v3
```

### Step 6: EditorConfig and Code Style
```ini
# .editorconfig
root = true

[*]
charset = utf-8
end_of_line = lf
insert_final_newline = true
indent_style = space
indent_size = 4

[*.{cs,csx,vb,vbx}]
indent_size = 4

[*.{json,yml,yaml}]
indent_size = 2
```

## Acceptance Criteria
- [ ] Solution builds successfully on Windows, macOS, and Linux
- [ ] All projects reference correct dependencies
- [ ] CI/CD pipeline runs and passes
- [ ] Code style and formatting rules are enforced
- [ ] Basic logging infrastructure is functional

## Estimated Time
- **Duration**: 1-2 days
- **Effort**: 8-16 hours

## Dependencies
- None (foundational task)

## Risks and Mitigations
- **Risk**: Dependency conflicts
  - *Mitigation*: Pin specific package versions, test on multiple platforms
- **Risk**: CI/CD setup complexity  
  - *Mitigation*: Start with basic pipeline, iterate and improve

## Next Steps
- Proceed to JPEG I/O implementation (02-jpeg-io.md)
- Set up test image assets for development
