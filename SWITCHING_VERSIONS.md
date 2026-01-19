# Switching Between Ollama and Azure Foundry Versions

This project contains two implementations:
1. **Ollama Version** (`Program.cs`) - Local inference with Ollama
2. **Azure Foundry Version** (`Program_AzureFoundry.cs`) - Cloud-based with Azure AI Foundry

## How to Switch Versions

### Option 1: Modify .csproj (Recommended)

Edit `SkFilterTest.csproj` and add or modify the `<StartupObject>` property:

**For Ollama version (default):**
```xml
<PropertyGroup>
  <!-- Comment out or remove StartupObject to use Program.cs -->
  <!-- <StartupObject>SkFilterTest.ProgramAzureFoundry</StartupObject> -->
</PropertyGroup>
```

**For Azure Foundry version:**
```xml
<PropertyGroup>
  <StartupObject>SkFilterTest.ProgramAzureFoundry</StartupObject>
</PropertyGroup>
```

Then run normally:
```bash
dotnet run
```

### Option 2: Build-time Selection

**For Ollama version:**
```bash
# No special flags needed (it's the default with top-level statements)
dotnet run
```

**For Azure Foundry version:**
```bash
dotnet build -p:StartupObject=SkFilterTest.ProgramAzureFoundry
dotnet run --no-build
```

### Option 3: Separate Branches (Your Approach)

This is ideal for clean separation:

```bash
# Main branch: Ollama version
git checkout main

# Create Azure Foundry branch
git checkout -b azure-foundry

# In azure-foundry branch, edit .csproj to set:
# <StartupObject>SkFilterTest.ProgramAzureFoundry</StartupObject>

# Commit
git add .
git commit -m "Configure for Azure Foundry"

# Now you can easily switch:
git checkout main          # Uses Ollama
git checkout azure-foundry # Uses Azure Foundry
```

## Quick Reference

### Ollama Version

**Files:**
- `Program.cs` - Main entry point
- `PermissionFilter.cs` - IFunctionInvocationFilter implementation
- `DataPlugin.cs` - Plugin functions (shared)
- `UserContext.cs` - User context (shared)

**Requirements:**
- Ollama running locally
- Model pulled (e.g., `ollama pull qwen3:latest`)

**Run:**
```bash
dotnet run
```

### Azure Foundry Version

**Files:**
- `Program_AzureFoundry.cs` - Main entry point
- `FilteredDataPlugin.cs` - Wrapper approach for filtering
- `AzureFoundryConfig.cs` - Configuration management
- `DataPlugin.cs` - Plugin functions (shared)
- `UserContext.cs` - User context (shared)

**Requirements:**
- Azure AI Foundry project created
- Model deployed in Foundry
- Azure credentials configured (az login or environment variables)
- Environment variables set:
  ```bash
  export AZURE_AI_AGENT_ENDPOINT="https://your-resource.services.ai.azure.com/api/projects/your-project"
  export AZURE_AI_AGENT_MODEL="gpt-4"
  ```

**Run:**
```bash
# If .csproj is configured for Azure Foundry
dotnet run

# Or specify at build time
dotnet build -p:StartupObject=SkFilterTest.ProgramAzureFoundry
dotnet run --no-build
```

## Shared Components

These files are used by both versions:
- `DataPlugin.cs` - All plugin functions with mock data
- `UserContext.cs` - User identity and role management
- `TESTING.md` - Test scenarios (applicable to both)

## Key Differences

| Feature | Ollama | Azure Foundry |
|---------|--------|---------------|
| **Filter Approach** | `IFunctionInvocationFilter` | `FilteredDataPlugin` wrapper |
| **Entry Point** | `Program.cs` (top-level) | `Program_AzureFoundry.cs` (class) |
| **Configuration** | Hardcoded in code | Environment variables |
| **Authentication** | None | Azure credentials |
| **State Management** | Manual ChatHistory | Automatic AgentThread |
| **Network** | Local only | Internet required |
| **Cost** | Free | Pay per token |

## Documentation

- **General**: `README.md` (focus on Ollama version)
- **Azure Foundry**: `README_AzureFoundry.md` (detailed Azure setup)
- **Testing**: `TESTING.md` (scenarios for both versions)
- **This File**: How to switch between versions

## IDE-Specific Setup

### VS Code

Add to `.vscode/launch.json`:

```json
{
  "version": "0.2.0",
  "configurations": [
    {
      "name": "Run Ollama Version",
      "type": "coreclr",
      "request": "launch",
      "preLaunchTask": "build",
      "program": "${workspaceFolder}/bin/Debug/net10.0/SkFilterTest.dll",
      "args": [],
      "cwd": "${workspaceFolder}",
      "console": "internalConsole",
      "stopAtEntry": false
    },
    {
      "name": "Run Azure Foundry Version",
      "type": "coreclr",
      "request": "launch",
      "preLaunchTask": "build-azure",
      "program": "${workspaceFolder}/bin/Debug/net10.0/SkFilterTest.dll",
      "args": [],
      "cwd": "${workspaceFolder}",
      "console": "internalConsole",
      "stopAtEntry": false,
      "env": {
        "AZURE_AI_AGENT_ENDPOINT": "https://your-resource.services.ai.azure.com/api/projects/your-project",
        "AZURE_AI_AGENT_MODEL": "gpt-4"
      }
    }
  ]
}
```

### JetBrains Rider

Create two run configurations:
1. **Ollama**: Default configuration pointing to `Program.Main`
2. **Azure Foundry**: Configuration pointing to `ProgramAzureFoundry.Main` with environment variables set

## Troubleshooting

### "The entry point of the program is global code"

This warning is expected when you have both `Program.cs` (top-level statements) and `Program_AzureFoundry.cs` (class-based). It doesn't affect functionality. The compiler uses the top-level statements in `Program.cs` by default unless you specify `StartupObject`.

### Build works but wrong version runs

Make sure to use `--no-build` if you've already built with specific startup object:
```bash
dotnet build -p:StartupObject=SkFilterTest.ProgramAzureFoundry
dotnet run --no-build
```

Or clean and rebuild:
```bash
dotnet clean
dotnet build -p:StartupObject=SkFilterTest.ProgramAzureFoundry
dotnet run --no-build
```
