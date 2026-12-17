# Interfaz, mando y acabado de superficies

Solicitud del 30 de noviembre de 2026: HUD inspirado en GTA VI, colores rosa/turquesa,
iconografía de vida, soporte de mando, movimiento menos brusco, haces de luz sin ray tracing
y mejora de texturas. El diseño conserva la identidad ECHO, con símbolos vectoriales propios.

## Cambios escritos

- SanctuaryHud y SanctuaryHudGraphic: mapa norte arriba de la región actual, jugador, fragmentos,
  portales, núcleo, barras suavizadas, corazón, energía, objetivo y confirmaciones. El mapa es
  esquemático: no renderiza una segunda cámara, no representa cada muro ni calcula navegación.
- PlayerInputReader: combina teclado/ratón y Gamepad del Input System; conserva la magnitud
  analógica y la zona muerta del stick. Reconexión mediante Gamepad.current, sin retener dispositivos.
- PlayerController: aceleración ajustada por el montaje de 30 a 14, frenado 24, giro 0.17 s,
  tolerancia de salto de 0.1 s al abandonar suelo y pulsación anticipada de 0.12 s.
  Se conservan velocidad máxima, gravedad, coste de salto y reglas de estamina.
- ThirdPersonCamera: stick derecho a 140 grados/s, suavizado independiente del framerate,
  seguimiento a 0.085 s y colisión existente.
- PlayerCombat, InteractionController, IntroPanelUI y VictoryController: botones de mando.
- SanctuaryLightShafts y shader Echo/Soft Light Shafts: diez haces en una malla, raycast central
  cada 0.2 s, desvanecimiento en extremos y al tocar profundidad. Intensidad según el sol;
  desaparecen de noche. Son una aproximación decorativa, no iluminación volumétrica física,
  sombras volumétricas ni iluminación global por ray tracing. Shader transparente específico;
  las superficies conservan URP/Lit.
- Setup Neon Experience: compone el HUD, oculta los textos/barras anteriores, actualiza ayuda,
  ajusta movimiento, crea haces, añade detalle de albedo neutro y normales de césped/piedra,
  mipmaps y filtrado anisotrópico 8x. Reutiliza Grass005 y Rock012 de ambientCG (CC0).
  No descarga paquetes ni genera de nuevo las regiones. Usa Undo y deja la escena sin guardar.

## Controles

| Acción | Teclado/ratón | Xbox / PlayStation |
|---|---|---|
| Movimiento | WASD | Stick izquierdo, velocidad analógica |
| Cámara | Ratón | Stick derecho |
| Correr (mantener) | Shift | LB / L1 |
| Saltar | Espacio | A / cruz |
| Interactuar | E | X / cuadrado |
| Golpear | Clic izquierdo | RB / R1 |
| Ayuda | H | Menu / Options |
| Reiniciar tras victoria | Botón de pantalla | A / cruz tras aparecer el panel |

Depende de que Windows y Unity Input System reconozcan el dispositivo como Gamepad.
La compatibilidad física y el enlace USB/Bluetooth no se han comprobado. No incluye vibración.

## Montaje y comprobación

1. Abrir SantuarioPrincipal fuera de Play Mode; esperar a que termine la compilación.
2. Tools/ECHO/Setup Neon Experience. Guardar desde Unity.
3. Iniciar partida nueva. Tools/ECHO/Test Neon Controls (Play Mode).
4. Ejecutar Test Presentation y Run Challenge Smoke Tests en partidas nuevas separadas.
5. Salir de Play Mode y Tools/ECHO/Build Windows.

NeonBatchValidation.PrepareAndValidate es una entrada explícita de automatización: abre la escena,
ejecuta el montaje, realiza un guardado explícito con APIs de Unity, prepara pruebas de Play Mode
y finalmente compila Windows. El menú de montaje por sí solo nunca guarda.

## Evidencia de ejecución

Se recuperó la ejecución mediante una solicitud explícita de una sola aplicación al recargar
scripts de Editor. NeonRequestedExecution conserva escenas con cambios pendientes y abre
SantuarioPrincipal cuando las escenas anteriores están guardadas. Aplica, guarda y delega
las pruebas y el build a NeonBatchValidation. La solicitud queda consumida; las recargas
normales posteriores no vuelven a montar el mundo.

- Montaje final aplicado y guardado desde Unity a las 15:14:19 del 30 de noviembre.
- Test Neon: PASS 15 comprobaciones, incluido CanvasRenderer del mapa/barras (15:14:33).
- Captura real del Game View: docs/NeonPreview.png, revisada tras corregir el mapa y las barras.
- Test Presentation final: PASS 20 (15:14:41).
- Run Challenge Smoke Tests final: PASS 46 (15:15:08). Total final: 81 comprobaciones.
- Build Windows final completado: 180.7 MB, 0 errores, 2 advertencias, 15.9 s.
  Evidencia: informe de Unity en Logs/Editor.log y DLL del build actualizada a las 15:15:20.
  Advertencias de TextMeshPro (pragma obsoleto) y pre-bake de dos MeshCollider.
- Primera pasada previa a corregir CanvasRenderer: 14 + 20 + 46 comprobaciones; build Windows
  completado con 0 errores, 2 advertencias y 180.7 MB. No usar ese resultado para dar por
  verificado el ejecutable final posterior a la corrección.

La captura confirma el mapa, corazón, barras, panel de misión y haces de luz visibles. No mide
rendimiento ni sustituye una valoración del movimiento con mando físico. Las pruebas de mando
usan un dispositivo virtual del Input System. No se ha completado manualmente toda la misión.
El acceso visual directo sigue desconectado; no se ha observado el arranque del nuevo ejecutable.
La escena y el ejecutable ya incluyen la corrección de CanvasRenderer; no hay aplicación automática pendiente.
## Qué verificar en Unity

- HUD legible a 1280×720 y 1920×1080; sin textos duplicados, recortes ni superposición con victoria.
- Conectar/desconectar mando; marcha lenta, carrera, salto, giro, cámara, interacción y reinicio.
- Saltar en obstáculos sin deslizamiento excesivo; recuperación tras portales y derrota.
- Haces discretos durante el día, apagados de noche, sin atravesar visualmente muros cercanos.
- Detalle de suelo y roca a corta distancia y en ángulos rasantes; medir FPS antes/después.

## Errores probables

- El mapa es una guía esquemática y muestra ubicaciones; no sustituye la exploración del mundo.
- Un mando no reconocido por el Input System no enviará acciones.
- Los haces necesitan textura de profundidad de la cámara. Sus bordes pueden cruzar obstáculos
  estrechos, aunque el centro esté truncado mediante raycast y la intersección suavizada por profundidad.
- Ejecutar herramientas anteriores puede reactivar gráficos del HUD que esta pasada oculta.
- El shader y el montaje requieren validación real en Unity antes de considerarse terminados.
