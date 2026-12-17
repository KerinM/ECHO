# Ampliación de desafíos — 2026-11-28

## Alcance autorizado y comportamiento

Se mantiene SantuarioPrincipal, el Player existente y su PlayerController. No se instalaron paquetes.
El usuario aprobó obstáculos, salto, vida, estamina, dos guardianes y combate cuerpo a cuerpo.

| Acción / sistema | Configuración inicial |
|---|---|
| Movimiento | WASD y cámara existentes; Shift corre mientras haya estamina. |
| Salto | Espacio, altura física 1.6 m, coste 12. Sin doble salto; requiere suelo. |
| Ataque | Clic izquierdo con cursor capturado, alcance 2.8 m, cono frontal, 25 de daño, coste 20, cooldown 0.55 s. Las paredes bloquean el golpe. |
| Vida | 100; protección breve entre impactos. |
| Estamina | 100; carrera consume 18/s; recuperación 22/s tras 1 s de descanso. Tras agotarse, la carrera espera a recuperar el 25 %. Caminar sigue disponible. |
| Curación | Zona de 6 m junto al núcleo, 18 de vida/s. No revive a un jugador derrotado. |
| Derrota | Fundido y reaparición en A (0, 0.1, -25) o B (170, 0.1, -16), según la región. Restaura recursos y conserva fragmentos/guardianes vencidos. |
| Guardianes | Dos gólems de piedra en B, 75 de vida cada uno, tres impactos para derrotarlos. Persiguen cerca de su puesto, con colisiones y retorno a su zona. |
| Ataque enemigo | Aviso naranja previo de 0.6 s; 18 de daño si el jugador sigue cerca y visible; espera 1.7 s entre ataques. |
| Fragmentos | El primero mantiene recogida libre tras el recorrido; los otros dos requieren derrotar a su guardián. Se siguen recogiendo con E. |
| Trampas | Tres zonas rojas, 12 de daño por impacto, con la protección entre impactos del jugador. Se pueden saltar. |
| Victoria / reinicio | Se conserva el flujo del núcleo, panel y recarga de la misma escena. |

Los guardianes usan rocks-large de Kenney Castle Kit y piezas primitivas. No son personajes
controlables. El ataque reutiliza el gesto Interact y un arco de energía: no es una animación
dedicada de espada. Tampoco se importó un FBX de salto; el salto es físico y conserva el Animator actual.

## Montaje

Se ejecutó Tools/ECHO/Setup Challenges y se guardó desde Unity. La herramienta valida referencias,
usa Undo, mantiene un contenedor ChallengeExpansion y no guarda automáticamente la escena.
La reconstrucción se ejecutó una segunda vez para comprobar idempotencia. No se ejecutaron Build Region A/B.

ChallengeExpansion contiene recorridos A/B, aproximación a escaleras, guardianes, curación,
HUD y puntos de reaparición. ChallengeAttack es un hijo del Player con una fuente de audio y el
arco; la herramienta reemplaza únicamente ese arco al reconstruir, sin duplicarlo.
Las nuevas paredes y trampas comprueban una separación de 3 m en planta respecto a los puntos
protegidos del proyecto. La decoración anterior se conserva; falta recorrer todo a mano para
comprobar cruces con árboles, rocas o ruinas existentes.

Hay dos ScreenFader en la escena: la reaparición reutiliza el ya asignado al PortalTraveler.
No se eliminó ninguno ni se seleccionó uno al azar.

## Evidencia de integración observada en Unity

Tools/ECHO/Run Challenge Smoke Tests (Play Mode) terminó con **PASS: 39 comprobaciones de integración**.
La Console del Editor mostró ese resultado y cero errores durante esa partida de prueba.

Las comprobaciones incluyeron:

- Recursos iniciales, rechazo de gasto excesivo y agotamiento de estamina.
- Salto desde suelo, ascenso real, gasto y aterrizaje; rechazo del segundo impulso.
- Recogida del primer fragmento y rechazo del segundo mientras su sello estaba cerrado.
- Ataques reales de PlayerCombat contra ambos GuardianEnemy, con 25 de daño por impacto.
- Liberación y recogida de cada fragmento protegido tras la derrota correspondiente.
- Derrota y reaparición en ambas regiones, conservando dos fragmentos y un guardián derrotado.
- Curación gradual junto al núcleo, tres fragmentos, misión completada y control bloqueado al ganar.
- Reinicio real de SantuarioPrincipal: misión a cero, vida restaurada y guardianes activos.
- Una misma instancia de audio persistente y avance del cabezal musical tras la recarga.

La prueba usa las APIs del juego y teletransportes de prueba; no demuestra un recorrido manual
completo, la usabilidad de los controles, el equilibrio, el audio audible ni el rendimiento.
Se mantiene pendiente la confirmación del usuario en Resultado real de PlanDePruebas.md.

## Compilación y arranque de Windows

Tools/ECHO/Build Windows terminó correctamente el 2026-11-28. Se abrió
Builds/ECHO_SantuarioDelTiempo.exe y se observaron escenario, personaje único, contador 0/3,
vida 100/100, estamina 100/100 e indicaciones de salto y ataque. Se dejó abierto el ejecutable.
Esto confirma el arranque y HUD en Windows, no una partida completa allí. No se registraron cifras de FPS.

Tras repetir Setup Challenges, la lectura de la escena guardada confirmó un PlayerController,
un PlayerVitals, un PlayerCombat, un PlayerRecovery, dos GuardianEnemy, tres DamageZone,
un HealingZone, un PlayerVitalsUI y dos InteractionLock. ChallengeExpansion, ChallengeAttack
y AttackArc aparecen una vez cada uno y jumpEnabled está activado.

## Archivos afectados por esta ampliación

| Carpeta / archivo | Cambio |
|---|---|
| Assets/Scripts/Player/PlayerController.cs | Salto opcional, condición de carrera y conexión con estamina; conserva API previa. |
| Assets/Scripts/Player/PlayerVitals.cs | Vida, estamina, daño, curación y eventos. |
| Assets/Scripts/Player/PlayerRecovery.cs | Reaparición y coordinación con portales/victoria. |
| Assets/Scripts/Player/PlayerCombat.cs | Ataque frontal, gasto, cooldown, arco y sonidos. |
| Assets/Scripts/Interactions/InteractionController.cs | API aditiva para bloquear interacción durante derrota/viaje/victoria. |
| Assets/Scripts/Interactions/InteractionLock.cs | Sello liberable sin acoplar el fragmento a la IA. |
| Assets/Scripts/Mission/EnergyFragment.cs | Referencia opcional al sello, mensaje y rechazo de recogida bloqueada. |
| Assets/Scripts/Mission/GuardianEnemy.cs | Movimiento, aviso de ataque, daño, vida y liberación del sello. |
| Assets/Scripts/Environment/DamageZone.cs | Trampas con consulta de límites físicos. |
| Assets/Scripts/Environment/HealingZone.cs | Curación por proximidad al núcleo. |
| Assets/Scripts/UI/PlayerVitalsUI.cs | Barras, números e indicaciones de estado. |
| Assets/Scripts/Editor/SetupChallenges.cs | Construcción y conexión idempotente con Undo. |
| Assets/Scripts/Editor/ChallengeSmokeTests.cs | Prueba de integración exclusiva del Editor. |
| Assets/Audio/SFX/Attack.ogg y Hit.ogg | Efectos Kenney Impact Sounds, CC0, copiados sin modificar. |
| Assets/Materials/M_ChallengeStone.mat, M_GuardianStone.mat, M_ChallengeEnergy.mat, M_ChallengeDanger.mat | Materiales URP/Lit creados mediante AssetDatabase. |
| Assets/Scenes/SantuarioPrincipal.unity | Modificada y guardada mediante Unity, sin editar YAML a mano. |
| AGENTS.md y docs/ModelCatalog.md | Alcance autorizado y catálogo parcial comprobado. |
| docs/Creditos.md, PlanDePruebas.md y PulidoPendiente.md | Procedencia, pruebas pendientes y estado actualizado. |

Unity genera los archivos meta de los assets nuevos. No se editaron a mano.

## Qué verificar en Unity

1. Iniciar una partida nueva: un jugador, vida/estamina 100 y ningún error de referencias.
2. Mantener Shift hasta agotar estamina: seguir caminando, descansar y recuperar la carrera.
3. Saltar con Espacio sobre obstáculos de 0.8 m y zonas rojas; comprobar golpe de cabeza bajo techos.
4. Recorrer el laberinto de A con teclado/ratón y recoger el primer fragmento una sola vez.
5. Viajar por los portales con vida parcial y estamina baja: sin daño durante el fundido ni bloqueo al llegar.
6. En B, intentar recoger antes de combatir, esquivar el aviso naranja y derrotar a cada guardián.
7. Atacar sin alcance, de espaldas y con una pared interpuesta: no debe dañar al guardián.
8. Caer en A y B con fragmentos recogidos: reaparecer en la región correcta, conservar progreso y recuperar control.
9. Herirse y acercarse al núcleo: curación gradual; completar misión y usar el botón Reiniciar.
10. Comprobar legibilidad de HUD, equilibrio, audio y FPS también en el ejecutable Windows.

## Errores probables y límites

- La IA usa dirección, colisiones y evitación local; no usa navegación global ni un NavMesh.
  Puede atascarse ante recorridos especialmente complejos y requiere revisar sus dos arenas.
- Los obstáculos nuevos pueden coincidir con decoración previa: no se ha borrado esa decoración.
- El salto no tiene clip Mixamo dedicado. El pulido posterior reemplazó el gesto de ataque por animación humanoide IK y articuló los guardianes; consultar PulidoJugabilidad.md.
- Las paredes altas del recorrido no están pensadas para saltarse; los obstáculos bajos y las trampas sí.
- Si se vuelve a ejecutar Setup Player Character, revisar que conserve los componentes añadidos al Player.
- El build y arranque de Windows se comprobaron por separado; falta recorrerlo y medir Stats.
