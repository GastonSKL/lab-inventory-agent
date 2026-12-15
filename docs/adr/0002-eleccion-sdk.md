# ADR-0002: Elección del SDK para el desarrollo del agente

- **Estado:** Aceptada
- **Fecha:** 2026-12-15

## Contexto

Se necesita elegir que SDK utilizar para el desarrollo del agente, considerando que el proyecto está basado en Claude y que se requiere un control adecuado sobre el proceso de iteración y la confirmación humana. Los dos paquetes considerados son el SDK oficial de Anthropic y Microsoft.Extensions.AI, cada uno con sus ventajas y desventajas en términos de control, integración y funcionalidad. Ambas opciones usan el paquete "Anthropic", el sfk implementa IChatClient, y con AsIchatClient() se usa a traves de Microsoft.Extensions.IA. La decision no es simplemente "que SDK", si no, que capa programar.

## Opciones consideradas

1. **Opción A**: SDK oficial de Anthropic, el loop lo escribo yo, la confirmacion humana es natural, los limites en las iteraciones son claros, cuenta con un response.Usage completo, y tiene todas las funciones de Claude.
2. **Opción B**: Microsoft.Extensions.AI, tiene loop automatico, la confirmacion humana es artificial, los limites en las iteraciones son confusos, no cuenta con un response.Usage completo, y no tiene todas las funciones de Claude. Este, puede cambiar de proveedor (Llama, OpenAI, etc), trae los middlewares listos, y las herramientas del sdk de mcp para C#, se conectan directo con IChatClient

## Decisión

Se eligió el SDK oficial de Anthropic, ya que ofrece mayor control sobre el proceso de iteración y una mejor integración con las funcionalidades de Claude.

## Consecuencias

- Aprender sobre el loop manual de tool calling y la confirmación humana natural.
- Se pierde poco, ya que el proyecto en si esta hecho sobre claude, asi que poder cambiar de proveedor no aporta mucho.
