set windows-shell := ["pwsh", "-NoProfile", "-Command"]

# List available commands.
default:
    @just --list

# Detect Steam installs and create local.build.props. Pass explicit paths if needed.
setup $mono="" $il2cpp="" $force="" $deploy="":
    @if ($env:force -and $env:force -ne 'force') { throw 'Expected force' }; if ($env:deploy -and $env:deploy -ne 'deploy') { throw 'Expected deploy' }; ./scripts/setup.ps1 -EnableDeployment:($env:deploy -eq 'deploy') -MonoPath $env:mono -Il2CppPath $env:il2cpp -Force:($env:force -eq 'force')

# Compile without deploying to the game.
build $runtime="Il2cpp":
    @if ($env:runtime -notin 'Mono','Il2cpp') { throw 'Expected Mono or Il2cpp' }; dotnet build ThriftyThreadsExpanded.csproj -c $env:runtime -p:AutomateLocalDeployment=false

# Build a fresh ZIP and refresh the corresponding release DLL.
package $runtime="Il2cpp":
    @./scripts/package.ps1 -Configuration $env:runtime -Build

# Build and package both runtimes.
package-all: (package "Il2cpp") (package "Mono")

# Check both release packages or specify Mono or Il2cpp.
verify $runtime="All":
    @./scripts/verify.ps1 -Configuration $env:runtime

# Print the version or run just version bump patch|minor|major.
version $action="" $part="":
    @./scripts/version.ps1 -Action $env:action -Part $env:part
