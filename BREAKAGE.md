# BREAKAGE

Registro de qué se rompió durante la construcción, en orden cronológico: qué pasó, por qué y cómo se arregló.
Solo entradas reales.

## Formato de cada entrada

```
### NNN — Título corto (AAAA-MM-DD, fase N)

**Qué pasó:** el síntoma observable (error, respuesta incorrecta, comportamiento inesperado).
**Por qué:** la causa raíz, confirmada con un diagnóstico, no supuesta.
**Cómo se arregló:** el cambio concreto (commit).
**Qué aprendí:** lo que cambiaría en el diseño o en el proceso.
```

---

### 001 - Problema al cargar solución (2026-11-26, fase 1)

**Qué pasó:** Al cargar por primera vez la solución después del scaffolding, ambos proyectos salían como "Descargado", pero no se podía ver el contenido de los mismos.

**Por qué:** Se corrió el MSBuild de Visual Studio a mano y dio como resultado que Version 10.0.401 of the .NET SDK requires at least version 18.0.0 of MSBuild. The current available version of MSBuild is 17.14.

**Cómo se arregló:** Se arreglo simplemente volviendo a cargar el proyecto manualmente desde el mismo vs 2026

**Qué aprendí:** lo que cambiaría en el diseño o en el proceso.

### 002 - Problema en tests de escritura (2026-11-30, fase 1)

**Qué pasó:** Los tests de escritura fallaban con un error de conflicto al crear un pedido de reposición, aunque no había otro pedido pendiente para el mismo producto.

**Por qué:** El test no estaba configurado correctamente para manejar casos de conflicto, los primeros 2 tests de escritura utilizaban el mismo SKU.

**Cómo se arregló:** Se corrigió el test para que ambos usen un SKU distinto.

**Qué aprendí:** lo que cambiaría en el diseño o en el proceso.

### 003 - Problema de cultura para numeros decimales en dto (2026-11-30, fase 1)

**Qué pasó:** Al crear un ajuste de stock con un delta decimal, el test fallaba porque el valor decimal se interpretaba con la cultura incorrecta (punto vs coma).

**Por qué:** El test estaba corriendo en una cultura que no era la esperada para el formato de números decimales.

**Cómo se arregló:** Se configuró el test para usar la cultura "en-US" al serializar y deserializar los objetos JSON.

**Qué aprendí:** lo que cambiaría en el diseño o en el proceso.

### 004 - PR mergeado en borrador dejo main sin compilar correctamente (2026-12-11, fase 1)

**Qué pasó:** El pro https://github.com/GastonSKL/lab-inventory-agent/pull/5 se mergeo en main cuando era un borrador con un solo commit, y dejo la rama main sin compilar correctamente. Ese commit no compilaba. Los tres commits siguientes, que fueron el endpoint completo, el id del lote, y los tests, se pushearon a una rama cuyo pr ya estaba cerrado, asi que no llegaba a main.

**Por qué:** No hay nada que impida mergear codigo que no compila, y no verifique el estado del pr antes de seguir trabajando.

**Cómo se arregló:** Se abrio el PR https://github.com/GastonSKL/lab-inventory-agent/pull/6 con los 3 commits que faltaban.

**Qué aprendí:** Antes de pushear a main, verificar que el pr este aprobado y que compile correctamente. No mergear un pr en borrador.