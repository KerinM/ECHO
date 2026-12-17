# Presentación del santuario — 28 de noviembre de 2026

## Alcance

- Acantilados: dos mallas continuas con seis franjas de relieve, faldón enterrado y silueta irregular. Se oculta la decoración anterior, conservando los límites físicos. No se ejecuta Build Region A/B.
- Portales: marco circular de piedra, borde de metal, runas, órbitas y espirales animadas sobre un fondo oscuro. Se conservan componentes, triggers, destinos y condiciones de misión. No añaden cámaras, luces ni escenas.
- Panel inicial: título, objetivo, controles en dos columnas y créditos alineados. Incluye salto y combate. H conserva su función; se oculta automáticamente a los 10 segundos.
- Vegetación: mallas compartidas con tronco, ramas estrechas y copas orgánicas, en cuatro variantes. Las posiciones y colliders originales se conservan.
- Rocas: cuatro variantes de malla redondeada e irregular con relieve normal, ajustadas al volumen visual anterior.
- Recogida: InteractionStarted inicia un gesto IK breve; EnergyFragment espera 0.14 s antes de recogerse mediante InteractionController. Se evita encolar varias recogidas y se cancela al bloquear/desactivar el control de interacción. El efecto, sonido y contador se mantienen en el momento de recogida. Los portales y el núcleo mantienen activación inmediata.

No requiere paquetes ni descargas adicionales. Las geometrías nuevas se generan desde código propio;
la textura normal utilizada es Rock012 (ambientCG, CC0). El resultado sigue una estética estilizada,
sin afirmar que sea fotorrealista.

## Aplicación

Tools/ECHO/Upgrade Presentation, fuera de Play Mode, con SantuarioPrincipal abierta.
La herramienta usa Undo, reutiliza assets y reemplaza sus contenedores de decoración. Marca la
escena como modificada y comprueba que se conservan todos los colliders originales. Guardar
desde Unity. No volver a ejecutar Build Cliff Dressing sobre el nuevo fondo sin revisar qué muestra.

La primera aplicación actualizó 86 árboles y 91 rocas. Se revisó en Play Mode y se descartaron
los modelos de árbol detallado de Kenney para la versión final porque todavía mostraban copas
cuadradas y un color turquesa inadecuado.

## Validación

Versión final aplicada y guardada desde Unity. Dos ejecuciones de Upgrade Presentation conservaron
los colliders originales y los conteos de 86 árboles/91 rocas, sin añadir portales de juego.

- Test Presentation: **PASS, 14 comprobaciones** observadas en Console. Incluye inicio previo a
  recogida, cancelación, reintento, protección contra duplicados, evaluación real del gesto IK,
  panel sin inversión, dos portales visuales y viajes A→B→A con control recuperado.
- Run Challenge Smoke Tests, en otra partida nueva: **PASS, 46 comprobaciones** observadas en
  Console. Incluye combate, recursos, derrota, tres fragmentos, victoria y reinicio.
- Compilación inicial del código runtime y Editor aprobada. Aparecieron avisos obsoletos previos
  de SetupAmbience, SetupVfx y SetupObjectiveBeacon. No se observaron errores en las partidas de prueba.

Estas pruebas usan APIs y teletransportes; no equivalen a un recorrido manual completo.

Build Windows x64 completado y observado en Console (registro 2026-11-28 16:14:19).
Ejecutable abierto y reiniciado desde Windows: se observaron HUD, personaje, acantilados continuos,
árboles orgánicos, rocas nuevas y portal animado. Se dejó abierto al inicio.
El panel se revisó visualmente en Play Mode; no se consiguió confirmar su reapertura con H
mediante entrada sintética en el ejecutable. No se concluye que la tecla falle para entrada manual;
esa verificación y la legibilidad a resolución final quedan pendientes.

Una captura de Stats de la versión intermedia mostró 29.9 FPS, GPU 9.9 ms y 296.1k triángulos.
Otra captura posterior, sin el mismo coste de interacción con el editor, mostró 217.7 FPS y GPU
1.3 ms. Esa variación impide extrapolar una tasa estable al ejecutable o a una GTX 1650.
Se deben distinguir capturas puntuales del editor de mediciones sostenidas a resolución final.

En la versión final, una captura inicial de Stats mostró 233.0 FPS, GPU 1.3 ms, 618.9k triángulos
y 1213 draw calls en una ventana reducida del editor. Otra, tras el regreso a A, mostró 234.8 FPS,
GPU 1.3 ms y 450.1k triángulos. Son encuadres y momentos concretos: no se comparan como un benchmark
controlado ni garantizan la misma tasa a pantalla completa o en otro equipo.

## Archivos

- Assets/Scripts/Editor/UpgradePresentation.cs y PresentationTreeMesh.cs: montaje y geometría.
- Assets/Scripts/Editor/PresentationSmokeTests.cs: recogida, cancelación y viajes de ida/vuelta.
- Assets/Scripts/Portals/PortalVisualMotion.cs: movimiento visual de anillos y vórtice.
- Assets/Scripts/Interactions/Interactable.cs y InteractionController.cs: preparación y eventos.
- Assets/Scripts/Mission/EnergyFragment.cs y PlayerReactions.cs: sincronización de la recogida.
- Assets/Scripts/Player/PlayerAnimator.cs y PlayerAttackAnimation.cs: gesto IK inmediato.
- Assets/Materials/M_Portal*, M_Ridge*, M_Summit*, M_Organic*, M_WeatheredRock.mat y Assets/VFX/Presentation: assets creados con APIs de Unity.
- Assets/Scenes/SantuarioPrincipal.unity: únicamente guardada desde Unity.

## Qué verificar en Unity

1. Recoger con E: el brazo se extiende antes de que desaparezca el fragmento y no se repite.
2. Caminar junto al borde en A/B: no hay huecos de cielo en la base ni posibilidad de salir.
3. H abre y cierra ayuda legible a resolución de juego; revisar también formato 16:9.
4. Ambos portales conservan interacción, fundido y punto seguro de llegada.
5. Revisar árbol/tronco y roca/collider desde cerca; medir rendimiento en una partida completa.

## Errores probables

- Reruns de herramientas anteriores pueden volver a mostrar la decoración antigua.
- Las copas y rocas son decoración: los colliders conservan la geometría previa aproximada.
- La medición de un encuadre del editor no garantiza rendimiento de todo el recorrido.
