# Art Direction — Quiet Surrealism / PS1

## 1. Visual target

Create a stylized 3D world that combines **late-Soviet industrial realism, analogue retrofuturism, quiet surrealism, and original PlayStation (PS1) graphics**.

The world is inhabited and functional despite unexplained changes in nature and physics. Familiar infrastructure coexists with impossible phenomena. People have adapted to the extraordinary; it is part of everyday life.

- Mood: melancholy, nostalgia, isolation, curiosity, subdued unease, awe.
- Tone: grounded, restrained, contemplative; existential rather than aggressive horror.
- Core contrast: small human activity against vast, indifferent landscapes and anomalies.
- Priority: atmosphere and composition > silhouettes and scale > material identity > small details.
- Do not copy existing fictional lore, creature designs, artwork, or game assets.

## 2. World and environment

| Category | Direction |
|---|---|
| Architecture | 1960s–1980s Eastern European modernism, concrete panel buildings, brutalist infrastructure, functional engineering. |
| Infrastructure | Bus stops, railways, substations, power lines, reservoirs, pumping stations, radio towers, research facilities, service roads. |
| Settlements | Small inhabited towns, isolated houses, workshops, garages, staffed technical facilities. |
| Landscape | Northern/Eastern European forests, open fields, wetlands, lakes, low hills, extensive horizons. |
| Season | Late summer or early autumn; wet ground, dry grass, mixed evergreen and deciduous vegetation. |
| Human presence | Warm windows, working machinery, repaired equipment, posted schedules, tools and personal belongings. |
| Technology | Analogue electronics, CRT displays, switches, gauges, painted metal housings, exposed cables, modular equipment. |

Use plausible construction methods and functional layouts. Objects should look maintainable and repairable. Wear should indicate use, not universal abandonment. Include clean and recently repaired surfaces.

## 3. Surrealism and anomalies

- Introduce impossible phenomena into otherwise plausible environments: floating landmasses, suspended structures, anomalous horizons, immense distant organisms, non-Euclidean spaces, unexpected reflections, ambiguous organic/mechanical forms.
- Preserve familiar scale references: trees, utility poles, buildings, vehicles, people.
- Prefer one dominant anomaly per composition. Keep most of the scene ordinary.
- Use partial occlusion, fog, silhouettes, and distance to conceal the full form of large anomalies.
- Avoid excessive emissive surfaces, magical particles, portals, glitch effects, and explicit monster reveals.
- Integrate anomalies with the environment through consistent lighting, atmospheric depth, and appropriate shadows where physically plausible.
- Convey adaptation through signs, access routes, observation posts, modified infrastructure, and everyday routines rather than exposition-heavy props.

## 4. PS1 rendering specification

Target a modern interpretation of late-1990s PS1 3D graphics. Reproduce the visual character, not every hardware limitation. Preserve readability, stable gameplay, modern aspect ratios, and accessibility.

| Feature | Initial target |
|---|---|
| Geometry | Low-poly meshes, deliberate triangulation, visible angular silhouettes. No unnecessary bevels or microgeometry. |
| World render resolution | 480 × 270 at 16:9; configurable. Optional 320 × 180 stronger retro preset. Adapt width to display aspect ratio. |
| Upscaling | Point/nearest-neighbor sampling; integer scaling when practical. |
| Texture resolution | Usually 32–64 px for small props, 64–128 px for standard props, 128–256 px for large or modular surfaces. |
| Texture filtering | Point filtering; mipmaps with point filtering where useful for distant surfaces and reduced shimmer. |
| Texture mapping | Configurable affine UV interpolation; subdivide large surfaces where distortion becomes excessive. |
| Vertex precision | Optional screen-space vertex snapping on world meshes; use the internal render grid, not native display pixels. |
| Color precision | Configurable RGB555-style quantization (5 bits per RGB channel) for the final world image. |
| Dithering | Subtle screen-space ordered 4 × 4 Bayer dithering before quantization; anchored to internal render pixels. |
| Lighting | Vertex/Gouraud-style or simple diffuse lighting, authored vertex colors and painted shading. |
| Fog | Distance-based fog with a color consistent with the sky; smooth atmospheric layering. |
| Anti-aliasing | No TAA or MSAA by default for the low-resolution world pass. |
| Shadows | Simple baked, low-cost dynamic, or authored contact shadows as appropriate. |
| UI | Render HUD, menus, subtitles and accessibility text separately at native resolution. |

Defaults are starting points, not fixed hardware constraints. Affine warping, vertex snapping and dithering must be independently adjustable or disabled. Use mild distortion; distant objects must remain recognizable and camera movement must not produce excessive flicker. Retain modern depth testing and clipping. Do not introduce intentional Z-fighting, unstable draw order, forced 4:3 framing, VHS artifacts, or low gameplay frame rates.

### Rendering architecture

- Inspect the existing engine version, render pipeline, camera stack, and asset conventions before implementation. Do not replace the pipeline or introduce dependencies without a demonstrated need.
- Use a shared retro world material/shader family with consistent fog, lighting, texture sampling, and optional affine UVs/vertex snapping. Avoid unique shaders per asset.
- Render the world into a configurable low-resolution target. Apply color quantization and dithering in a single world-output pass, then upscale and composite native-resolution UI.
- Preserve transparent geometry, sky, particles, camera depth and existing post-processing where applicable. Keep render features compatible with the project's pipeline.
- Centralize settings in a serialized profile (ScriptableObject in Unity, if applicable). Expose pixel height, snapping strength, affine strength, fog parameters, quantization and dither strength. Avoid per-frame allocations and unnecessary material instances.
- Provide a reference scene and compare static screenshots and camera motion before changing production scenes.

## 5. Asset guidelines

- Model real-world proportions; use exaggerated scale only where intentional. For vehicles and machines, define recognizable silhouettes before surface details.
- Use flat or selectively smoothed normals. Small details belong in diffuse textures rather than geometry. Avoid photogrammetry, high-frequency PBR maps, glossy reflections, and detailed normal maps by default.
- Paint wear at joints, handles, edges, seams and exposed surfaces. Use visible repair marks, faded enamel and localized rust; avoid uniform dirt overlays.
- Use shared trim sheets, atlases and modular environment kits. Keep texel density consistent within each asset category; atlas padding must prevent bleeding.
- Use opaque meshes for most geometry, alpha-cutout cards for foliage and limited transparent effects. Prefer simple vegetation clusters and angular tree silhouettes.
- Suggested mesh budgets (triangles, starting targets): small props 20–200; standard props 100–600; characters 500–1,500; vehicles 800–3,000; large structures modular, budget by visible silhouette. Exceed only for a clear visual or gameplay reason.
- Use LODs, culling, instancing/batching where supported. Simplify distant geometry before hiding it behind fog. Profile on target hardware instead of assuming PS1 visuals are automatically cheap.

## 6. Palette and lighting

Palette values are sRGB reference swatches, not mandatory material colors.

| Color | Hex | Role |
|---|---|---|
| Overcast sky | `#B4C0C3` | Sky, distant haze |
| Blue-gray fog | `#788B96` | Atmospheric depth |
| Weathered concrete | `#959991` | Architecture |
| Pine forest | `#35483F` | Vegetation |
| Faded olive | `#777B59` | Equipment, paint |
| Wet asphalt | `#30393D` | Roads, dark surfaces |
| Oxidized metal | `#95664E` | Local wear |
| Warm amber | `#E3B778` | Interior lights, occupied spaces |
| Signal red | `#A3443C` | Warnings, functional accents |

- Default exterior: soft overcast daylight, cool ambient light, readable midtones, subdued saturation.
- Alternative lighting: low-angle evening sunlight, pale morning haze, sparse night lighting.
- Interiors: localized warm practical lights against cool exterior colors.
- Match fog and sky near the horizon. Preserve foreground, midground and background separation through value and saturation.
- Avoid crushed blacks, universal sepia, constant darkness, excessive bloom, cinematic color grading that hides material colors, and photorealistic volumetric effects.

## 7. Composition, motion and sound

- Favor large shapes, negative space, long sightlines, layered silhouettes, and low visual density. Use sky and landscape as major compositional elements.
- Frame anomalies as incidental discoveries. Avoid constant centered hero shots, dramatic reveal lighting, and forced cinematic camera movements.
- Animate large distant objects slowly; use restrained, unfamiliar movement with clear silhouettes. Small environmental loops: wind in grass, swaying cables, drifting clouds, machinery.
- Audio direction (supporting atmosphere): wind, distant motors, transformers, sparse radio traffic, footsteps and room tone. Silence and unexpected changes in ambience can imply anomalies. Avoid continuous horror drones or jump-scare stingers as the default.

## 8. UI and signage

- Use utilitarian industrial typography, clear labels, restrained colors, technical diagrams, serial numbers, route maps, and simple geometric icons.
- Diegetic displays may use low-resolution monochrome or limited-color CRT graphics. Keep essential player-facing text stable, legible and localizable.
- Prefer fictional institutions, original symbols and believable technical language over conspicuous Soviet political iconography.
- Avoid neon cyberpunk interfaces, holographic panels, ornamental sci-fi borders and decorative screen damage.

## 9. Reference library

Use these references for the listed attributes only. Do not reproduce protected assets, compositions, characters, or proprietary worldbuilding. The PS1 rendering specification takes precedence over the high-detail visual fidelity of the painting and film references.

| Reference | Study |
|---|---|
| [Alex Andreev — Metronomicon](https://alexandreev.artstation.com/projects/mqNebe) | Primary visual reference: ordinary environments, anomalous forms, atmospheric scale. |
| [Metronomicon — official project](https://metronomicon.ru/) | Primary world/mood reference: adaptation to extraordinary phenomena. |
| [Alex Andreev — official portfolio / A Separate Reality](https://alexandreev.com/) | Dreamlike visual logic, familiar environments with impossible elements, distant silhouettes. |
| [Irina Lazarenko — Звуки тише, небо ближе (2022), anthology listing](https://fantlab.ru/edition347817) | Literary inspiration. Original full text not available for this specification; no claims about its detailed plot. |
| [Metronomicon adaptation study (secondary source)](https://cgrave.ru/project/sposoby-adaptacii-chelovechestva-k-scenar-f56122c02e1740c3a8bc3ea0ebf86613) | Context on adaptation; distinguish analysis from primary canon. |
| [Simon Stålenhag — Tales from the Loop](https://www.simonandschuster.net/books/Tales-From-the-Loop/Simon-Stalenhag/9781982150693) / [artist portfolio](https://www.simonstalenhag.se/) | Mundane life alongside strange machinery; restrained natural landscapes. |
| [Andrei Tarkovsky — Stalker (1979)](https://www.mosfilm.ru/cinema/films/stalker/) | Stillness, damp industrial spaces, environmental storytelling, tension without spectacle. |
| [Valve — Half-Life 2](https://store.steampowered.com/app/220/HalfLife_2/) | Eastern European infrastructure, functional prop design, alien technology embedded in ordinary architecture. |
| [Kojima Productions — Death Stranding](https://deathstrandingpc.505games.com/en/) | Human scale against expansive landscapes, isolation and distant phenomena. |
| [Jakub Różalski — 1920+, Strange Construction](https://jakubrozalski.artstation.com/projects/8eVqBR) | Monumental unknown structures; recognizable landscape scale cues. |
| [Silent Hill (1999, original PS1)](https://www.computinghistory.org.uk/det/36152/Silent%20Hill/) | PS1 environmental rendering, distance fog, silhouettes and uncertainty. Not a reference for constant darkness or enemy design. |
| [Mizzurna Falls (1998, original PS1)](https://collected.games/catalog/games/mizzurna-falls/) | Low-poly inhabited towns, vehicles, roads and grounded everyday environments. |
| [Rodrigo Copetti — PlayStation Graphics](https://www.copetti.org/writings/consoles/playstation) | Technical reference: affine texture mapping, nearest-neighbor sampling, limited color precision and dithering. |

## 10. Art validation scene

Build a small reference environment before committing to production assets:

- An asphalt road crossing an open field, concrete utility poles, a weathered bus stop, and a small operational service building.
- Cool overcast sky, damp surfaces, autumn vegetation, warm light in one window.
- One immense ambiguous object above the distant forest, partly obscured by clouds or haze.
- Subtle environmental motion and ordinary ambient sound; no mandatory threat or dramatic reveal.
- Include a close-range textured prop, a long road surface, distant foliage, thin wires, transparency and UI to test PS1 effects.
- Capture wide, mid-range and close-up views plus a moving camera sequence. Compare retro effects on/off and test at multiple aspect ratios.

## 11. Acceptance criteria

- [ ] The scene reads as PS1-era 3D without relying solely on a pixelation filter.
- [ ] Silhouettes, navigation and interactive objects remain legible at the internal resolution.
- [ ] Ordinary infrastructure appears functional, inhabited and historically coherent.
- [ ] The anomaly feels integrated into the scene, not pasted on top of it.
- [ ] Scale, atmosphere, and warm/cool contrast communicate quiet unease and wonder.
- [ ] Textures, geometry, material wear and fog are consistent across assets.
- [ ] Camera motion remains readable; retro artifacts can be tuned independently.
- [ ] UI and subtitles remain readable at native resolution.
- [ ] No gratuitous neon, VHS overlays, generic apocalypse clutter or unlicensed reference assets.
- [ ] Performance is measured against the project's actual platform and frame-time budget.

Treat this document as the visual source of truth. If a task conflicts with it, identify the conflict explicitly. Do not infer game mechanics, narrative canon, camera perspective, engine migration, or hard performance targets from this document.
