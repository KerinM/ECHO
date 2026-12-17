# Expansión de aventura — 30 de noviembre de 2026

Alcance autorizado: carrera, controles, dificultad, recogidas de vida/energía, barras de enemigos,
arco con flechas recuperables, dos vistas, trepa e iluminación. Se conserva una escena y un jugador.

## Implementación

- Carrera: caminar 4 m/s, correr 9.5 m/s; aceleración 28 y frenado 32. Shift izquierdo/derecho,
  LB/L1 o mantener L3. Estamina de carrera 9/s. Es un ajuste propio, no una reproducción medida
  del movimiento de GTA San Andreas. El clip de carrera existente se conserva.
- Dificultad al iniciar y mediante F2/View: Explorador, Normal y Desafío. Ratón, teclas 1/2/3
  o cruceta y A/cruz. Explorador reduce daño enemigo al 60%, velocidad al 80% y aumenta daño
  recibido por guardianes al 140%; Desafío usa 150%, 120% y 80%. Normal mantiene valores previos.
  El selector bloquea movimiento y cámara mientras está abierto. Se vuelve a elegir al reiniciar.
- Guardianes: barras de vida orientadas hacia la cámara, sin números. Al derrotarlos dejan
  una esfera rosa de vida (+35), una verde de energía (+40) y cuatro flechas. Las recogidas se
  consumen por proximidad si hacen falta; la vida recogida no espera el temporizador de regeneración.
- Arco: Q/Y/triángulo alterna entre arco y combate cercano. Clic derecho/LT-L2 apunta;
  clic izquierdo/RB-R1/RT-R2 dispara. Doce flechas iniciales, máximo cuarenta, daño base 35,
  trayectoria con gravedad y comprobación de colisiones. Las flechas quedan recogibles al impactar.
  Arco geométrico propio y mira: no incluye un clip humanoide dedicado para tensar la cuerda.
- V/R3 alterna tercera y primera persona. En primera persona se oculta el modelo de piel para
  no ver el interior de la cabeza, manteniendo su sombra. No hay un segundo controlador.
- R/B/círculo trepa superficies bajas de 0.3–1.45 m, con detección de pared, parte superior y
  espacio para el cuerpo. No es escalada libre de acantilados. Movimiento mediante CharacterController.
- HUD de controles más grande, agrupado por acción, con arma, flechas, carrera y dificultad.
- Iluminación: relleno ambiental más claro, exposición +0.25 y viñeta menos intensa, manteniendo
  el ciclo y los haces existentes. No se instala ray tracing ni nuevos paquetes.

## Herramientas y comprobación

Setup Adventure Expansion usa Undo y deja la escena sin guardar. El flujo explícito de aplicación
solicitada ejecuta Setup Neon Experience y Setup Adventure, guarda mediante Unity, ejecuta pruebas
y compila Windows. La solicitud se consume una vez; no vuelve a montar sin petición pendiente.

AdventureSmokeTests comprueba desplazamiento físico de carrera con un mando virtual, recogidas,
consumo y recuperación de flechas, dificultad, recompensas, rechazo de trepar al vacío y las dos vistas.
Después se ejecutan las pruebas anteriores en partidas nuevas.

Montaje aplicado y guardado desde Unity a las 15:29:34. Comprobaciones observadas:

- Neon Controls: PASS 15, 15:29:48.
- Adventure: PASS 14, 15:29:50. Incluye IsRunning y desplazamiento mayor a 7 m durante
  la ventana de prueba de carrera de 1.2 s con mando virtual.
- Presentation: PASS 20, 15:29:58.
- Challenge: PASS 46, 15:30:24.
- Total: 95 comprobaciones. Captura real actual: docs/NeonPreview.png.
- Build Windows de esta expansión completado: 0 errores, 2 advertencias, 180.7 MB y 21.2 s.
  DLL actualizada a las 15:30:42. Advertencias conocidas: TextMeshPro y pre-bake de dos MeshCollider.
  No se ha observado el arranque de este ejecutable ni medido FPS.

No hay prueba de mando físico ni medida de FPS. La trepa tiene detección implementada y rechazo
al vacío probado, pero no se completó una prueba positiva de subida ni recorrido manual de bordes.
El arco es una base funcional y geométrica, sin animación dedicada; no afirmar acabado final.

## Catálogo solicitado

Se revisaron el [catálogo de skills](https://github.com/majiayu000/claude-skill-registry) y la guía
[Unity uGUI](https://github.com/majiayu000/claude-skill-registry-data/blob/a21980a5b576646393ed574f158d7dd92fae4c3f/data/unity-game-ugui-design/SKILL.md).
Es un catálogo, no un paquete de gráficos o animaciones. Se tomaron como referencia CanvasScaler,
anclajes y barras en espacio de mundo; no se instaló código ajeno ni su servidor MCP.

## Qué verificar en Unity

- Elegir dificultad y correr con Shift/LB/L3; comprobar sensación y animación en el equipo real.
- Equipar arco, apuntar, disparar a paredes y guardianes y recuperar las flechas.
- Derrotar un guardián y recoger vida/energía; comprobar barras sin etiquetas numéricas.
- Alternar vistas cerca de muros, portales y escaleras. Probar R/B en obstáculos bajos.
- Recorrer toda la misión con mando físico y medir rendimiento; las pruebas automáticas no lo sustituyen.

## Errores probables y límites

- Las recogidas llenas permanecen disponibles; no se consumen al tener vida/energía/munición máximas.
- No hay animación dedicada de trepa ni de tensar el arco; la trepa es una transición de movimiento.
- La trepa no debe permitir atravesar muros altos ni guardianes, pero requiere recorrido manual amplio.
- El modelo del arco y las flechas es geométrico. La iluminación adicional es aproximada.

Actualización posterior: la revisión de mando/arco/trepa añade carrera automática con el stick
al fondo, animación procedural IK de arco y trepa, y una prueba positiva de subir a un bloque.
Sustituye las limitaciones anteriores de trepa no verificada. Evidencia y resultados actuales
están en docs/RevisionControlesArcoTrepa.md; no hay clips nuevos ni prueba manual de mando físico.