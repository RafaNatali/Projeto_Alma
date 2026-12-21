---
trigger: model_decision
description: Apply Projeto Alma's Living GDD, feature status tags ([IMPLEMENTADO]/[PLANEJADO]/[EM ABERTO]), corporate debt loop, combat/control baselines, Hades-style Ship HUB systems, and decision log workflow when discussing or implementing game design, mechanics, balancing, economy, controls, progression, or technical architecture.
---

# Projeto Alma — Game Design & Living GDD

Antes de projetar, balancear ou implementar mecânicas, economia, controles, combate, progressão, sistemas do HUB ou arquitetura técnica:

1. Leia `Docs/GameDesign/LLM_CONTEXT.md` (e, conforme o impacto, `Docs/Lore/LLM_CONTEXT.md` e `Docs/ArtDirection/LLM_CONTEXT.md`).
2. Sempre audite os scripts/assets reais em `Assets/` antes de declarar o que já existe; marque cada feature como `[IMPLEMENTADO]`, `[PLANEJADO]` ou `[EM ABERTO]`.
3. Ao fechar qualquer nova decisão técnica ou de design com o usuário, registre-a em `Docs/GameDesign/05_Design_Decisions_Log.md` (`DEC-XXX`).
4. Nunca armazene documentação do GDD dentro de `Assets/` — mantenha tudo em `Docs/GameDesign/`.
