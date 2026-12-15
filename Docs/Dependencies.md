# Dependencies

When adding, updating or removing a library, sync this list with the [UPM manifest](../Packages/manifest.json) and [resolved packages](../Packages/packages-lock.json). Record the package ID, version, purpose, usage and installation method. Check redistribution terms. [BuildVysota.Windows](../Assets/Vysota/Scripts/Editor/Build/BuildVysota.cs) copies `*.LICENSE` and `*.OFL.txt` from [Vendor](../Vendor) into the release.

Procedural stumps and scrap use the existing meadow grid, Site replication and pooled effects.

The action wheel uses uGUI geometry and the existing HUD font. The worker uses procedural poses on the existing rig. The capybaras use shared Weave meshes and a locally synthesized 24 kHz mono loop.

Tractor customization, raid navigation and the riding animation use existing models, materials and simulation code. No external assets or packages were added.

The Vacuum encounter uses the existing Weave meshes, pooled steam, Unity audio synthesis and the combat HUD. No external model, sound or package is required.

The 0.10.8 first-person farm uses the existing Unity Input System, uGUI, TextMesh Pro, Localization, URP and simulation assemblies. The tractor bay reuses the car tuning renderer and the farm meshes. The plough, soil, meadow and item icons use project geometry and materials. Slot deletion uses the existing confirmation screen and local save API. The driver and hood cameras reuse existing model transforms, the gameplay camera and Input System action maps. The pier and worn paths reuse CountryMesh. The car horn is a locally synthesized mono AudioClip at 24 kHz. The steering wheel and articulated sleeves reuse SkyMotorParts, Weave and Unity transform math. Local farm photographs use the URP single-camera render request, Unity Image Conversion and SHA-256 from the standard library. No packages, third-party asset packs, licenses or network services were added. The Windows player retains all notices from Vendor under Licenses.

## Runtime and editor

[Unity 6000.7.0f1](../ProjectSettings/ProjectVersion.txt) provides UnityEngine, UnityEditor, C# and .NET. Game code in [Assets/Vysota/Scripts](../Assets/Vysota/Scripts) uses .NET collections, LINQ, binary I/O, text, reflection, interop, threading, SHA-256 and TCP sockets. Unity handles rendering, physics, audio, input, asset import and builds. The editor-only assemblies Vysota.Editor and Vysota.Tests use the existing packages. The InteractionZone inspector uses UnityEditor and references Vysota.World, Vysota.Simulation and Vysota.Network.Contracts. It adds no player dependency. See the [assembly map](Architecture.md).

The [island models](../Assets/Vysota/Art/Island) were exported once with Autodesk FBX SDK via Unity's FBX bindings outside the project. The editor uses its built-in model importer. The player ships the resulting meshes and materials. The export library is not required by the project.

| Direct package | Version | Source and use |
| --- | --- | --- |
| jp.hadashikick.vcontainer | 1.19.0 | Vendor tarball. Injects and disposes the transport for each Session. |
| com.rlabrecque.steamworks.net | 2025.165.0 | Vendor tarball. SteamTransport uses SteamID and steam_api64.dll with test AppID 480. |
| com.annulusgames.lit-motion | 2.0.2 | Vendor tarball. Card motion and menu transitions in PolaroidButton and MenuTransition, panel and tool animations in StationUI and HudPresenter. |
| com.unity.inputsystem | 6.7.0 | Unity. GameInput and UI events. |
| com.unity.ugui | 2.7.0 | Unity. Canvas, controls, text and inventory drag events. |
| com.unity.render-pipelines.universal | 17.7.0 | Unity. Cameras, materials, pixel filtering and frame capture. |
| com.unity.pipeline | 1.1.0 | Unity. Editor and CLI tooling. |
| com.unity.cinemachine | 3.1.8 requested, 6.7.0 built in | Unity. Gameplay cameras and shake use Visuals. |
| com.unity.collab-proxy | 2.15.0 | Unity version control integration. |
| com.unity.ide.rider | 3.0.40 | Unity Rider integration. |
| com.unity.ide.visualstudio | 2.0.29 | Unity Visual Studio integration. |

## RPC source generator

Unity loads the checked-in [Vysota.Generator.dll](../Assets/Vysota/Scripts/Networking/Contracts/Vysota.Generator.dll) through the RoslynAnalyzer label during compilation. The generator emits code only in Vysota.Simulation. The same generator emits the prefab mechanic factory, stable type IDs and a field manifest for the multiplayer handshake. The player contains the generated types and Vysota.Network.Contracts. The generator assembly and its build-time dependencies stay out of the player. There is no new runtime package or UPM dependency.

[Generator source and project](../Assets/Vysota/Scripts/Editor/Networking/Generator~) target .NET Standard 2.0 with Microsoft.CodeAnalysis.CSharp 4.3.1 (NuGet, private development dependency). See [Unity 6.7 source generator setup](https://docs.unity3d.com/6000.7/Documentation/Manual/create-source-generator.html). For changes to the generator itself, build from the repository root in PowerShell.

```powershell
$project = "Assets/Vysota/Scripts/Editor/Networking/Generator~"
dotnet build "$project/Vysota.Generator.csproj" --configuration Release
if ($LASTEXITCODE) { throw "Generator build failed" }
Copy-Item -LiteralPath "$project/bin/Release/netstandard2.0/Vysota.Generator.dll" -Destination "Assets/Vysota/Scripts/Networking/Contracts/Vysota.Generator.dll" -Force
unity recompile --project-path .
```

Keep the existing DLL metadata and commit the rebuilt DLL alongside the source. Normal gameplay changes only need the Unity compile. The project layout check allows this exact analyzer asset and the separate compiler project under `Generator~`.

## Unity modules and transitive packages

Names below omit `com.unity.`. The lockfile records the full graph.

| Use | Packages |
| --- | --- |
| Engine modules | modules.* 1.0.0 |
| Player text | modules.localizationruntime 1.0.0 and modules.smartstrings 1.0.0, built into Unity 6000.7.0f1. The [text collections](Architecture.md#player-text) ship with the player through direct references. |
| Runtime and rendering | burst 2.0.0, collections 6.7.0, mathematics 1.4.0 |
| URP | render-pipelines.core, render-pipelines.universal-config and shadergraph 17.7.0 |
| Graph editing and profiling | graph-authoring 1.0.0, searcher 4.9.5, profiling.core 1.0.3 |
| Cinemachine | splines 2.9.2, settings-manager 2.1.2 |
| Assembly and JSON tools | nuget.mono-cecil 1.11.6, nuget.newtonsoft-json 3.2.2 |
| Testing | ext.nunit 2.1.1, test-framework 1.9.0, test-framework.performance 6.7.0 |

[Codex tools](../.codex/README.md) run outside Unity and stay out of player builds.
