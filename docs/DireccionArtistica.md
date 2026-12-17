# Dirección artística y redistribución del mundo

Solicitud: transformar el conjunto visual y mover laberinto/portales para una exploración más misteriosa.
Se conserva una escena, un personaje, tres fragmentos y los viajes entre dos regiones.

## Distribución

| Elemento | Posición de mundo nueva | Intención |
|---|---|---|
| Jugador y reaparición A | (-2, 0.1, -29) | Entrada mirando hacia el camino al noroeste. |
| Laberinto / fragmento 1 | Centro XZ (-19, 15); altura del fragmento conservada | Recinto lateral descubierto tras seguir el camino. |
| Portal A | (27, 0, 24) | Rincón noreste con vestigios de un patio ritual. |
| Llegada a A | (27, 0.1, 18) | Seis metros delante del portal. |
| Portal B | (173, 0, -21) | Entrada sur de las ruinas del crepúsculo. |
| Llegada / reaparición B | (173, 0.1, -27) | Espacio de llegada despejado. |
| Arena / fragmento 2 | (220, 1, 17) | Arena desplazada junto a su guardián y obstáculos. |
| Fragmento 3 | (190, 2.5, 32) | Conserva escaleras y plataforma existentes. |
| Núcleo | Posición existente | Conserva curación y final de misión. |

Los movimientos son relativos a las posiciones actuales del fragmento/arena, por lo que repetir
la herramienta no sigue desplazándolos. Los destinos de los portales se actualizan mediante sus
referencias reales, y las balizas siguen los mismos objetos. Se desactivan antiguos senderos y
decoraciones ENV_* que ocupaban llegadas o el nuevo paso central.

## Tratamiento visual

- Dos composiciones de suelo de 2048²: variación de césped, tierra y senderos de borde suave.
- Paredes con juntas, piezas biseladas y caliza envejecida; musgo en hiladas bajas.
- Entradas con pilares y arcos segmentados; los pilares principales tienen colisión.
- Pavimento fragmentado, ruinas laterales y vegetación a los lados de los caminos.
- Patios de piedra alrededor de los portales, manteniendo espacio de interacción y llegada.
- Relleno ambiental y una luz direccional de relleno sin sombras que siguen el ciclo día/noche; postprocesado moderado
  y antialiasing SMAA. No se congela ni elimina el ciclo.

Las mallas y mapas de composición son generados por código propio. Las texturas originales
Grass005 y Rock012 son de ambientCG, ya acreditadas. Se mantiene URP/Lit y no se instalan paquetes.

## Aplicación y orden

Tools/ECHO/Art Direction Pass, fuera de Play Mode, en SantuarioPrincipal. Ejecuta el montaje
de los contenedores generados de Polish Gameplay y Upgrade Presentation después de mover sus
anclas, y añade ArtDirection. Usa Undo y marca la escena; no la guarda automáticamente.
Guardar desde Unity. No ejecutar herramientas anteriores por separado sobre el acabado final:
pueden volver a mostrar muros, pavimentos o decoración que esta pasada sustituye.

## Validación

Código runtime y Editor compilaron. Tras recuperar el Editor se verificó la distribución final:

- Test Presentation: PASS, 20 comprobaciones (Console 21:29:05).
- Run Challenge Smoke Tests: PASS, 46 comprobaciones (Console 21:29:56).
- Incluyen posiciones de laberinto/portales, llegada B libre, suelo corregido, luz de relleno
  sin sombras, recogida con gesto previo, viajes A-B-A, combate, regeneración, reaparición,
  victoria y reinicio. Son pruebas de integración; no sustituyen el recorrido manual.
- Quedaron 79 árboles y 85 rocas tras despejar las rutas.
- Build Windows x64 completado: 0 errores, 2 advertencias, 178 MB, 117.7 s (Console 21:34:09).
- Ejecutable nuevo abierto: personaje, HUD, sendero, arco del laberinto y fondo observados.
  No se completó la misión manualmente. La ayuda con H sigue pendiente de confirmación manual.
- Advertencias: pragma obsoleto del shader TextMeshPro y pre-bake desactivado en dos mallas
  de MeshCollider; Unity preparó las colisiones durante este build.

La escena guardada conserva la redistribución. Después de un cierre inesperado del Editor,
los mapas corregidos y tangentes de 26 mallas persistieron como assets. SanctuaryAmbientFill
crea su luz al arrancar si falta la referencia en la escena; esta recuperación pasó la prueba en Unity.
No se han medido FPS ni completado manualmente toda la misión en esta versión.
En la revisión cercana se corrigió la máscara inicial del sendero: SmoothStep de Unity recibe
un progreso normalizado, no dos bordes y una distancia. Se normalizó la distancia antes de suavizar
y se añadió una comprobación de color de tierra en la aparición para evitar esa regresión.
Se revisó que la superficie nueva queda por encima del suelo existente (0.012 m frente a 0 m),
sin sustituir su collider.

## Archivos

- ArtDirectionPass.cs: distribución, composición, arquitectura, vegetación y ajustes de render.
- SanctuaryMasonry.cs: geometrías de bloques biselados, arcos y hojas.
- SanctuarySurfaceMaps.cs: mapas de suelo y material de caliza.
- SanctuaryAmbientFill.cs: relleno ambiental durante el ciclo.
- ThirdPersonCamera.cs: sobrecarga aditiva para revisar yaw/pitch sin modificar el control habitual.
- UpgradePresentation.cs: omite las decoraciones desactivadas al reconstruir árboles/rocas.
- ChallengeSmokeTests.cs: posiciones esperadas de reaparición actualizadas.
- Assets/VFX/ArtDirection, materiales M_Aged*, M_MossySanctuary, M_GroundComposition*, M_Undergrowth,
  M_DryGrasses, M_SanctuaryInlay: recursos creados mediante APIs de Unity.
- SantuarioPrincipal.unity y perfil global de Volume: cambios guardados exclusivamente desde Unity.

## Qué verificar en Unity

1. Seguir el camino desde la aparición hasta la entrada del laberinto; superar el salto y recoger.
2. Encontrar el portal noreste y viajar; comprobar que llega a una zona despejada en B.
3. Llegar a ambos guardianes y a la escalera, obtener los fragmentos restantes y regresar al núcleo.
4. Perder toda la vida en A/B: reaparecer en los nuevos puntos sin perder progreso.
5. Revisar ciclo completo de día/noche, claridad de las entradas y rendimiento a resolución final.

## Errores probables

- Las decoraciones laterales pequeñas no tienen colisión; los muros de desafío y pilares principales sí.
- Los caminos nuevos son orientación visual; requieren un recorrido manual para valorar ritmo y misterio.
- Volver a generar regiones o ejecutar montajes anteriores puede deshacer la composición.
