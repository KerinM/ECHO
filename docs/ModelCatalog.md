# Catálogo de modelos consultados

Inventario parcial comprobado en disco el 2026-11-28. No sustituye un catálogo exhaustivo.
Las herramientas deben resolver rutas con AssetDatabase.FindAssets y comprobar el nombre exacto.

| Carpeta bajo Assets/Models | Modelos FBX observados | Uso |
|---|---|---|
| Kenney_CastleKit | rocks-large, rocks-small | Roca disponible para los guardianes de Setup Challenges. |
| Kenney_CastleKit | wall-half-modular, wall-pillar, wall-doorway | Ruinas y pilares comprobados en disco para Polish Gameplay. |
| Kenney_CastleKit | bridge-draw, bridge-straight, bridge-straight-pillar, ground, ground-hills | Inventariados; sin cambios por la ampliación. |
| Kenney_NatureKit | cliff_block_rock, cliff_block_stone, cliff_blockHalf_rock, cliff_blockHalf_stone | Acantilados disponibles; no se regeneran. |
| Player | Character, Idle, Walking, Running, Interact, Victory | Personaje actual; no hay FBX de salto ni ataque específico. |

Los guardianes usan instancias de rocks-large y piezas articuladas con materiales URP/Lit.
El ataque actual usa IK humanoide; no hay clip dedicado de salto. El salto desplaza al Player existente.

Upgrade Presentation utiliza geometrías propias para acantilados, marcos circulares de portal,
árboles ramificados y rocas erosionadas (Assets/VFX/Presentation). Conserva los colliders de los
prefabs ENV_Tree_* y ENV_Rock_* y desactiva solo sus renderers. Los modelos tree_detailed y
tree_pineTallA_detailed fueron inspeccionados y probados, pero no se usan en la presentación final.
