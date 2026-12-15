---
name: ui-live-review
description: Revisão de UI/UX ao vivo no Chrome, em tela de celular na vertical, contra o app rodando em http://localhost. Use para revisar, auditar ou conferir uma tela, um fluxo ou o app inteiro "ao vivo", "no navegador", "no Chrome", "no celular", e depois de mudar uma tela, para ver o resultado de verdade. Complementa a skill ui-ux-pro-max (que só tem as regras) com os olhos: abre o app, percorre os fluxos com as contas do seed, tira capturas e aponta o que não é evidente. Trigger: revisar layout, revisão ao vivo, live review, review in chrome, auditar tela, conferir no celular, mobile portrait review.
---

# Revisão ao vivo no Chrome

A `ui-ux-pro-max` sabe as regras, mas não enxerga o app. Esta skill abre o app de verdade, numa tela de celular na vertical, e julga cada tela com aquelas regras e com as do repositório.

**Objetivo de toda revisão:** cada tela deve ser evidente sem explicação. A pessoa sabe onde está, o que fazer agora e o que aconteceu depois do toque.

## 1. Preparar

1. Carregue a skill `ui-ux-pro-max` (regra de `Wrexercise/webapp/AGENTS.md`) e a `claude-in-chrome`. Carregue as ferramentas `mcp__claude-in-chrome__*` numa só chamada de `ToolSearch`.
2. A pilha local precisa estar no ar: `docker ps` mostra `wrexercise-local-app-1`. Se não, peça `run.bat` ao mantenedor (demora e ocupa as portas 80 e 443).
3. Dados: `seed.bat` cria o grupo "Seed de testes" e 4 contas (`scripts/seed/README.md`, com as senhas de teste). `seed.bat --reset` apaga as Jogadas e as Convocações. Rode o seed só com a autorização do mantenedor: ele apaga o que foi criado no grupo.
4. Depois de mudar o frontend, a pilha local só mostra a mudança com `run.bat --rebuild`. Para iterar rápido, rode o Vite contra a pilha local, em segundo plano: `WX_BACKEND=http://localhost npm run dev -- --port 5173 --strictPort`, em `Wrexercise/webapp`. Abra a moldura em `http://localhost:5173/LICENSE-arte.txt`: a sessão é a mesma (o cookie não depende da porta) e a tela se atualiza sozinha a cada mudança. Mudança no backend ainda pede `run.bat --rebuild`. Pare o Vite antes de rodar `scripts/verify.sh`: no Windows, ele trava arquivos de `node_modules` e o `npm ci` falha com `EPERM`. Se a janela do Chrome estiver coberta por outra, a página não desenha quadros: a rolagem suave (`behavior: "smooth"`) e as animações não andam, embora as capturas funcionem. Antes de dar uma rolagem por quebrada, confira com `requestAnimationFrame` se há quadros, ou teste com `behavior: "auto"`.

## 2. A moldura de celular

A extensão não emula um aparelho, e a janela maximizada ignora `resize_window`. Por isso o app roda num `iframe` de 390 px de largura, na mesma origem:

1. `tabs_context_mcp` com `createIfEmpty`, e navegue a aba para `http://localhost/LICENSE-arte.txt` (um arquivo estático da mesma origem, que não carrega o app).
2. Rode o conteúdo de `moldura.js` (nesta pasta) com `javascript_tool`. Ele troca a página pelo `iframe` e deixa em `window.wx` os atalhos:
   - `wx.ir("/caminho")`: navega dentro do app e espera a tela assentar.
   - `wx.info()`: caminho atual, tamanho da tela, rolagem horizontal, alvos de toque pequenos, textos cortados e o elemento com foco.
   - `wx.recarregar("/caminho")`: recarrega o app nesse caminho (um carregamento de verdade, como abrir o link).
   - `wx.rolar(seletorOuPixels)`: rola a tela do app.
   - `wx.doc`: o `document` do app, para consultas pontuais.
   `wx.ir` navega como o botão voltar do navegador (`POP`): não zera a rolagem nem remonta a tela que já está aberta. Para conferir o que acontece depois de um toque, toque de verdade (`computer` → `left_click`) ou use `elemento.click()` em `wx.doc`.
3. Capturas (`computer` → `screenshot`) mostram a moldura no centro. Os cliques usam as coordenadas da captura.

Limites da moldura: a altura é a da janela (cerca de 640 a 844 px, um celular baixo, o pior caso); a barra de rolagem ocupa uns 15 px; `safe-area-inset-*` vale 0; não há câmera, GPS nem toque de verdade (`pointer: fine`). O que depende disso (câmera da evidência, Percurso, modo bolso, instalação do PWA) fica anotado como "não conferido ao vivo".

Trocar de conta: saia e entre pelo app, dentro da moldura. Para montar estados com as outras contas (treino ao vivo de um colega, carta jogada, reação), use `curl` com um pote de cookies por conta contra `http://localhost/api`, em vez de trocar de conta na tela.

## 3. Roteiro por área

Revise uma área por vez, de ponta a ponta, como a pessoa a usa. Para cada tela: estado normal, vazio, carregando, erro e bloqueado.

| Área | Telas e estados |
|---|---|
| Entrada | `/entrar`, `/criar-conta` (convite), redefinição de senha, `/configuracao-inicial` |
| Início (App) | `/grupos/{id}/inicio`: hoje no desafio, feed, pendências de revisão, sem grupo, sem desafio |
| Registrar treino | "Começar agora" e "Já treinei", `/grupos/{id}/atividades/nova`, evidências, portão de revisão, `CARTA_SEM_RESPOSTA` |
| Treino ao vivo | `/grupos/{id}/treino`: cronômetro, marcos, terminar, cancelar, torcer, treinar junto |
| Atividade e revisão | `/atividades/{id}`, `/grupos/{id}/revisar/{atividadeId}`, reações, comentários, corrigir duração, apagar, evidência adicionada depois |
| Grupo e desafio | `/grupos/{id}`, classificação, regras, `/desafios/{id}`, `/grupos/{id}/desafios/novo`, `/grupos/{id}/convidar`, `/grupos/novo`, membro |
| Jogo | praça, Foco, Mão, Mesa, `/jogo/loja`, jogar carta, Fusão, Chegada, resposta, FADIGA, Cutucada, Convocação e IMITA EU! (flag `TodoMundo`) |
| Perfil | `/perfil`, `/perfil/avatar`, `/perfil/configuracoes`, `/perfil/novidades`, apps conectados |
| Notificações | `/notificacoes`, o sino, o diálogo "Novidades" |

A lista de rotas de verdade está em `Wrexercise/webapp/src/navigation/router.tsx`, e as regras de cada tela em `docs/funcionalidades.md`.

## 4. O que olhar em cada tela

Nesta ordem. As regras completas estão em `ui-ux-pro-max/references/quick-reference.md`.

1. **Evidente:** em 3 segundos, dá para dizer o que a tela pede? A ação principal é uma só, visível sem rolar, ao alcance do polegar?
2. **Atenção no lugar certo:** quando algo bloqueia ou muda (portão de revisão, carta sem resposta, erro de formulário, item recém-criado), a tela rola e põe o foco no que explica o bloqueio? O motivo aparece junto do que foi bloqueado, com o próximo passo como botão?
3. **Resposta ao toque:** todo toque tem retorno em até 100 ms (pressionado, carregando, desabilitado com motivo). Depois de concluir, a pessoa vê o resultado sem procurar.
4. **Toque:** alvos de pelo menos 44×44 px, com 8 px entre eles (`wx.info().alvosPequenos`). Nada essencial só no `hover`.
5. **Layout:** sem rolagem horizontal, sem texto cortado, nada escondido atrás da barra inferior ou do teclado, conteúdo com respiro até o fim da rolagem.
6. **Texto:** pt-BR, curto, com os nomes da interface do glossário do `AGENTS.md`. Estado vazio diz o que fazer. Erro diz como resolver.
7. **Navegação:** voltar leva aonde se espera; a aba ativa está marcada; link profundo abre a tela certa.
8. **Acessibilidade:** contraste 4,5:1 nos dois temas, rótulo em botão só de ícone, foco visível, `prefers-reduced-motion` respeitado.
9. **Identidade:** tokens semânticos, adesivos e Anton com parcimônia (`Wrexercise/webapp/AGENTS.md`). As sugestões da `ui-ux-pro-max` não trocam paleta, fontes nem ícones.

## 5. Registrar e corrigir

- Anote cada achado com: tela, estado, o que a pessoa não entende ou não alcança, a regra, e a correção proposta. Classifique: **bloqueia** (a pessoa trava), **atrapalha** (resolve, mas com esforço), **polimento**.
- Correção de fluxo e clareza que não muda regra de negócio pode ser feita na hora. Mudança de estrutura de tela, navegação ou regra precisa do aval do mantenedor (e de ADR, se muda a arquitetura).
- Toda correção visível segue as regras do `AGENTS.md`: `docs/funcionalidades.md`, `versoes.json` e `scripts/verify.sh` na mesma alteração.
- Depois de corrigir, confira de novo ao vivo, na mesma moldura, antes de dar por concluído. Feche as abas que abriu.
