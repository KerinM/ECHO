# Pulido pendiente — 2026-11-28

## Estado comprobado

Se han escrito los componentes y herramientas indicados abajo. La compilación C# fuera del Editor
se realizó con Roslyn y las referencias del proyecto Unity instalado. Esto comprueba tipos y sintaxis;
no verifica ejecución, render, sonido, serialización, importaciones ni la compilación para Windows.

Actualización del mismo día: se recuperó el acceso a Unity y se descargaron los sonidos desde el
navegador. Se importaron diez clips y las licencias/procedencias. Se ejecutó Setup Audio dos veces,
se guardó SantuarioPrincipal desde el Editor y se probó el arranque en Play Mode: la Console mostró
cero errores y cero advertencias en esa ejecución; AmbientAudio apareció una sola vez dentro de
DontDestroyOnLoad, con sus referencias asignadas. No se regeneraron regiones.

La inspección de la escena guardada encontró un PlayerFootsteps, un SfxOnEvents, un AmbientAudio,
un contenedor ECHO_AmbientAudio y seis AudioSource; los campos de referencia requeridos de esos
tres componentes no están vacíos. Esto no acredita por sí solo reproducción audible ni continuidad.

Los materiales/perfil del acabado visual ya presentan cambios, y la Console contiene un mensaje de
Setup Final Visuals; su revisión visual completa y SSAO siguen pendientes. No se completó la misión,
no se probó el reinicio dentro de una misma partida ni se midió rendimiento. Los bloques 2, 4, 6 y 8
siguen abiertos hasta completar sus pruebas. La columna Resultado real no se ha rellenado.

## Archivos de código afectados

| Archivo bajo Assets/Scripts | Cambio |
|---|---|
| Player/PlayerFootsteps.cs | Pasos por velocidad horizontal real, suelo, intervalos y variación; silencio en viajes. |
| Environment/AmbientAudio.cs | Música y dos ambientes en loop, mezcla por NightFactor y persistencia sin singleton estático. |
| Mission/SfxOnEvents.cs | Fragmentos, salida/llegada de portal, núcleo, victoria y clic de reinicio. |
| Portals/PortalTraveler.cs | Eventos aditivos TravelStarted y TravelCompleted. |
| Mission/VictoryController.cs | Evento aditivo RestartRequested tras validar el reinicio y antes de recargar. |
| Editor/SetupAudio.cs | Conexión idempotente de fuentes, componentes y clips; valida recursos antes de modificar la escena. |
| Editor/SetupFinalVisuals.cs | Volume global ACES, Bloom y ajustes suaves; suelo B con Rock012 y normal importada por Unity. |

También se actualizan AGENTS.md, docs/PlanDePruebas.md y docs/Creditos.md.

## Aplicación en Unity cuando se recupere el acceso

1. Abrir SantuarioPrincipal en modo edición y esperar la compilación/importación.
2. Ejecutar **Tools/ECHO/Setup Final Visuals**. Comprobar ACES, Bloom Threshold 1/Intensity 0.6,
   Color Adjustments, postprocesado de MainCamera y material M_Ground_B violeta con tiling 20×20.
   Revisar el resultado también dentro del Volume local de B, que conserva sus ajustes propios.
3. Configurar y comparar SSAO en PC_Renderer; esta herramienta no lo añade.
4. Importar y seleccionar los diez recursos de audio de la tabla. La herramienta reconoce los nombres
   sin extensión dentro de Assets/Audio y rechaza duplicados. Si se renombra un asset ya importado,
   usar AssetDatabase o el Editor de Unity para conservar su identidad.
5. Ejecutar **Tools/ECHO/Setup Audio**. Repetirlo y comprobar que no se dupliquen componentes ni fuentes.
6. Comprobar balance auditivo y corregir los volúmenes en Inspector según las grabaciones elegidas.
7. Guardar la escena desde Unity una vez revisados los cambios. Las herramientas no la guardan.
8. Ejecutar P-25 a P-33 y la regresión de la misión. Completar resultados únicamente con evidencia real.
9. Compilar con **Tools/ECHO/Build Windows**, probar el ejecutable y medir Stats con/sin SSAO.

## Recursos de audio requeridos

Ya se han descargado e importado los diez clips con los nombres siguientes. La correspondencia
con los nombres originales y sus autores está en Creditos.md. No se han validado por escucha.

| Nombre sin extensión | Carpeta sugerida | Uso |
|---|---|---|
| Footstep_01 | Assets/Audio/SFX | Primer paso |
| Footstep_02 | Assets/Audio/SFX | Segundo paso |
| Fragment | Assets/Audio/SFX | Recogida |
| Portal | Assets/Audio/SFX | Salida y llegada |
| Core | Assets/Audio/SFX | Activación del núcleo |
| Victory | Assets/Audio/SFX | Victoria, 0.6 s después del núcleo |
| Restart | Assets/Audio/SFX | Clic que persiste durante la recarga |
| Music | Assets/Audio/Music | Música en loop |
| Ambience_Day | Assets/Audio/Ambience | Ambiente diurno en loop |
| Ambience_Night | Assets/Audio/Ambience | Ambiente nocturno en loop |

Los efectos elegidos proceden de Impact Sounds e Interface Sounds de Kenney. Los loops son
Sunset Walk de Kilua Boy, Forest Ambience de TinyWorlds y Crickets Ambient Noise de Wolfgang_ / Ted Kerr.
No se sustituyeron los ambientes por efectos cortos. RPG Audio se descargó pero no se utiliza.

## Qué verificar en Unity

- Console sin errores y referencias asignadas al ejecutar las herramientas.
- Región B con relieve y color legibles; postprocesado y cielo coherentes de día y noche.
- Pasos al caminar/correr y silencio al parar o viajar, sin ráfaga al aparecer en el destino.
- Un sonido por recogida, sonidos de salida/llegada y secuencia núcleo/victoria sin saturación.
- Tras tres reinicios solo queda un AmbientAudio persistente: música continua y clic audible.
- Guardar, cerrar y reabrir la escena: recursos, perfiles y conexiones se conservan.
- Completar la misión de inicio a fin tanto en Editor como en Windows.

## Errores probables

- Setup Audio se detiene si se elimina un clip requerido o se introducen nombres duplicados.
- Una referencia sin asignar desactiva el componente afectado con un error explícito.
- No hay audio si el dispositivo o la ventana Game están silenciados, o falta AudioListener.
- Otro Volume con mayor prioridad puede reemplazar Bloom y ajustes de color globales.
- Reimportar NormalGL como Normal Map afecta también a otros materiales que utilicen esa textura.
- Las advertencias de campos SerializeField en compilación externa no prueban referencias faltantes en escena.

## Segunda fase solicitada

El usuario aprobó ejecutar obstáculos, vida, estamina, salto y combate con dos guardianes.
Se implementaron y montaron conservando escena y PlayerController; 39 comprobaciones de integración
pasaron en Play Mode. Detalles, límites y pruebas manuales pendientes en docs/AmpliacionDesafios.md.
Esto no cierra los pendientes visuales, de escucha ni las mediciones de la entrega.
