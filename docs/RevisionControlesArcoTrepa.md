# Revisión de mando, arco y trepa

Solicitud: el teclado corre, el mando no; el arco carece de gesto y la subida de bordes no funciona.
Se solicitó también repetir las pruebas de toda la ampliación.

## Correcciones

- Stick izquierdo a fondo (magnitud procesada >=0.9) solicita carrera automáticamente.
  Una inclinación suave conserva marcha analógica; LB/L1 y L3 siguen disponibles.
  Un stick activo tiene prioridad sobre teclas retenidas. Se conserva el límite de estamina.
- PlayerBow tiene un arco en espacio de mundo alineado con el agarre del personaje, cuerda
  que se tensa, flecha preparada y liberación visible. PlayerAttackAnimation controla ambos
  brazos mediante Animator IK y devuelve la locomoción al desequiparlo.
- El estado de apuntado se muestrea en Update, compartido por IK, dibujo y comprobaciones.
  Se evita consultar estados de entrada diferentes entre el bucle del juego y el Editor.
- La flecha sale del agarre del arco hacia el objetivo bajo la mira; ya no nace detrás del
  jugador, delante de la cámara de tercera persona. Se respetan colisiones y cooldown.
- La trepa usa elevación vertical, avance sobre la superficie y descenso hasta apoyarse.
  Revisa altura, normal superior y cápsula libre, excluyendo el propio CharacterController.
  Rechaza techos bajos, enemigos y bordes de más de 1.55 m. Los brazos acompañan la subida por IK.
- La ejecución de Editor fuerza importación antes de empezar una partida nueva. No se cuenta
  una pasada con código anterior o recarga en mitad del juego como validación final.

## Pruebas

RefinementSmokeTests realiza carrera sin botones, subida positiva a bloque de 1 m,
rechazo de techo, tensión mediante LT, evaluación de Animator IK, desplazamiento físico
de la mano, liberación y cooldown, daño por flecha y bloqueo de proyectil por muro.
Después se ejecutan Adventure, Presentation y Challenge en su secuencia de regresión.

Los dispositivos físicos se aíslan durante las pruebas simuladas y se restauran al terminar.
El comportamiento ante pérdida de foco también se restaura; no se guarda ese ajuste.
Unity detectó un XInputControllerWindows / Xbox Controller. Esto confirma reconocimiento,
no equivale a una prueba manual con ese mando.

Montaje final guardado a las 15:47:27. Evidencia observada en Unity:

- Controles: PASS 15 (15:47:41).
- Refinement: PASS 20 (15:47:48), incluidos subida positiva, cuerda/manos y colisiones de flechas.
- Adventure: PASS 14 (15:47:50).
- Presentation: PASS 20 (15:47:58).
- Challenge: PASS 46 (15:48:25). Total final: 115 comprobaciones.
- Build Windows completado: 0 errores, 2 advertencias conocidas, 180.7 MB y 17.9 s.
  DLL del build actualizada a las 15:48:39. No se observó arranque del exe ni se midieron FPS.
- Capturas reales revisadas: docs/BowPoseProof.png y docs/MantleProof.png.

Las pasadas fallidas durante las correcciones se conservan en docs/NeonExecution.log y no se
contabilizan como aprobadas. Se corrigió el proceso de importación y se repitió en partida nueva.

## Qué verificar en Unity

- Inclinar suavemente el stick para caminar y llevarlo a fondo para correr; probar con poca energía.
- Equipar Q/Y, mantener clic derecho/LT y disparar con clic izquierdo/RT/RB.
- Probar impactos, paredes, flechas recuperables, recarga de munición, desequipado y ambas vistas.
- R/B ante un borde bajo: subir, recuperar el control y rechazar techo o pared alta.

## Errores probables y límites

- Las animaciones son procedurales mediante IK; no se importaron clips de arquería o escalada.
- Una prueba sobre un bloque no sustituye el recorrido de todos los bordes irregulares del mundo.
- Estamina agotada impide correr hasta recuperar la reserva mínima; no es un fallo de entrada.
- Mando físico, percepción de suavidad y FPS requieren una revisión manual adicional.

Cambio de preferencia posterior: se eliminó la carrera automática a petición del usuario; ahora se mantiene LB/L1 o L3. Cámara de hombro, sonido y contador: docs/SprintArcoMunicion.md.
