# Sprint, puntería y munición

Solicitud posterior: eliminar la carrera automática, mejorar disparo en tercera persona,
añadir sonido al disparar y mostrar proyectiles disponibles claramente.

- Stick, incluso a fondo: marcha a un máximo de 4 m/s. Mantener LB/L1 o L3 solicita sprint
  hasta 9.5 m/s con estamina; soltar vuelve a caminar. Teclado: mantener Shift.
- Apuntar con LT/L2 o clic derecho coloca la cámara sobre el hombro derecho, con transición
  de distancia de 5 a 3.1 m y FOV de 60 a 48. Sensibilidad reducida al 65% mientras se apunta.
  Se comprueban colisiones tanto del desplazamiento lateral como de la distancia hacia atrás.
- La trayectoria de la flecha compensa la caída hasta el objetivo bajo la mira cuando existe
  una solución. Sigue siendo un proyectil con gravedad y colisiones, no daño instantáneo.
- BowRelease.wav: sonido propio sintetizado de cuerda y aire, mono 44.1 kHz, 0.32 s.
  BowAudio es independiente de pasos/golpes. Se reproduce una vez por disparo aceptado;
  intentos durante cooldown o sin munición no reproducen audio ni consumen flechas.
- Panel FLECHAS en la esquina inferior derecha, siempre visible: disponibles / capacidad 40.
  Se actualiza al disparar o recoger. Rojo al agotarse. No se depende del texto pequeño de ayuda.

## Verificación

RefinementSmokeTests distingue marcha a stick completo, sprint con LB, retorno al soltar y L3;
comprueba encuadre de hombro/FOV, asignación y una llamada de audio por disparo, contador actualizado
y compensación de trayectoria. Conserva pruebas de trepa positiva, IK, enemigo y muro.
Después se ejecutan Adventure, Presentation y Challenge.

Montaje guardado desde Unity a las 15:59:42. Controles PASS 15 (15:59:56), Refinement PASS 30 (16:00:04), Adventure PASS 14 (16:00:05) y Presentation PASS 20 (16:00:14). Challenge PASS 46 (16:00:40). Total: 125 comprobaciones. Build Windows actualizado: 0 errores, 2 advertencias conocidas, 180.7 MB y 18.5 s; DLL 16:00:55. No se observó el arranque del ejecutable. Captura real de apuntado y munición: docs/BowPoseProof.png.

No se ha verificado auditivamente el balance
ni completado un recorrido manual con el mando físico.

## Qué verificar en Unity

1. Llevar el stick a fondo sin pulsar nada: caminar. Mantener y soltar LB o L3: sprint/marcha.
2. Equipar Q/Y, apuntar con clic derecho/LT y disparar; revisar encuadre y volumen.
3. Observar FLECHAS antes/después de disparar y recoger una flecha.

## Errores probables

- Estamina agotada sigue bloqueando sprint hasta recuperar el mínimo.
- El sonido es procedural; su volumen requiere escucha en los altavoces/auriculares del usuario.
- Flechas bloqueadas por geometría cercana deben impactar esa geometría, aunque el objetivo sea visible
  desde la cámara lateral. No se permite disparar a través de una pared junto al personaje.
