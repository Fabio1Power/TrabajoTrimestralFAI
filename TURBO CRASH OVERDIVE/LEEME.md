# TURBO CRASH: OVERDRIVE · Tarea 4 (prototipo técnico en Unity)

Rail shooter 3D: la nave **Valkyria** avanza por un raíl y el jugador la mueve en el plano XY, dispara, usa el turbo y hace toneles para esquivar.

## Abrir y jugar
1. Unity Hub → *Add project from disk* → esta carpeta (`TURBO CRASH OVERDIVE`). Versión recomendada: **Unity 6 (6000.0 LTS o superior)**, Built-in Render Pipeline.
2. Al terminar la importación aparece el diálogo **"Generar"**. Si no aparece, usa el menú **Turbo Crash › 1. Generar proyecto completo**.
   Esto crea las capas, la matriz de colisiones, los materiales, `Player.controller` (FSM), los prefabs y las escenas `00_MenuPrincipal`, `01_Nivel_SectorRed` y `02_Resultados`.
   **Input:** el proyecto usa **solo el nuevo Input System** (paquete `com.unity.inputsystem` 1.14,
   *Project Settings › Player › Active Input Handling = Input System Package (New)*). Si estuviera en otro valor,
   el generador lo corrige y ofrece **Reiniciar ahora** (también en *Turbo Crash › Usar solo el nuevo Input System*).
   Si Unity pregunta si quieres activar los *backends* del nuevo Input System, responde **Yes** (el editor se reinicia).
3. Abre `Assets/_Project/Scenes/00_MenuPrincipal.unity` (o `01_Nivel_SectorRed`) y pulsa **Play**.
4. **F1** en juego: panel de depuración de Game Feel. Los parámetros están en `Assets/_Project/Settings/PlayerTuning.asset` (menú *Turbo Crash › Seleccionar PlayerTuning*).

## Build
Menú **Turbo Crash › 3. Compilar Build Windows (.exe)** → `Build/Windows/TurboCrashOverdrive.exe`
(o **3b. Compilar Build WebGL** → `Build/WebGL/`). Necesitas el módulo *Windows Build Support* / *WebGL Build Support* en Unity Hub.

## Controles
| Acción | Teclado + Ratón | Mando |
|---|---|---|
| Mover | WASD / Flechas / mover el ratón | Stick izq. / D-pad |
| Disparar | Clic izq. / J | RT / X |
| Turbo | Shift izq. / K | RB / Y |
| Frenar | Ctrl izq. / L | LB / LT |
| Tonel (esquiva) | Espacio / Clic der. | A / B |
| Pausa · Reiniciar | Esc o P · R | Start · Select |

## Estructura
- `Assets/_Project/` – todo lo propio (Art, Animation, Input, Prefabs, Scenes, Settings, Scripts/Runtime, Scripts/Editor).
- `ArteFuente_Blender/` – los `.blend` originales de la Tarea 3 (fuera de `Assets`, así Unity no necesita Blender).
- `Tools/exportar_blend_a_fbx.py` – regenera los FBX (`pip install bpy`).
- `Documentacion/Documento_Tecnico_Tarea4.pdf` (+ `.html` editable).
- `Build/` – salida del ejecutable.

## Entrega (`Apellido_Nombre_Tarea4.zip`)
`Documento_Tecnico_Tarea4.pdf` + carpeta del proyecto (sin `Library/`, `Temp/`, `Logs/`, `UserSettings/`) + carpeta `Build/` con el ejecutable.
