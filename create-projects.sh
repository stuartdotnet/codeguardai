#!/bin/bash

# CodeGuard AI - Project Creation Script
echo "Creating CodeGuard AI Solution Structure..."

# Create root directory
# mkdir -p CodeGuardAI
# cd CodeGuardAI

# Create directory structure
mkdir -p src
mkdir -p knowledge-base/security
mkdir -p knowledge-base/quality
mkdir -p knowledge-base/testing
mkdir -p sample-code/bad-examples
mkdir -p sample-code/good-examples
mkdir -p tests
mkdir -p docs
mkdir -p reports

# Create solution
dotnet new sln -n CodeGuardAI

# Create projects
echo "Creating CodeGuardAI.Core..."
dotnet new classlib -n CodeGuardAI.Core -o src/CodeGuardAI.Core -f net8.0
dotnet sln add src/CodeGuardAI.Core/CodeGuardAI.Core.csproj

echo "Creating CodeGuardAI.Infrastructure..."
dotnet new classlib -n CodeGuardAI.Infrastructure -o src/CodeGuardAI.Infrastructure -f net8.0
dotnet sln add src/CodeGuardAI.Infrastructure/CodeGuardAI.Infrastructure.csproj

echo "Creating CodeGuardAI.Agents..."
dotnet new classlib -n CodeGuardAI.Agents -o src/CodeGuardAI.Agents -f net8.0
dotnet sln add src/CodeGuardAI.Agents/CodeGuardAI.Agents.csproj

echo "Creating CodeGuardAI.Console..."
dotnet new console -n CodeGuardAI.Console -o src/CodeGuardAI.Console -f net8.0
dotnet sln add src/CodeGuardAI.Console/CodeGuardAI.Console.csproj

# Add project references
echo "Adding project references..."
dotnet add src/CodeGuardAI.Infrastructure/CodeGuardAI.Infrastructure.csproj reference src/CodeGuardAI.Core/CodeGuardAI.Core.csproj
dotnet add src/CodeGuardAI.Agents/CodeGuardAI.Agents.csproj reference src/CodeGuardAI.Core/CodeGuardAI.Core.csproj
dotnet add src/CodeGuardAI.Console/CodeGuardAI.Console.csproj reference src/CodeGuardAI.Core/CodeGuardAI.Core.csproj
dotnet add src/CodeGuardAI.Console/CodeGuardAI.Console.csproj reference src/CodeGuardAI.Infrastructure/CodeGuardAI.Infrastructure.csproj
dotnet add src/CodeGuardAI.Console/CodeGuardAI.Console.csproj reference src/CodeGuardAI.Agents/CodeGuardAI.Agents.csproj

# Add NuGet packages
echo "Adding NuGet packages..."

# Infrastructure packages
dotnet add src/CodeGuardAI.Infrastructure/CodeGuardAI.Infrastructure.csproj package Azure.AI.OpenAI --version 2.1.0
dotnet add src/CodeGuardAI.Infrastructure/CodeGuardAI.Infrastructure.csproj package Microsoft.Extensions.Configuration.Abstractions --version 8.0.0
dotnet add src/CodeGuardAI.Infrastructure/CodeGuardAI.Infrastructure.csproj package Microsoft.Extensions.Logging.Abstractions --version 8.0.0

# Agents packages
dotnet add src/CodeGuardAI.Agents/CodeGuardAI.Agents.csproj package Microsoft.Extensions.Logging.Abstractions --version 8.0.0

# Console packages
dotnet add src/CodeGuardAI.Console/CodeGuardAI.Console.csproj package Microsoft.Extensions.Configuration --version 8.0.0
dotnet add src/CodeGuardAI.Console/CodeGuardAI.Console.csproj package Microsoft.Extensions.Configuration.Json --version 8.0.0
dotnet add src/CodeGuardAI.Console/CodeGuardAI.Console.csproj package Microsoft.Extensions.Configuration.EnvironmentVariables --version 8.0.0
dotnet add src/CodeGuardAI.Console/CodeGuardAI.Console.csproj package Microsoft.Extensions.DependencyInjection --version 8.0.0
dotnet add src/CodeGuardAI.Console/CodeGuardAI.Console.csproj package Microsoft.Extensions.Logging --version 8.0.0
dotnet add src/CodeGuardAI.Console/CodeGuardAI.Console.csproj package Microsoft.Extensions.Logging.Console --version 8.0.0

# Clean up default Class1.cs files
rm -f src/CodeGuardAI.Core/Class1.cs
rm -f src/CodeGuardAI.Infrastructure/Class1.cs
rm -f src/CodeGuardAI.Agents/Class1.cs

# Create directory structure in projects
mkdir -p src/CodeGuardAI.Core/Models
mkdir -p src/CodeGuardAI.Core/Interfaces
mkdir -p src/CodeGuardAI.Infrastructure/Services
mkdir -p src/CodeGuardAI.Agents

echo ""
echo "✅ Solution structure created successfully!"
echo ""
echo "Directory structure:"
tree -L 3 -I 'bin|obj' || find . -maxdepth 3 -type d | grep -v 'bin\|obj' | sed 's|[^/]*/| |g'
echo ""
echo "Next steps:"
echo "1. cd CodeGuardAI"
echo "2. Add your source code files to the appropriate directories"
echo "3. Configure appsettings.json with your Azure OpenAI credentials"
echo "4. Run: dotnet build"
echo "5. Run: dotnet run --project src/CodeGuardAI.Console"