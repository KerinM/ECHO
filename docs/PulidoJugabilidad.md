# Pulido de jugabilidad y presentación — 2026-11-28

## Cambios solicitados

| Punto | Implementación |
|---|---|
| Regeneración | PlayerVitals espera 2 s desde el último daño aceptado y recupera 12 de vida/s en cualquier región. Cada impacto reinicia la espera. No regenera al estar derrotado ni mientras el control está bloqueado. |
| Núcleo | Mantiene su bonificación de curación, pero también respeta la espera inicial de 2 s. La reaparición continúa restaurando recursos. |
| Ataque del jugador | Animación humanoide mediante IK con preparación, extensión y recuperación; alterna brazos, acompaña con torso y estelas breves. Ya no utiliza Interact para los golpes. |
| Momento del impacto | El daño se resuelve 0.19 s después del inicio del ataque. La visibilidad y el alcance se vuelven a comprobar entonces; un golpe cancelado por derrota/victoria no causa daño. |
| Guardianes | Brazos articulados desde los hombros, inclinación del torso, movimiento de piernas al caminar, reacción al impacto y golpe descendente con aviso circular. |
| Pasos | Tres variaciones más suaves de Kenney, volumen 0.12 al caminar / 0.16 al correr y filtro de paso bajo a 3200 Hz solo en su fuente. |
| Obstáculos | Mallas de muros modulares, piedra clara con relieve normal, cornisas de bronce, entrada con pilares, pavimento y juntas. |
| Trampas | Pequeños pinchos y marcos luminosos que muestran sus límites. Conservan los volúmenes de daño anteriores. |

Las nuevas animaciones son procedurales y no requieren paquetes ni nuevos FBX de Mixamo.
El gesto Interact sigue disponible para las interacciones y Victory se conserva.
El IK se aplica en el Animator del PlayerModel existente; se habilitan el IK Pass y las manos IK
en la máscara de la última capa, sin añadir ni borrar estados del AnimatorController.

## Aplicación y pruebas

Se ejecutó Tools/ECHO/Polish Gameplay y se guardó SantuarioPrincipal desde Unity.
La herramienta modifica únicamente los sistemas indicados y su contenedor RefinedArt.
Los muros originales quedan con MeshRenderer desactivado y conservan los colliders.
No se ejecutaron Build Region A/B ni se modificaron sus contenedores.

La nueva versión de Run Challenge Smoke Tests terminó con **PASS: 46 comprobaciones de integración**,
observadas en la Console de Unity, sin errores durante la ejecución. Incluye:

- Espera sin curación antes de 2 s, segundo impacto que reinicia el plazo y recuperación posterior fuera del núcleo.
- Movimiento medido de la mano durante un ataque IK, preparación de ataque del guardián y daño frontal tras la animación.
- Salto, recursos, sellos, fragmentos, derrota/reaparición A y B, curación, victoria, reinicio y continuidad de la música.

La prueba utiliza APIs y teletransportes de Editor. No acredita una partida manual completa,
la calidad subjetiva de la animación, el volumen escuchado ni una calificación de jugadores.
Resultado real en PlanDePruebas.md sigue pendiente de confirmación del usuario.

Revisión visual posterior: se detectaron superficies casi negras. Se sustituyó el albedo fotográfico
oscuro por piedra de color uniforme compatible con las UV de paleta de Kenney, conservando el relieve.
Se corrigieron las banderas de emisión para URP y se observó el acabado claro en Play Mode.
El menú ahora actualiza los materiales existentes en vez de omitirlos al repetir el montaje.
Una llamada inicialmente probada a LitShader resultó inaccesible en esta versión; se reemplazó
por la API pública de MaterialEditor y Unity volvió a compilar sin errores.

Build Windows x64 completado posteriormente (Console: 2026-11-28 15:45:17, hora del registro).
Se abrió Builds/ECHO_SantuarioDelTiempo.exe y se observaron el personaje, HUD con vida/estamina,
contador 0/3 y ruinas con piedra clara y runas. No se completó la misión manualmente en este build.
Los acantilados del fondo aún muestran huecos y formas fragmentadas; requieren otra pasada de arte.
La escucha subjetiva y las mediciones de rendimiento siguen pendientes.

Hubo un intento inicial revertido por una comprobación incorrecta de null al añadir el filtro
de audio desde el Editor. Se corrigió la comparación de componentes Unity y la aplicación posterior
terminó correctamente. Los errores de importación de materiales de esa reversión no se reprodujeron
durante la partida de prueba posterior.

## Archivos afectados

- Assets/Scripts/Player/PlayerVitals.cs: regeneración y temporizador desde el último daño.
- Assets/Scripts/Player/PlayerCombat.cs: impacto diferido, evento de impacto y eliminación del gesto de recogida en combate.
- Assets/Scripts/Player/PlayerAttackAnimation.cs: nuevo receptor IK humanoide y estelas.
- Assets/Scripts/Player/PlayerFootsteps.cs y Editor/SetupAudio.cs: volumen y variaciones suaves.
- Assets/Scripts/Mission/GuardianEnemy.cs: eventos aditivos de preparación, impacto, cancelación y daño.
- Assets/Scripts/Mission/GuardianAttackAnimation.cs: nuevos movimientos articulados.
- Assets/Scripts/UI/PlayerVitalsUI.cs: instrucciones coherentes con la regeneración automática.
- Assets/Scripts/Editor/PolishGameplay.cs: montaje idempotente con Undo, materiales y ruinas.
- Assets/Scripts/Editor/ChallengeSmokeTests.cs: comprobaciones del nuevo ritmo de combate y regeneración.
- Assets/Audio/SFX/Footstep_01.ogg, Footstep_02.ogg y Footstep_03.ogg: clips más suaves de Impact Sounds.
- Assets/Materials/M_TempleStone.mat, M_TempleFloor.mat, M_TempleBronze.mat, M_CombatTrail.mat y M_HazardRune.mat: materiales URP/Lit creados por Unity.
- Assets/VFX/TempleSpike.asset: malla sencilla generada mediante AssetDatabase.
- Assets/Animations/AC_Player.controller y AM_UpperBody.mask: opciones IK modificadas mediante API de Editor.
- Assets/Scenes/SantuarioPrincipal.unity: montaje guardado desde Unity, sin editar YAML a mano.
- docs/ModelCatalog.md, Creditos.md, AmpliacionDesafios.md, PlanDePruebas.md y AGENTS.md: alcance y evidencia.

Unity genera o actualiza sus meta al importar; no se editan a mano.

## Qué verificar en Unity

1. Recibir daño fuera del núcleo: la vida permanece igual durante 2 s y después sube gradualmente. Otro impacto reinicia la espera.
2. Atacar caminando y parado: se ve la preparación y extensión del brazo, la mano opuesta queda en guardia y no se reproduce la recogida.
3. Entrar en alcance de un guardián: levanta los brazos y muestra el aviso antes del golpe; retirarse durante la preparación permite esquivarlo.
4. Escuchar pasos caminando y corriendo sobre las dos regiones. Ajustar el volumen por escucha, sin tocar música ni ambiente.
5. Recorrer las ruinas, puertas y trampas: la malla visible coincide razonablemente con sus colliders y no tapa la interacción con fragmentos.
6. Comprobar lo mismo en la nueva compilación de Windows, completar la misión y medir rendimiento.

## Errores probables y límites

- Volver a ejecutar Setup Player Character puede reconfigurar la máscara o IK Pass; volver a aplicar Polish Gameplay y revisar.
- Setup Challenges reconstruye sus objetos. Si se ejecuta después, volver a aplicar Polish Gameplay.
- El IK adapta el golpe a este Avatar; comprobar hombros y codos desde varios ángulos. No equivale a captura de movimiento profesional.
- El arte no cambia los recorridos físicos: sigue pendiente el ajuste manual fino de dificultad y decoración existente.
- Una valoración 9/10 requiere nuevas pruebas con jugadores y comparar comentarios; no puede deducirse de compilar o pasar pruebas automáticas.
