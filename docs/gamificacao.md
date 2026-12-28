# Gamificação — Wrexercise

> **Status:** proposta refinada; as fases G1 (modo Jogo e cena), G2 (Energia), G3 (cartas), G4 (Respostas), G6 (avatar importado e Enfeites) e G7 (Rival da semana) estão implementadas, e a G5 (Missões) ainda não. A direção geral está em `decisoes/0023-gamificacao.md`, com as mudanças de `decisoes/0024-cartas-e-avatar-importado.md`, as regras de Energia e Jogadas de `decisoes/0033-regras-de-energia-e-jogadas.md`, a ordem dos bônus de `decisoes/0034-ordem-dos-bonus-de-energia.md`, os detalhes das cartas de `decisoes/0035-cartas-e-jogadas.md` as Respostas de `decisoes/0036-respostas.md` o avatar importado e os Enfeites de `decisoes/0037-avatar-importado-e-enfeites.md` o Rival da semana de `decisoes/0038-rival-da-semana.md`, a meta diária de `decisoes/0040-meta-diaria.md` e o avatar dormindo de `decisoes/0057-avatar-dormindo.md`. O formato da folha de sprites está em `avatar-formato.md`, e o avatar base e o kit de camadas estão em `avatar-kit.md`. Cada fase atualiza `funcionalidades.md` quando for entregue.

## 1. Visão

O modo **Jogo** é uma tela inicial alternativa, leve e bem-humorada, para quem gosta de um toque de jogo. Cada pessoa escolhe entre **App** (a tela inicial de hoje) e **Jogo**. Nada muda para quem continua no App.

No Jogo, os membros do grupo aparecem como avatares em pixel-art, numa praça. Os treinos verificados rendem **Energia**. A Energia compra **cartas**, que viram provocações amistosas entre colegas: objetivos extras e opcionais que, quando cumpridos, rendem Energia para os dois. Missões semanais e o Rival da semana completam a experiência.

### 1.1. Princípios

1. **A meta oficial vem primeiro.** O Jogo nunca altera a verificação, as metas, a classificação nem as sequências.
2. **Recompensa constância.** O único critério de desempenho é a duração relativa à meta do grupo, e só em cartas opcionais (+10 MIN e +20 MIN).
3. **Ninguém prejudica ninguém.** Nenhuma interação remove Energia de outra pessoa, invalida atividades ou dificulta a meta de outra pessoa. A FADIGA (§5.4) só reduz a Energia futura de quem recusou, deixou expirar ou não cumpriu uma carta, nunca a já ganha.
4. **Simples e discreto.** Nada de missões diárias nem lembretes automáticos: o aplicativo nunca cobra ninguém sozinho. A Cutucada (§3.5, `decisoes/0063-cutucada.md`) é permitida porque parte de um amigo, de propósito, e só para quem dorme. A única aposta é a carta APOSTA, que só arrisca a Energia de quem a joga.
5. **Toda carta faz algo que não dá para fazer de graça.** Recusar uma carta não custa Energia, mas dá FADIGA a quem recusa: os próximos 3 treinos não rendem Energia, o grupo vê a bateria fraca e a pessoa não provoca até recarregar (§5.4, `decisoes/0059-fadiga.md`, `decisoes/0089-fadiga-visivel-e-recusa-com-peso.md`, `decisoes/0095-fadiga-sem-energia.md`).
6. **Tudo calculado no servidor**, a partir dos dados que já existem sempre que possível.
7. **A classificação continua igual.** A Energia não aparece no ranking e não existe ranking de Energia.

### 1.2. Direção criativa

Pixel-art contemporâneo com estilo de vida urbano: streetwear, tênis, roupa de academia, fones de ouvido, café, academia, praça com barra de calistenia.

Evitar fantasia, medieval, monstros, magia, armas, combate, classes e atributos de RPG. As cartas são bilhetes de provocação entre amigos, não feitiços.

O avatar é uma versão estilizada de uma pessoa real.

### 1.3. Identidade visual do Jogo

O Jogo é a parte mais expressiva da identidade Wrexercise (`decisoes/0027-identidade-visual-wrexercise.md`): um fliperama urbano onde a turma se encontra. As regras abaixo valem para as fases G1 a G7 e não mudam nenhuma mecânica.

- **Cena:** uma quadra ou praça urbana vista em ¾, no mesmo ângulo dos avatares, com asfalto, marcações tracejadas de quadra, um alambrado ou mureta, a barra de calistenia (§9.3) e no máximo um grafite discreto. Nada de grama de RPG, pedras, tochas ou castelos.
- **Paleta da pixel art:** os tons da marca guiam o cenário e as molduras: Asphalt `#222633` e uma rampa de cinzas-azulados para o chão, Chalk `#F5F1E8` para as linhas, Coral `#FF684A`, Electric Violet `#7957E8`, Signal Yellow `#FFD34E` e Lime `#A8D978` como acentos. Peles e cabelos continuam com as próprias rampas (`avatar-kit.md`). Salve a paleta na skill como `wrexercise` e use `Sprite(palette="wrexercise")`.
- **UI em volta da cena:** componentes comuns do aplicativo (tokens de `styles/index.css`). Violeta (`game`) marca o que é do Jogo: saldo de Energia, Mão, botão de jogar carta. Amarelo (`reward`) é recompensa e conquista; lime (`progress`), progresso das Missões e da meta.
- **Selos:** Missões, Rival e situação de Jogada usam os selos `badge-*` (caixa alta, contorno, sombra de adesivo). O Rival da semana ganha um selo com o número da posição, como placar.
- **Movimento:** só as animações das folhas (§4.2) e as encenações (§3.3). A UI em volta usa os mesmos `pop` e `burst` do aplicativo, uma vez, e respeita `prefers-reduced-motion`.

#### Cartas

- **Mesma moldura para todas** (§4.4): contorno grosso escuro, cantos levemente recortados e um número de preço no canto, como etiqueta de placar.
- **Hierarquia fixa:** nome em Anton e caixa alta (como no catálogo, §6.1); selo do tipo; ícone em pixel de 32×32; efeito em uma frase curta; preço em EN.
- **Provocação e Resposta:** a moldura e a hierarquia são as mesmas, e muda só o acento. Provocação usa coral, com uma faixa de "linhas de movimento" no topo. Resposta usa violeta, com a faixa em halftone. O selo do tipo diz o nome por extenso, para a diferença não depender só da cor.
- Nenhuma carta nova e nenhuma carta de defesa (§11). Os efeitos são os de §6.1.

## 2. Modos da tela inicial

| Modo | Tela inicial (`/grupos/:id/inicio`) |
|---|---|
| `App` | A tela atual, sem mudanças. |
| `Jogo` | A cena do grupo (§3). |

- O modo é uma preferência da conta e vale em todos os dispositivos.
- O padrão é `App`, inclusive para contas novas.
- No modo App, a tela inicial mostra **uma vez** um cartão convidando para experimentar o Jogo. A pessoa pode ativar ou fechar o cartão. A dispensa fica num cookie comum, como a do aviso de instalação.
- A troca de modo fica em Configurações.
- Todos acumulam Energia e têm avatar, mesmo no modo App.
- **Cartas só circulam entre pessoas no modo Jogo.** Ninguém envia uma carta para quem está no modo App. Se o destinatário passar para o modo App, as Jogadas abertas seguem o curso normal e expiram.

## 3. Cena do grupo

A tela Jogo mostra:

- a cena com o avatar de cada membro ativo do grupo;
- o seu progresso na semana (o mesmo anel da tela App, em versão compacta);
- logo abaixo da praça, a sua Mão de cartas com a Mesa e o saldo de Energia na primeira linha (a partir das fases G2 e G3);
- o aviso de atividades para avaliar, como hoje.

A tela não tem um botão próprio de "Registrar atividade": o registro já está na navegação inferior (celular) e na lateral (computador).

### 3.1. Layout

- Vista em ¾, a mesma dos avatares: a mureta do fundo, a porta e os prédios aparecem de frente, e o chão aparece achatado. O céu é transparente: o fundo do aplicativo faz o papel de céu.
- Os avatares ficam numa **elipse larga e baixa**, no centro do chão, sobre o oval pintado na praça. Quem fica na frente cobre parte de quem fica atrás. A folha é vista de cima, em 8 direções, sem espelho (`avatar-formato.md` §6). Parado, cada avatar olha para o centro da elipse: quem fica embaixo aparece de costas (`norte`), e quem fica em cima, de frente (`sul`). Nas encenações, ele olha para onde anda ou para o alvo.
- A ordem de desenho segue o y dos pés: quem está mais abaixo na tela fica na frente. Os objetos soltos no chão (barra, caixotes, floreiras) são camadas à parte, ordenadas pela base da mesma forma: quem passa atrás de um objeto some por trás dele.
- Escala inteira, com `image-rendering: pixelated`. O quadro de 32 px aparece em 2× (64 px). A praça tem 360×400 px, encolhe por inteiro em telas mais estreitas e cresce por inteiro, até 420 px de largura, nas mais largas (aí a escala deixa de ser inteira, como quando encolhe). Com 10 membros, a elipse tem raios de 148 px e 76 px; com menos, ela encolhe na mesma proporção, para que os vizinhos fiquem à mesma distância, até um mínimo de 60 px e 48 px. O raio vertical mínimo deixa quem fica atrás visível acima de quem fica na frente. A escala é sempre 2×, qualquer que seja o tamanho do grupo.
- O nome de cada avatar só aparece durante as encenações, para quem atua nelas; no Foco, o nome fica no painel. Os 3 primeiros da Classificacao do desafio em destaque têm sempre uma medalha embaixo do avatar (🥇, 🥈, 🥉), antes do nome quando ele aparece; só com o desafio em curso ou encerrado, e só para quem já tem atividade verificada no desafio.
- **Sem Placar** (`decisoes/0079-desafio-em-destaque-na-pagina-do-grupo.md`): a praça não tem faixa de Classificacao. As medalhas bastam; a Classificacao completa, com o motivo de cada posição, fica na página do grupo.
- Os Enfeites da vitrine (§9.2) ficam **no chão**, no cantinho de cada dono, fora da elipse: atrás de quem está na metade de trás, ao lado de quem está na metade da frente. Quantos aparecem depende do tamanho do grupo: até 4 membros, 3 por pessoa; 5 ou 6, 2; 7 ou mais, 1. Quem vê tem sempre a própria Vitrine inteira no chão (`decisoes/0105-enfeites-explicados-e-vitrine-de-quem-ve.md`). Eles são ordenados pela base, como os avatares e os objetos. O miolo da elipse (80% dela) é o palco das encenações e fica sempre livre. Um Enfeite na frente de alguém nunca cobre a cabeça nem o tronco; atrás, ao menos metade dele aparece; ele nunca fica sobre o selo debaixo dos pés de alguém (medalha, dias seguidos, FADIGA, Rival); dois Enfeites nunca dividem o mesmo chão, e um nunca esconde mais da metade do outro; o caminho da porta, a barra, os caixotes e as floreiras ficam livres. Sem chão livre no cantinho, o Enfeite procura em volta do dono, cada vez mais longe; só não aparece quando não há chão por perto. As vagas são preenchidas por ordem (a primeira de todos, depois a segunda), de quem está na frente para quem está atrás. A conta fica em `enfeitesNaPraca.ts`; ver `decisoes/0050-enfeites-no-chao.md`.
- Tocar num avatar, o próprio ou o de um colega, abre o Foco (§3.5).

### 3.2. Poses

A pose de cada avatar vem de `GET /api/grupos/{id}/cena`, calculada a partir do status semanal no desafio em destaque e das atividades **deste grupo na semana corrente** (segunda a domingo, no fuso do grupo):

| Situação | Pose |
|---|---|
| Treina ao vivo agora (`EmAndamento`, `decisoes/0078-treino-ao-vivo.md`) | `treinando` (`correr` na Corrida, `andar` na Caminhada), com a bolha "AO VIVO" |
| Tem atividade `AguardandoFeedback` ou `EmRevisao` | `treinando` |
| Meta cumprida (`metaCumprida`) | `comemorando` |
| Nenhuma atividade deste grupo nas últimas 48 horas, sem contar as `Rejeitada` e as `Anulada` | `dormindo`: sentado no chão, com um "Zzz" |
| Demais casos, sem desafio ou a semana não conta | `parado`, com uma variação de vez em quando (`alongar`, `olhar`) |

**Ao vivo** (`decisoes/0078-treino-ao-vivo.md`): quem começou um treino ao vivo treina na praça com a bolha "AO VIVO", os minutos e as Torcidas recebidas. Quem treina ao vivo fica lado a lado, logo depois de quem vê (Treino junto). A praça consulta a cena a cada 30 segundos enquanto está visível. No Foco de quem treina ao vivo, o botão "Torcer" manda uma Torcida, uma vez a cada 10 minutos.

As variações de `parado` tocam em momentos pseudoaleatórios, com semente no identificador do usuário, para que os avatares não se mexam todos juntos.

**Dormindo** (`decisoes/0057-avatar-dormindo.md`): a regra das 48 horas vale com ou sem desafio, e quem entrou no grupo há menos de 48 horas não dorme. A resposta traz `dormindoDesde` (a última atividade válida, ou a entrada no grupo) só para quem dorme. Ao abrir a praça, quem dorme faz `adormecer` e passa a `dormindo`. Um "Zzz" sobe da cabeça e, a cada 14 a 28 s, uma bolha de sonho com um halter que vira um tênis toma o lugar dele (`ambiente.png`, linhas 5 e 6). Cada um vê o próprio avatar dormindo, sem notificação: nada de lembrete (§1.1).

### 3.3. Encenações

As interações acontecem no centro do círculo. Como tudo é assíncrono, cada pessoa vê as encenações que ainda não viu na próxima vez que abre a cena.

| Evento | Encenação |
|---|---|
| Carta recebida | O remetente anda até o centro (`andar`), vira para o destinatário e arremessa (`arremessar`). A carta voa em CSS, o destinatário a pega (`receber`) e o remetente volta ao lugar. |
| Carta aceita (vista pelo remetente) | O destinatário faz `aceitar`. A carta se dobra num objetivo ativo. |
| Carta recusada (vista pelo remetente) | O destinatário faz `recusar` e a carta desliza para fora. |
| DESAFIO DUPLO | Igual a "carta recebida", com os papéis trocados. |
| Jogada concluída | O destinatário faz `comemorando` e a carta vira com o carimbo CONCLUÍDA. |
| Jogada expirada | A carta some com o carimbo EXPIRADA. Nenhum avatar reage. |
| Rivais da semana | Quem escolhe vê na hora, e o Rival na primeira visita: os dois avançam um passo e fazem `provocar`. Quando o resultado é final, quem escolheu vê o vencedor fazer `comemorando`. |
| Missão concluída (G5, ainda não implementada) | `comemorando` com um brilho em CSS. |
| Enfeite novo (vista só pelo dono) | `comemorando`, e o Enfeite cai no chão com o mesmo brilho (§9.2), mesmo que o tamanho do grupo o esconda fora da encenação. |

- O movimento vertical usa o mesmo `andar` de lado, com um balanço de 1 a 2 px. O deslizamento na vertical é aceito como estilo.
- No máximo uma encenação de cada vez, e no máximo 3 em sequência por visita. As demais aparecem só como estado final.
- Tocar na tela pula a encenação. Ela nunca bloqueia a navegação nem o registro de atividade. A exceção é a Chegada de uma carta que espera resposta (§6.3, `decisoes/0076-chegada-da-carta-e-treino-antes-do-aceite.md`): ela toma a tela até a resposta, e a encenação "carta recebida" abaixo fica só para cartas que chegaram já respondidas ou expiradas.
- **Quem acordou:** quem dormia na última visita de quem vê e agora está acordado faz `levantar`, uma vez, antes das outras encenações. Todos juntos contam como uma encenação. A lista de quem estava dormindo fica no cookie comum `wx_dormindo_<grupo>` (o começo de cada identificador), gravado ao fim da encenação ou quando não há ninguém para acordar.
- **Quem dorme numa encenação:** para andar ou fazer qualquer pose de pé (arremessar, aceitar, recusar, provocar, comemorar), faz `levantar` antes e `adormecer` depois. Atingido por uma carta, faz `acordar` (um susto, sentado) no lugar de `receber`.
- Com `prefers-reduced-motion`, as poses ficam estáticas e as cartas aparecem no lugar final, sem voo.
- As animações só rodam com a página visível.
- A cena sabe o que já foi visto pelas colunas `vista_em` (destinatário) e `resultado_visto_em` (remetente) da Jogada. Por isso, na G3, só "carta recebida", "carta aceita" e "carta recusada" têm encenação; Jogadas concluídas ou expiradas aparecem já no estado final, com o carimbo (`decisoes/0035-cartas-e-jogadas.md`).

### 3.4. Vida na praça

Entre as encenações, a praça tem luz e movimento próprios. Nada disso é encenação: não conta no limite de 3 por visita, não marca nada como visto e não depende do servidor.

- **Sombras:** cada avatar, o pombo e a bola têm uma sombra oval sob os pés. A sombra fica no chão quando o avatar pula.
- **Período do dia:** a luz segue a hora do aparelho de quem vê a cena. Amanhecer (5h às 7h): tom coral claro. Dia (7h às 17h): sem filtro. Entardecer (17h às 19h): violeta para coral. Noite (19h às 5h): violeta escuro. Os nomes dos avatares ficam acima da luz. A luz tinge só a praça: o céu transparente fica de fora.
- **Luminárias:** uma acima da porta do fundo, espelhada, com a cúpula centrada na porta, e duas no chão, ao lado das floreiras da frente. Elas acendem no entardecer e à noite, com um brilho em degraus feito em CSS. As posições acompanham o chão atual da praça; mude-as em `VidaNaPraca.tsx` se a praça mudar.
- **Eventos de ambiente:** um de cada vez, a cada 12 a 25 s, e o primeiro de 3 a 6 s depois de abrir a cena:
  - Um pombo pousa num trecho livre do chão (fora da elipse), bica o chão, anda alguns passos e vai embora. À noite não há pombos. Com alguém dormindo, em 60% das vezes ele pousa ao lado dessa pessoa, virado para ela, e dá um passo curto na direção dela.
  - Dois vizinhos `parado` se viram um para o outro e conversam por 5 s; no meio, um deles faz `olhar`.
  - Uma bola entra pela borda de baixo e rola até um avatar `parado`, que a devolve com `arremessar`.
- **Entrada:** na primeira visita do dia (cookie `wx_entrada_praca`, com a data local), cada avatar chega ao seu lugar sem atravessar parede. A porta do fundo abre, e quem fica na metade de trás da elipse sai por ela, um de cada vez: dá um passo para fora (`andar`) e corre (`correr`) até o lugar; depois, a porta fecha. Quem fica na metade da frente sobe correndo pela borda de baixo, que é aberta. Em grupos de até 3 pessoas, todos saem pela porta. A porta é um recorte à parte (`ObjetosPraca.tsx`), pronta para outras encenações. As encenações começam depois da entrada. Tocar na praça pula a entrada. Na troca de grupo pelo seletor, os colegas do grupo anterior saem correndo, rápido, por onde entrariam (quem vê fica, e os Enfeites deles somem junto), e os colegas do grupo novo fazem a entrada, mesmo que ela já tenha acontecido no dia. Quem vê anda do lugar antigo até o lugar novo, que muda com o tamanho do grupo.
- **Toque:** tocar num avatar faz ele dar um pulinho enquanto o Foco abre. Quem dorme não pula: toma um susto no Foco (§3.5).
- Durante uma encenação ou a entrada, os eventos param e o pombo levanta voo. Com `prefers-reduced-motion`, não há eventos, entrada nem pulinho; a luz e as luminárias continuam. Com a página escondida, nenhum evento começa.
- A arte (pombo, bola, luminárias, o "Zzz" e a bolha de sonho) fica em `webapp/public/ambiente.png`, gerada por `pixel-art/ambiente/build.py`.

### 3.5. Foco

Tocar num colega abre o **Foco**: a câmera se aproxima dele dentro da própria praça, e é dali que se joga uma carta ou se escolhe o Rival. Tocar no próprio avatar abre o mesmo Foco, com a Vitrine no lugar da Mão. O alvo fica na URL (`?foco=`), então o botão voltar fecha o Foco. A lógica está em `useFoco.ts`; o painel, em `PainelFoco.tsx`; a Mão, em `MaoJogo.tsx`; a Mesa, em `MesaJogadas.tsx`.

- **Câmera:** uma camada dentro da praça com `translate` e `scale` (2,2× no Foco, 2× na ação), com transição de 450 ms. Ela leva o chão, os avatares, os objetos e a luz. O alvo gira de direção em direção até `sul`, olhando para quem vê, com a pose `parado` das 8 direções (`getGiro`), sem arte nova. Os outros avatares e os Enfeites deles ficam apagados, e os Enfeites do alvo que não estavam no chão caem em volta dele; os eventos de ambiente e as encenações esperam o Foco fechar. Ao abrir, a página rola até o alto da praça, com a Mão logo abaixo.
- **Quem dorme:** não gira nem pula. Ao abrir o Foco, faz `acordar` e volta a dormir. Atingido pela carta, faz `acordar` no lugar de `receber`. Se quem joga, ou um dos dois do Rival, dorme, faz `levantar` antes do giro ou do passo e `adormecer` no fim.
- **Painel:** na parte de baixo da praça, fora da câmera. Mostra o nome, a Vitrine, a semana no desafio, a sequência, os totais e o Rival da semana, com link para a página do membro. Para quem dorme, mostra "Dormindo há N dias". As Jogadas entre os dois ficam na Mesa.
- **Percurso ao vivo** (`decisoes/0084-percurso-gps-no-treino-ao-vivo.md`): quando o colega treina ao vivo gravando o Percurso, o painel mostra, ao lado do selo "Ao vivo há…", um selo com a distância até agora. Tocar nele abre uma janela com o mapa do trajeto (aparado, sem os primeiros e os últimos 200 m), refeito a cada 30 s. O selo não ocupa altura nova: a regra de **Altura** continua valendo.
- **Cutucada** (`decisoes/0063-cutucada.md`): no Foco de um colega que dorme, o botão "👉 Cutucar Nome" abre as 6 mensagens prontas (`textosCutucada.ts`) e "✍️ Escrever a minha", um texto de até 80 caracteres que só o colega lê (`decisoes/0064-cutucada-com-texto.md`). Tocar numa mensagem pronta, ou em "Enviar", manda a cutucada, grátis. Quem dorme leva um susto (`acordar`) e volta a dormir, e o painel passa a mostrar "Você já cutucou Nome hoje." por 24 horas. O colega recebe a notificação `Cutucada`, com push. Na praça, quem dorme e foi cutucado nas últimas 24 horas mostra uma bolha com o emoji da última cutucada (💬 para a escrita, sem o texto) e "×N" quando há mais de uma, vista por todos. Se o colega voltar a treinar, quem cutucou ganha o bônus Despertador (§5.1).
- **Mão:** uma só, logo abaixo da praça, dentro e fora do Foco. Ao abrir o Foco, ela sobe até ficar sob o painel e as cartas são distribuídas uma a uma, em leque. As cartas em Jogadas abertas ficam na Mesa e deixam na Mão uma vaga reservada, tracejada. Tocar seleciona: a carta sobe, cresce e balança. Para jogar, arrasta-se a carta para cima ou toca-se em "Arremessar"; o botão garante uma alternativa ao arrasto. Durante o arrasto, um anel de mira pulsa sob os pés do alvo. Antes do arremesso, a Mão confere os limites de §6.3 que as Jogadas do grupo mostram (Jogada aberta entre os dois, carta para a mesma pessoa em 24 horas): as cartas ficam apagadas e o texto diz o motivo. O servidor confere tudo de novo.
- **Prévia:** no Foco, com uma carta escolhida, a linha da Mão diz o que ela vai pedir a este colega, o que cada um ganha e o prazo: "Ana vai precisar de um treino que não seja Ciclismo. Se cumprir: Ana +35 EN, você +35 EN · até qui, 20h. Se não, você recebe +17 EN de volta." (decisão `0074`). O texto repete o primeiro nome, sem pronome. O servidor calcula a prévia com as mesmas funções do arremesso (`GET /api/grupos/{id}/jogadas/previa`); por isso não há passo de confirmação. A carta pequena da Mão não mostra o nome: ele abre a linha quando a carta é escolhida ("VARIEDADE · …").
- **Guia:** o botão "?" da Mão abre "Como jogar", com as regras em 5 linhas. Na primeira vez no aparelho, um passeio de 3 passos abre sozinho (cookie comum `wx_tutorial_jogo`); dá para pular e rever. Fora do Foco e sem carta escolhida, a linha da Mão sugere o próximo passo (responder uma carta, treinar para cumprir, jogar, comprar ou treinar para ganhar Energia) e a contagem vira um selo. A Mesa vazia diz para que serve, e o selo FADIGA abre a explicação dela.
- **Carta primeiro:** fora do Foco, escolher uma Provocação faz um anel pulsar sob os colegas que podem recebê-la agora, e os demais ficam apagados. Tocar num deles abre o Foco com a carta já escolhida. Um toque no chão ou de novo na carta desfaz a escolha.
- **Mesa:** dentro da Mão, abaixo das cartas, uma fileira de mini-cartas com as Jogadas de quem vê no grupo: ícone com um anel do prazo que resta, o outro nome e uma linha que diz o que fazer agora ("Responda até qui, 20h" ou "Falta: treino que não seja Ciclismo · até qui") ou, nas demais, a situação. As que pedem resposta vêm primeiro e pulsam; as encerradas, no fim e apagadas. O rótulo "Na mesa" fica à esquerda da fileira. No Foco, só as Jogadas com o alvo, com o rótulo "Entre vocês"; sem Jogadas, a Mesa some no Foco e, fora dele, mostra uma linha que diz para que ela serve.
- **Altura:** numa tela de 390×844, a praça e a Mão inteira cabem sem rolar, no início e no Foco. Por isso a Mão não tem um bloco de ajuda: a primeira linha mostra "Sua Mão 3/5", o botão "?" e o saldo de Energia, e um texto curto, de até 3 linhas, toma o lugar do título só quando há o que dizer (o nome e o efeito da carta escolhida, a prévia do arremesso, as regras do "VS", quem não recebe cartas ou o limite de envio). No Foco, com a carta pronta para jogar, o texto aparece inteiro, na largura toda, acima do botão "Arremessar" de largura total: é ali que estão o prêmio, o prazo e a devolução (ADR 0099). A carta escolhida sobe por cima dessa linha, sem altura reservada. Tocar numa abre uma janela com o objetivo, o prazo e, se for o caso, Aceitar, Recusar e Aceitar com uma Resposta.
- **Arremesso:** o painel desce e a Mão some sem mudar de altura; a câmera vai até quem joga, que gira para o alvo e faz `arremessar`. O envio corre junto, e o braço espera no quadro da soltura até o servidor responder. Deu certo: a carta voa girando, a câmera a acompanha, o alvo faz `receber`, a câmera treme, o nome da carta estoura sobre o alvo e o aparelho vibra. Deu errado: a carta cai, quem jogou faz `recusar` e a mensagem do erro aparece.
- **Rival:** a carta "VS" abre a Mão quando o colega pode ser escolhido. A câmera enquadra os dois, que dão um passo para o centro e se encaram; o "VS" bate na tela e os dois fazem `provocar`. Como a escolha toca no Foco, ela não se repete como encenação para quem escolheu; o Rival a vê na próxima visita (§3.3).
- **Próprio Foco:** tocar no próprio avatar abre o Foco nele, com a mesma câmera, giro, painel e formas de fechar. O painel não tem Rival nem aviso de cartas, e o link diz "Ver a minha página". No lugar da Mão (e da Mesa) fica a **Vitrine** (`VitrineFoco.tsx`): "Sua Vitrine 2/3", o link "Trocar avatar" (`/perfil/avatar`), as 3 vagas em ordem, os Enfeites liberados e todos os bloqueados, dos mais perto de liberar aos mais longe. Tocar num liberado o põe na próxima vaga; tocar de novo, ou na vaga, o tira. Cada toque salva na hora (os envios seguem em fila), e os Enfeites trocam no chão da praça. Se o envio falhar, a vitrine volta ao que era e o erro aparece. A ordem muda tirando e pondo de novo. Com a vitrine e os bloqueados, a página pode rolar.
- **Fechar:** "✕", Esc, o botão voltar ou um toque no chão. Tocar noutro avatar, inclusive o próprio, muda o Foco para ele.
- **Movimento reduzido:** a câmera e o giro vão direto ao fim, a carta não voa e o impacto vira um quadro fixo de `receber`; o "VS" aparece sem animação. O arrasto continua valendo, porque é entrada, não enfeite.

## 4. Avatar

- Cada usuário tem um único avatar, igual em todos os grupos.
- Quem não importou uma folha usa a folha padrão do bundle, `avatar-base-masculino.png`, em 8 direções (`decisoes/0039-avatar-em-8-direcoes.md`, Andamento). As 6 folhas de lado e a do `jpgma` saíram do bundle.
- A pessoa pode **importar a própria folha de sprites**, num formato documentado publicamente (§4.3).
- Fora da cena, o componente `Avatar` mostra a célula `retrato` da folha no lugar das iniciais. Isso vale para todos, inclusive para quem está no modo App.
- O avatar é só visual: nenhuma folha dá vantagem no Jogo.

### 4.1. Formato

> **Em revisão:** folha vista de cima, em 8 direções, proposta em `decisoes/0039-avatar-em-8-direcoes.md` (Q034). A cena usa a folha em 8 direções (`avatar-formato.md` §6), e a importação aceita só esse formato. Todas as animações do Jogo têm linhas próprias na folha, com os tempos da tabela de lá. O resumo abaixo e a tabela de §4.2 descrevem o formato de lado antigo, que não é mais aceito.

Resumo de `avatar-formato.md`:

- PNG RGBA de 8 bits, exatamente **256×384 px**: 8 colunas × 12 linhas de células de **32×32**.
- Uma linha por animação, sempre virada para a direita. Pés ancorados em (16, 31).
- As linhas, a quantidade de quadros e os tempos são fixos, o que deixa a reprodução determinística.
- Só `retrato`, `parado` e `andar` são obrigatórias. Uma linha vazia cai para `parado`.

### 4.2. Animações

A arte padrão é o personagem do template CC0 *2D Platformer Character Template*, em quadros de 16×16 ampliados 2×, com pele, cabelo, roupa e acessórios trocáveis. As linhas novas são montadas com peças dos quadros do template. Detalhes em `avatar-kit.md` §3.1.

| Linha | Quadros | Repetição | Uso | Base no template |
|---|---:|---|---|---|
| `retrato` | 1 | estático | `Avatar` fora da cena | cabeça do JumpTurn1 (de frente), ampliada 3× |
| `parado` | 4 | sim, 200 ms | pose padrão, respirando | Idle1, com a parte de cima descendo 1 px |
| `andar` | 8 | sim, 100 ms | ir ao centro e voltar | Walk1–8 |
| `treinando` | 6 | sim, 90 ms | atividade aguardando verificação | Jog 1, 2, 4, 5, 6 e 8 |
| `comemorando` | 6 | sim, 120 ms | meta cumprida, Jogada e missão concluídas, rival vencido | Jump1–5, como pulo no lugar |
| `alongar` | 4 | uma vez | variação de `parado` | Idle1 com o braço do WallSlide |
| `olhar` | 4 | uma vez | variação de `parado` | Idle1 com o olho para a frente e para trás |
| `arremessar` | 5 | uma vez; a carta sai no terceiro quadro | jogar uma carta, DESAFIO DUPLO | Crouch 1–2 (preparo), Dash 1–2 (seguimento), Idle1 |
| `receber` | 4 | uma vez | pegar a carta | Idle1 com os braços do Jump2 |
| `aceitar` | 4 | uma vez | aceitar a carta (soco no ar) | Crouch1, Idle1 com o braço do WallSlide |
| `recusar` | 3 | uma vez | recusar a carta (dar de ombros) | Idle1 com os braços erguidos 1 px |
| `provocar` | 4 | uma vez | encontro dos rivais | Idle1 com o braço esticado do Dash |

- São 53 quadros por folha. Com paleta pequena, um PNG fica entre 5 e 15 KB.
- Não precisam de animação própria: virar (troca de direção instantânea), o voo e os carimbos da carta (CSS) e o brilho da missão (CSS).

### 4.3. Importação

- O editor em `/perfil/avatar` tem três botões: **Exportar folha** (baixa a folha atual, importada ou padrão), **Exportar guia** (uma camada com a grade, o nome de cada linha e a âncora, gerada no navegador) e **Importar folha**. Antes de salvar, ele mostra uma prévia das 8 direções na animação escolhida.
- O aplicativo só confere o tamanho (432×10800; ou as versões anteriores, 432×6192 sem as animações dos esportes e 432×4656 também sem as de dormir): o desenho é livre.
- O navegador envia como veio um PNG RGBA de 8 bits ou com paleta indexada, sem `acTL`. Qualquer outra imagem do tamanho certo é re-codificada num canvas como PNG RGBA.
- O servidor confere de novo: assinatura PNG, cabeçalho `IHDR` com 432×10800, 432×6192 ou 432×4656, RGBA de 8 bits ou paleta indexada, sem `acTL` (APNG), nada depois do `IEND` e no máximo 1000 KB. O arquivo é recusado se algo falhar.
- O arquivo fica no disco, em `/dados/avatares/`, com nome aleatório, no mesmo padrão das evidências (`arquitetura.md` §11). Nada de nomes vindos do cliente.
- Só membros de um grupo em comum podem baixar a folha. A resposta usa `Content-Type: image/png` e `X-Content-Type-Options: nosniff`.
- A pessoa pode voltar ao avatar padrão a qualquer momento.
- O `Proprietario` e os `Administrador` de um grupo podem redefinir para o padrão o avatar de um membro desse grupo, como medida contra imagens impróprias.
- Ao trocar ou redefinir, o arquivo antigo é apagado. Uma limpeza diária apaga os arquivos sem dono há mais de 1 hora.

### 4.4. Arte do bundle

Todo o bundle é CC0, com o arquivo `LICENSE` junto dos sprites. Nada é carregado de servidores externos.

| Peça | Tamanho | Quantidade |
|---|---|---:|
| Folha padrão de avatar (base masculino, em 8 direções; `avatar-formato.md` §6) | 432×10800, indexada | 1 |
| Praça (vista em ¾, quadra urbana; ver §1.3), com céu transparente | 180×200 (mestre 1×, mostrado em 2×, ou seja, 360×400) | 1 |
| Objetos soltos da praça (barra de calistenia, caixotes, floreiras) e porta aberta | folha `praca-objetos.png`, recortes de tamanhos variados | 6 |
| Moldura de carta (mesma forma, acento coral ou violeta; ver §1.3) | 24×32 | 2 (Provocação, Resposta) |
| Ícone de carta | 32×32 | 9 |
| Faíscas da Fusão (folha `fusao.png`, `pixel-art/fusao/build.py`; §6.5) | 32×32 por quadro, mostrado em 2× | 6 quadros |
| Enfeite (atlas `enfeites.png`: 4 quadros por linha, objeto apoiado na base da célula; o quadro 1 é o ícone) | 40×40 por quadro, mostrado em 2× | 29 linhas de Enfeite (§9.1); o atlas tem 32 linhas, com as de apoio (extras e derivados) |

## 5. Energia

Energia (EN) é a moeda do Jogo. É única por usuário, somando todos os grupos. Ela só serve para comprar cartas.

### 5.1. Como se ganha

| Evento | EN |
|---|---:|
| Dia com atividade verificada, em cada grupo (antes de 9/11/2026: cada atividade verificada) | 10 |
| Semana com a meta cumprida (uma vez por pessoa por semana) | 20 |
| Sequência de 4 semanas | 25 |
| Sequência de 8 semanas | 50 |
| Sequência de 12 semanas | 100 |
| 7, 14 e 30 dias seguidos verificados (`decisoes/0104-incentivos-dos-dias-seguidos.md`) | 15, 30 e 60 |
| Desafio concluído | 75 |
| Missão semanal concluída (§7, G5, ainda não implementada) | 5 a 15 |
| Rival da semana vencido (§8), em cada grupo | 15 |
| Despertador: colega cutucado (§3.5) que volta com uma atividade verificada, registrada depois da cutucada e iniciada até 24 horas depois dela | 5 por atividade que o acordou |
| Jogada concluída, para quem recebeu (§6.4) | 1 × o preço da carta (2 × com APOSTA) |
| Jogada concluída, para quem enviou (§6.4) | 1 × o preço da carta |
| Fusão concluída, para quem recebeu (§6.5) | a soma dos dois preços + 20% (com APOSTA, 2 × a soma + 20% da soma) |
| Fusão concluída, para quem enviou (§6.5) | 1 × a soma dos dois preços, sem o bônus |
| Jogada `Falhou` ou `Expirada`, para quem enviou (§6.4) | metade do preço, arredondada para baixo (Fusão: metade da soma) |
| Jogada `Recusada`, para quem enviou (§6.4, decisão 0089) | o preço inteiro (Fusão: a soma) |

- As sequências seguem a mesma regra das conquistas: a melhor sequência num único desafio, sem somar desafios. Cada marco paga **uma vez por pessoa**, então as sequências rendem no máximo 175 EN no total.
- **Dias seguidos** (`0104`): a melhor sequência da história, em todos os grupos, só com dias de treino `Verificada`, ligados pelos Descansos (§6.7). Cada marco paga uma vez por pessoa: no máximo 105 EN.
- **Desafio concluído:** um desafio `Encerrado` com todas as semanas que contavam para a pessoa cumpridas. Paga uma vez por desafio.
- **Desafio cancelado** (`decisoes/0088-desafio-cancelado-mantem-energia.md`): um desafio cancelado depois de começar conta até o dia do cancelamento, no fuso do grupo.
  - As semanas cumpridas até esse dia, com atividades verificadas, mantêm a Energia da meta semanal. A semana atual também vale, se já foi cumprida. As sequências contam essas semanas.
  - Atividades depois do cancelamento não contam para esse desafio.
  - Um desafio cancelado nunca paga o desafio concluído. Um desafio cancelado antes de começar não rende nada.
  - Para não pagar os mesmos dias duas vezes, uma semana de desafio cancelado só paga se não se sobrepõe a uma semana já paga. Duas semanas se sobrepõem quando começam com menos de 7 dias de diferença.
- **Vários grupos:** a base de 10 EN vale para cada dia com atividade verificada em cada grupo. Dividir um treino em várias atividades no mesmo dia não rende mais base (`decisoes/0040-meta-diaria.md`). A meta semanal paga uma vez por pessoa por semana, no primeiro grupo em que for cumprida. Os bônus de §5.2 também contam por pessoa. Assim, estar em mais grupos não multiplica a Energia. A exceção é o Rival da semana, que paga em cada grupo (§8).

**Alvo do balanceamento:** quem cumpre a meta com regularidade ganha cerca de 90 a 110 EN por semana, o suficiente para 2 ou 3 cartas. É essa escassez que faz cada gasto importar. Uma Fusão cumprida vale de 78 a 102 EN, quase uma semana de renda: é a jogada grande do Jogo, e por isso é tudo ou nada (§6.5).

### 5.2. Bônus por atividade

| Qualificador | EN |
|---|---:|
| Começou antes das 06:00 | 5 |
| Começou entre 06:00 e 08:00 | 3 |
| Fim de semana | 3 |
| Primeira atividade da semana | 3 |
| Primeira atividade num dia da semana ainda sem treino | 3 |
| Primeiro tipo de atividade novo na semana, a partir do 2º tipo | 5 |
| Treino ao vivo, com "Começar treino" e "Terminar treino" (`0078`) | 3 |
| Parceria: treino ao vivo junto com um colega do grupo, verificado, por 15 min ou mais (`0078`) | 3 |

- Máximo de **10 EN de bônus por atividade**.
- A distância do Percurso nunca rende Energia (`0084`). "Treinaram juntos", quando os dois percursos andam lado a lado, só aparece no mapa: a Parceria continua pela sobreposição de tempo, com ou sem percurso.
- Horários e semanas no fuso do grupo da atividade. Toda semana vai de segunda a domingo, como no desafio.
- Os qualificadores de "primeira" (da semana, num dia novo, tipo novo) consideram as atividades da pessoa em **todos os grupos**.
- O tipo da primeira atividade da semana só é registrado: o bônus de tipo novo vale para o 2º tipo em diante.
- O bônus de madrugada (antes das 06:00 ou entre 06:00 e 08:00) conta no máximo uma vez por pessoa por dia. O bônus de fim de semana também, de forma independente (`decisoes/0034-ordem-dos-bonus-de-energia.md`).
- Várias atividades no mesmo dia rendem o bônus de dia novo só uma vez.

### 5.3. Cálculo na leitura

Não existe carteira nem livro-razão. O saldo é calculado a cada consulta, como as conquistas (`decisoes/0018-perfil-e-pagina-do-membro.md`):

```text
saldo = Energia ganha (calculada) − soma de cartas.preco − soma de descansos.preco
```

Regras que garantem um saldo estável:

- Só atividades `Verificada` geram Energia. `Verificada` é final, então um crédito nunca desaparece.
- Os qualificadores ("primeira da semana", "dia novo", "tipo novo") e os bônus de horário são calculados sobre as atividades **não rejeitadas**, em **ordem de registro** (`created_at`, `id`), e não de `started_at`: assim uma atividade registrada com data passada nunca toma o bônus de outra já verificada (`decisoes/0034-ordem-dos-bonus-de-energia.md`). Uma atividade pendente já ocupa sua posição. Se ela for rejeitada, a seguinte pode ganhar o bônus, mas nenhum crédito é perdido.
- Uma Jogada só rende Energia quando fica `Concluida`, e isso depende de uma atividade `Verificada`. Esse crédito também nunca desaparece.
- Por isso a Energia ganha **só cresce**, e o saldo nunca fica negativo se cada compra verificar `saldo >= preço`.
- Exceção (`0104`): se um treino pendente é rejeitado, um Descanso pode passar a cobrir outro dia, e uma sequência de dias seguidos já paga pode encolher. É raro: a rejeição chega em até 24 horas, e o Descanso cobre um dia de cada vez.
- Exceção (decisão 0068): quando um administrador corrige a duração de uma atividade e o dia deixa de alcançar a meta, a Energia que dependia dele sai, e o saldo pode ficar negativo até a pessoa ganhar mais.
- Usar uma carta não muda o saldo: o custo entrou na compra. Uma Provocação perdida numa Jogada `Falhou` ou expirada (§6.2) não volta inteira: quem enviou recebe só metade do preço de volta. Numa Jogada recusada, recebe o preço inteiro (§6.4, `decisoes/0087-meia-devolucao-da-carta.md`, `decisoes/0089-fadiga-visivel-e-recusa-com-peso.md`).
- Atividades de grupos que a pessoa deixou continuam valendo, como as conquistas.
- A FADIGA (§5.4) só reduz dias verificados **depois** do gatilho, então também não tira Energia já ganha.

A regra fica numa função pura (`CalculoEnergia`), que recebe as atividades de todos os grupos da pessoa, com testes unitários. Um dos testes simula uma semana típica: as fontes da G2 rendem 73 EN, e Missões, Rival e Jogadas completam o alvo de §5.1. Outro confere que o mesmo treino registrado em dois grupos não dobra os bônus nem a meta.

### 5.4. FADIGA

Recusar uma carta precisa ter uma consequência, sem tirar Energia já ganha e sem dificultar o treino (`decisoes/0059-fadiga.md`).

- **Quando aparece:** para quem **recebeu** uma Provocação, quando a Jogada fica `Recusada`, `Expirada` ou `Falhou`. Vale para a recusa, para a carta que expira sem resposta, para a carta aceita sem treino no prazo e para a carta cujo próximo treino não cumpriu o objetivo (§6.4, `decisoes/0075-proximo-treino-e-antes-das-8.md`). Quem enviou nunca recebe FADIGA.
- **Efeito** (`decisoes/0095-fadiga-sem-energia.md`): os próximos **dias com atividade verificada**, em cada grupo, não rendem nada do treino: nem a base de 10 EN, nem os bônus das atividades desse dia nesse grupo. Os bônus continuam ocupando a posição deles, então nenhuma outra atividade os toma. Cada dia gasta uma carga, qualquer que seja a Energia dele. Sem cargas, a FADIGA some.
- **Cargas** (`decisoes/0089-fadiga-visivel-e-recusa-com-peso.md`): a recusa e a expiração sem resposta dão 3; a carta aceita e não cumprida dá 2.
- **Acúmulo:** só a recusa com FADIGA ativa soma 1 carga, até 5. Falha ou expiração com FADIGA ativa não muda nada. Não expira com o tempo: só treinos verificados a removem.
- **Redenção:** cumprir uma Provocação recebida tira 1 carga na hora.
- **Sem gás para provocar:** com FADIGA, a pessoa não joga Provocação nem Fusão (`FADIGA_ATIVA`). Respostas e Loja continuam liberadas.
- **O grupo vê:** na praça, a bateria fraca e as cargas ao lado do nome, o avatar sem cor e mais lento e uma gota de suor; no Foco, "Sem gás · N treinos pra recarregar" e o motivo, com a carta e quem a mandou quando a Jogada é do grupo. A bateria pisca quando recarrega, e um ⚡ aparece quando zera.
- Antes de `Fadiga.InicioRegras2` (24/11/2026), vale a regra antiga: 3 cargas para tudo, sem acúmulo e sem redenção.
- Um dia verificado antes de `Fadiga.InicioRegras3` (05/12/2026) continua com a regra antiga: perde só metade da base (5 EN) e fica com os bônus.
- **Não muda:** meta semanal, sequências, desafios, recompensas de Jogada, Rival, progresso oficial, classificação e estatísticas. A Energia já ganha também não diminui.
- **Cálculo na leitura**, como o resto da Energia, numa função pura (`Fadiga`): os gatilhos (`respondida_em` da recusa, `expira_em` da expiração, e o registro do próximo treino ou o fim do dia dele quando a Jogada `Falhou`) e os dias verificados, cada um no `verified_at` da primeira atividade verificada dele, seguem em ordem de tempo. Um dia só tem FADIGA se foi verificado depois do gatilho, então nenhuma leitura anterior pagou a base ou os bônus a ele. Não há coluna nova, e repetir requisições não aplica a FADIGA duas vezes.
- Um dia verificado e depois anulado gasta a carga dele, sem render. Assim, a carga não passa para outro dia já pago.
- Recusas e expirações de antes de `Fadiga.Inicio` (13/11/2026) não contam.
- **Na interface:** um selo `FADIGA` com uma bateria fraca e os treinos restantes, ao lado do saldo. O botão de recusar mostra a consequência e não pede confirmação (`decisoes/0076-chegada-da-carta-e-treino-antes-do-aceite.md`). A carta recebida mostra os dois resultados: "Cumprir: +N EN" e "Recusar ou falhar: FADIGA — 3 treinos sem EN". Quando a FADIGA muda, a tela do Jogo mostra um aviso ("⚡ Recarregando · FADIGA: 2 treinos restantes", "⚡ Recarregado! Seus treinos voltaram a render EN normalmente."). O último valor visto fica num cookie comum (`wx_fadiga`).

## 6. Loja e cartas

### 6.1. Catálogo

O catálogo fica no código, sem tabela. Cada carta tem nome, tipo, preço e efeito. A tabela abaixo dá a regra exata; na interface, o efeito é uma frase curta e casual (`CatalogoCartas.cs`), por exemplo "Um treino de outro tipo: não vale repetir o do último treino."

| Carta | Tipo | Preço | Efeito |
|---|---|---:|---|
| +10 MIN | `Provocacao` | 30 | Somar num mesmo dia pelo menos o mínimo do tipo do treino + 10 minutos (`decisoes/0097-cartas-de-duracao-e-minimo-por-tipo.md`). |
| +20 MIN | `Provocacao` | 45 | Somar num mesmo dia pelo menos o mínimo do tipo do treino + 20 minutos. |
| VARIEDADE | `Provocacao` | 35 | Uma atividade de tipo diferente do treino de referência do destinatário neste grupo, no momento do envio: o mais recente entre os já verificados e os que quem joga aprovou com "Dar moral" (`decisoes/0071-referencia-da-variedade.md`). |
| FIM DE SEMANA | `Provocacao` | 35 | Uma atividade que comece no sábado ou no domingo. |
| ANTES DAS 8 | `Provocacao` | 40 | Uma atividade que termine até as 08:00 do dia em que começou (`decisoes/0075-proximo-treino-e-antes-das-8.md`). |
| DEPOIS DAS 18 | `Provocacao` | 40 | Uma atividade que comece a partir das 18:00 e termine até as 24:00 do dia em que começou (`decisoes/0102-depois-das-18-e-notivago.md`). |
| VOCÊ VAI DE… | `Provocacao` | 50 | Uma atividade do tipo que quem joga escolhe, entre todos menos `Outro` e `Esporte` (`decisoes/0093-voce-vai-de-e-contraproposta.md`). |
| DESAFIO DUPLO | `Resposta` | 40 | Aceita a Provocação e devolve o mesmo objetivo para o remetente, como uma Jogada nova. |
| APOSTA | `Resposta` | 25 | Aceita a Provocação. Se a Jogada for concluída, a recompensa do destinatário dobra. Se não for, a carta está perdida. |
| PRAZO EXTRA | `Resposta` | 20 | Aceita a Provocação com 24 horas a mais de prazo. |
| MUDANÇA DE PLANOS | `Resposta` | 25 | Aceita a Provocação trocando o objetivo por um equivalente da mesma faixa de preço, à escolha de quem aceita. |
| CONTRAPROPOSTA | `Resposta` | 20 | Aceita a VOCÊ VAI DE…, sozinha ou numa Fusão, trocando o tipo escolhido por outro da mesma lista. Contra outra carta, não vale (`CARTA_INVALIDA`). |

- **Trocas da MUDANÇA DE PLANOS:** `+10 MIN ↔ VARIEDADE ↔ FIM DE SEMANA` e `+20 MIN ↔ ANTES DAS 8 ↔ DEPOIS DAS 18`. A duração-alvo e o tipo a evitar do objetivo novo são fixados no aceite; na VARIEDADE, vale o último treino de quem responde que não esteja rejeitado nem anulado. Trocar para +10 MIN ou +20 MIN exige um desafio ativo. O prazo passa a ser o maior entre o atual e o da carta nova, contado do envio (`decisoes/0036-respostas.md`).
- **VOCÊ VAI DE…** (`decisoes/0093-voce-vai-de-e-contraproposta.md`): o tipo é escolhido no arremesso, numa janela com a grade de tipos, e fica em `jogadas.tipo_atividade`. Janela: qualquer treino. Prazo: 48 horas. Não entra nas trocas da MUDANÇA DE PLANOS. Quem não pode fazer o tipo escolhido tem a CONTRAPROPOSTA ou a recusa, com FADIGA.
- **DESAFIO DUPLO na VOCÊ VAI DE…:** quem devolve escolhe o tipo da Jogada que volta para quem enviou; a Jogada original mantém o dela.
- **DESAFIO DUPLO:** a Jogada devolvida usa a Provocação original, que a Jogada original já gastou (§6.2). A duração-alvo é copiada, o tipo a evitar da VARIEDADE é o do treino de referência de quem vai cumprir (aqui, conta o "Dar moral" de quem devolve) e o prazo começa no aceite. A devolução não confere os limites de §6.3, mas exige que quem enviou esteja no modo Jogo.
- Os objetivos usam as regras e o fuso do grupo da Jogada. Sem desafio ativo, as cartas +10 MIN e +20 MIN não podem ser jogadas nesse grupo. A duração-alvo e o tipo a evitar da VARIEDADE são fixados no envio. O treino de referência da VARIEDADE é o que começou por último entre os `Verificada` do destinatário e os que quem joga aprovou com `Kudos` e não estão `Rejeitada` nem `Anulada`; sem nenhum, qualquer tipo vale. Em +10 MIN e +20 MIN, somam-se as atividades do dia do próximo treino dentro do prazo da Jogada e da janela da carta (§6.4).
- **Só o próximo treino vale** (`decisoes/0075-proximo-treino-e-antes-das-8.md`): o objetivo precisa ser cumprido no primeiro treino depois do aceite que esteja dentro da janela da carta (`decisoes/0086-janela-da-carta-e-responder-depois.md`), e não em qualquer treino no prazo. Treino fora da janela não conta nem faz a Jogada falhar. Um treino feito depois que a carta chegou e antes do aceite também vale, se cumpre, e nunca faz falhar (`decisoes/0076-chegada-da-carta-e-treino-antes-do-aceite.md`). O mesmo vale para o treino ao vivo que já estava em andamento quando a carta chegou (`decisoes/0096-treino-ao-vivo-quando-a-carta-chega.md`).
- Cumprir a Provocação também conta para a meta oficial, como qualquer atividade. Não existe tipo especial de atividade.
- Não cumprir ou recusar não muda nada no progresso oficial.

### 6.2. Compra e Mão

- A **Mão** é por pessoa, com no máximo **5 cartas**, e vale em qualquer grupo. O limite conta as cartas não gastas. Uma Provocação jogada sai da Mão na hora e libera a vaga (`decisoes/0074-carta-jogada-nao-volta.md`).
- A compra roda numa transação que bloqueia a linha do usuário, recalcula o saldo e só grava se `saldo >= preço` e a Mão tiver espaço.
- A linha de `cartas` guarda o preço pago. Mudar o catálogo depois não altera cartas já compradas.
- **Quando uma carta é gasta**, calculado a partir das Jogadas, sem coluna de data de uso:
  - uma Provocação é gasta ao ser jogada, seja qual for o resultado: `Concluida`, `Recusada` ou `Expirada`, a carta não volta para a Mão (`decisoes/0074-carta-jogada-nao-volta.md`). Numa Fusão (§6.5), as duas Provocações são gastas juntas;
  - exceção de transição: a Provocação de uma Jogada recusada ou expirada antes de `EstadoJogo.InicioCartaPermanente` (19/11/2026, 10:00) já tinha voltado para a Mão e continua lá. As Jogadas que estavam abertas nesse instante seguem a regra nova;
  - uma Resposta é gasta quando é usada, aconteça o que acontecer com a Jogada.
- Não há pacotes aleatórios, troca de cartas nem devolução.

### 6.3. Jogar uma carta

- Uma Provocação é jogada da Mão para outro membro do mesmo grupo que esteja no modo Jogo.
- O destinatário recebe uma `Notificacao` no aplicativo (`decisoes/0020-notificacoes-no-aplicativo.md`). Na próxima abertura do aplicativo, em qualquer tela e em qualquer modo, vem a **Chegada** (`decisoes/0076-chegada-da-carta-e-treino-antes-do-aceite.md`):
  - o portão (`PortaoChegada`, no `AppLayout`) leva a pessoa à praça do grupo da carta (`/grupos/{id}/inicio?chegada={jogadaId}`), sem abas, menu nem troca de grupo;
  - a câmera do Foco (§3.5) mostra o arremesso do outro lado: vai até quem jogou, que gira e arremessa (`arremessar`); a carta voa até quem vê, com a câmera atrás; quem vê faz `receber` (ou `acordar`, se dorme), com o tremor, o nome da carta e uma vibração curta. Quem jogou e não está mais no grupo joga pela porta;
  - tocar na praça pula direto para a resposta; com movimento reduzido, tudo aparece no fim;
  - a carta cresce até virar o painel da resposta (`carta-cresce`), sem botão de fechar. Respondida, a cena faz `aceitar` (a carta dobra) ou `recusar` (a carta sai), e o painel oferece "Registrar treino" e "Depois", ou "Entendi" na recusa;
  - com mais de uma carta (`decisoes/0100-uma-carta-aberta-por-colega.md`), uma depois da outra, da mais antiga: o painel da resposta mostra "+N na fila", e depois da resposta o painel diz "Faltam mais N cartas pra responder." com um botão só, "Próxima carta". "Registrar treino" e "Depois" aparecem só na última; no fim, a pessoa volta para onde estava, ou para o formulário de treino;
  - respondida a carta, a tela sobe até a praça para a animação do aceite ou da recusa e depois desce até o resultado, com os botões à vista;
  - voltar ao aplicativo com o formulário de treino aberto não tira a pessoa dele. O servidor recusa o registro com `CARTA_SEM_RESPOSTA` enquanto houver carta sem resposta, em qualquer grupo (exceto o treino ao vivo, ver abaixo), e o formulário mostra "Responder a carta";
  - "Responder depois do treino": antes da resposta, o painel tem este botão, com a nota "Dá pra começar um treino ao vivo agora: ele não faz a carta falhar. O prazo não muda.". Tocar nele suspende a Chegada de todas as cartas pendentes por até 6 horas (cookie `wx_chegada_adiada`). Uma carta nova traz a Chegada de volta. Enquanto ela está suspensa, o servidor aceita iniciar um treino ao vivo (`POST /api/grupos/{id}/atividades/em-andamento`), mas continua recusando o registro comum com `CARTA_SEM_RESPOSTA`. Quando o treino ao vivo termina, ou a pessoa vai responder, a Chegada volta. Um treino ao vivo começado antes do aceite conta se cumpre a carta e nunca a faz falhar (§6.4). O prazo não muda.
  - Treino ao vivo já em andamento quando a carta chega (`decisoes/0096-treino-ao-vivo-quando-a-carta-chega.md`): o painel avisa "Seu treino ao vivo de {tipo} já vale pra essa carta: se ele cumprir, ela é sua.", e a nota do "Responder depois do treino" vira "O treino que você já começou não faz a carta falhar. O prazo não muda.". Aceita a carta, o painel diz "Seu treino ao vivo de {tipo} vale pra carta de {nome}. Termine cumprindo o objetivo e ela é sua." e tem só o botão "Continuar treino".
  - sem a lista de cartas (`GET /api/jogadas/pendentes`), por erro ou falta de rede, nada bloqueia.
- O remetente recebe uma `Notificacao` quando a carta é aceita, recusada ou concluída. A conclusão também avisa o destinatário. Ela é gravada pelo contrato `Features/Jogo/Contracts/JogadasConcluidas.cs`, chamado em todo lugar que deixa uma atividade `Verificada`, na mesma transação. A expiração e a falha geram `CartaNaoCumprida` para o remetente, só na lista, com a devolução de metade do preço. Esse aviso só é criado até 7 dias depois do prazo, a partir de 22/11/2026, e só quando a devolução é maior que 0. A recusa gera `CartaRecusada`, com o texto "{nome} recusou a sua carta · +N EN de volta".
- Diante de uma Provocação, o destinatário pode:
  - **Aceitar**, de graça;
  - **Aceitar com uma Resposta** da própria Mão (DESAFIO DUPLO, APOSTA, PRAZO EXTRA, MUDANÇA DE PLANOS ou CONTRAPROPOSTA), no máximo uma por Jogada. No painel da resposta, as Respostas da Mão aparecem como cartas, sob "Suas Respostas", acima de "Aceitar" e "Recusar". A que serve contra esta carta ganha o selo "Serve aqui!"; as que não servem ficam apagadas, com o motivo. Sem Respostas: "Sem Respostas na mão · elas ficam na Loja pra próxima" (`decisoes/0093-voce-vai-de-e-contraproposta.md`);
  - **Recusar**, de graça, mas com FADIGA (§5.4). Deixar a carta expirar sem resposta tem o mesmo efeito. Recusar é um toque só: o custo fica no próprio botão ("Recusar · FADIGA: 3 treinos sem EN", "Recusar · FADIGA +1: N treinos sem EN" ou "Recusar · FADIGA já no máximo (5)"), na Chegada e na Mesa. Quem enviou recebe o preço inteiro de volta e ganha a Revanche (§6.4, decisão 0089), e o texto da Chegada diz "Recusando, quem enviou recebe tudo de volta (+N EN) e ganha uma revanche. E você fica sem jogar Provocações até recarregar." (em DESAFIO DUPLO: "Recusando, o desafio devolvido acaba.").
- Antes da resposta, a Chegada e a Mesa dizem se um treino já feito depois que a carta chegou cumpre o objetivo ("Seu treino já cumpre esta carta. Aceite e ganhe!").
- Responder grava `vista_em` e marca como lido o aviso `CartaRecebida` da carta.
- Uma Jogada criada por DESAFIO DUPLO não aceita outro DESAFIO DUPLO.
- **Revide** (`decisoes/0069-revide-limite-por-sentido.md`): quem recebeu uma Provocação pode jogar uma carta da própria Mão em quem a enviou, mesmo com a primeira Jogada aberta. Cada sentido tem uma vaga só, então a cadeia para no revide.

**Limites**, conferidos na mesma transação que bloqueia a linha do remetente:

| Regra | Limite |
|---|---:|
| Cartas na Mão | 5 |
| Jogada ativa de uma pessoa para outra (por sentido) | 1 |
| Jogada nova para a mesma pessoa | 1 a cada 24 horas |

- **Sem teto de Jogadas ativas** (`decisoes/0100-uma-carta-aberta-por-colega.md`): não há mais o limite de 2 enviadas e 2 recebidas. A vaga por sentido já dá uma carta aberta para cada colega e uma de cada colega: num grupo de 4, até 3 enviadas e 3 recebidas.

- **Revanche** (decisão 0089): se a última carta do remetente para essa pessoa foi recusada, ele pode mandar outra sem esperar as 24 horas, uma vez. A Mão avisa: "Revanche liberada: dá pra mandar outra agora!".
- **Com FADIGA**, ninguém joga Provocação nem Fusão (`FADIGA_ATIVA`, §5.4).
- **Jogada ativa**, para esses limites: `Enviada` ou `Aceita`. Uma Jogada `AguardandoVerificacao` libera a vaga, mesmo com a atividade em `EmRevisao`.
- Os limites só são conferidos ao enviar. Se uma atividade for rejeitada e a Jogada voltar a `Aceita`, a contagem pode passar do máximo por um tempo.
- Os limites ficam em constantes no código, fáceis de ajustar depois de observar o uso.

### 6.4. Ciclo de vida de uma Jogada

**Gravado:** remetente, destinatário, grupo, carta, a segunda carta de uma Fusão (`carta_fusao_id`, §6.5), `enviada_em`, `expira_em`, `resposta` (`Aceita` ou `Recusada`), `respondida_em`, carta de resposta usada, `origem_id` (a Jogada original, no DESAFIO DUPLO), o objetivo trocado pela MUDANÇA DE PLANOS (`codigo_objetivo`), o tipo-alvo da VARIEDADE (o tipo a evitar, fixado no envio), o tipo escolhido na VOCÊ VAI DE… (`tipo_atividade`, trocado pela CONTRAPROPOSTA), `vista_em` e `resultado_visto_em`.

**Calculado na leitura**, sem tarefa agendada:

| Situação | Condição |
|---|---|
| `Enviada` | Sem resposta e antes de `expira_em`. |
| `Recusada` | `resposta = Recusada`. |
| `Aceita` | Aceita e ainda sem atividade que conte. |
| `AguardandoVerificacao` | Aceita, com atividade que conta ainda não verificada. |
| `Concluida` | Aceita, com atividade que conta `Verificada`. |
| `Expirada` | Passou de `expira_em` sem resposta, ou aceita sem atividade que conte até lá. |
| `Falhou` | Aceita, e o próximo treino não cumpriu o objetivo (`decisoes/0075-proximo-treino-e-antes-das-8.md`). |

- **Janela:** os treinos do destinatário no grupo da Jogada, não `Rejeitada` nem `Anulada`, com `started_at` entre `enviada_em` e `expira_em`. A Jogada precisa ter sido aceita antes de `expira_em`.
- **Janela da carta** (`decisoes/0086-janela-da-carta-e-responder-depois.md`): só entra o treino que começa dentro da janela da carta. Em ANTES DAS 8, o treino começa antes das 08:00 (fuso do grupo) e precisa terminar até as 08:00 do mesmo dia; se não terminar, a Jogada falha. Em DEPOIS DAS 18 (`decisoes/0102-depois-das-18-e-notivago.md`), o treino começa a partir das 18:00 e precisa terminar até as 24:00 do mesmo dia; se atravessar a meia-noite, a Jogada falha. Em FIM DE SEMANA, o treino começa no sábado ou no domingo; por isso essa carta nunca falha, só vence ou expira. Em +10 MIN, +20 MIN, VARIEDADE e VOCÊ VAI DE…, todos os treinos estão na janela. Na Fusão, o treino precisa estar na janela das duas cartas. Treino fora da janela não conta nem faz a Jogada falhar. Exemplo: aceite na segunda às 17h. Academia na segunda às 19h: não conta. Terça, das 06h30 às 07h30: vale. Terça, das 07h30 às 08h30: falha.
- **Próximo treino** (a vez): o primeiro treino registrado (`created_at`) entre os que começam depois de `respondida_em` (o aceite) e dentro da janela da carta. Em +10 MIN e +20 MIN fora da Fusão, a vez é o dia desse treino, no fuso do grupo: os treinos desse dia somam.
- **Alvo por tipo** (`decisoes/0097-cartas-de-duracao-e-minimo-por-tipo.md`): em +10 MIN e +20 MIN, o alvo de um treino é o mínimo do tipo dele no desafio da Jogada (`jogadas.desafio_id`; o da meta por tipo ou, sem meta, a duração mínima do desafio) mais os minutos da carta. Cada treino do dia preenche `duracao_segundos / alvo do tipo`, e o dia cumpre quando as partes somam 1 (arredondadas a 9 casas, como na meta diária). Exemplo, com 60 min no geral e Yoga a 30 min, na +20 MIN: 50 min de Yoga cumprem, e 25 min de Yoga + 40 min de musculação também. A Jogada sem desafio gravado segue o alvo único de `duracao_alvo_segundos`.
- **Treino antes do aceite** (`decisoes/0076-chegada-da-carta-e-treino-antes-do-aceite.md`): um treino que começou entre `enviada_em` e `respondida_em` conta se cumpre o objetivo e nunca faz a Jogada falhar. Também o treino ao vivo que começou antes de `enviada_em` e terminou depois (`decisoes/0096-treino-ao-vivo-quando-a-carta-chega.md`). Nas cartas de duração, ele soma com o dia da vez, e um dia de antes do aceite também cumpre sozinho. Ele salva a Jogada mesmo depois de uma falha da vez.
- **Atividade que conta:** a vez ou um treino antes do aceite, quando cumpre o objetivo da carta.
- A vez que não cumpre faz a Jogada `Falhou` na hora, mesmo antes da verificação. Nas cartas de duração, o dia falha quando acaba sem a soma; se o prazo acaba antes, a Jogada fica `Expirada`. Um treino que depois é rejeitado, anulado ou apagado sai da conta, e a vez passa ao seguinte.
- Aceitar com um treino já verificado que cumpre conclui a Jogada na hora, e quem enviou recebe `JogadaConcluida`.
- As Jogadas enviadas antes de `ObjetivoCarta.InicioProximoTreino` (20/11/2026, 13:00, UTC−3) seguem a regra antiga: qualquer atividade não rejeitada com `started_at` entre `enviada_em` e `expira_em` que cumpra o objetivo conta, e a ANTES DAS 8 olha o início. A janela da carta (`decisoes/0086-janela-da-carta-e-responder-depois.md`) vale para as Jogadas que seguem a regra nova, inclusive as já enviadas: algumas `Falhou` podem virar `Aceita`, `Expirada` ou `Concluida`, e o início da FADIGA pode mudar.
- A verificação pode acontecer depois de `expira_em`: o que importa é o `started_at`.
- A mesma atividade pode concluir várias Jogadas e missões.
- **Prazo:** 48 horas a partir do envio. FIM DE SEMANA vale até o fim do próximo domingo (enviada num domingo, vale até o domingo seguinte). ANTES DAS 8 vale até as 08:00 do segundo dia depois do envio, para que sempre haja duas manhãs. DEPOIS DAS 18 vale até as 24:00 do segundo dia depois do envio, para que sempre haja duas noites inteiras. PRAZO EXTRA soma 24 horas, uma vez por Jogada. Tudo no fuso do grupo.
- **Recompensas** (§5.1): ao ficar `Concluida`, o destinatário ganha 1 × o preço da carta e o remetente recebe 1 × o preço de volta (`decisoes/0074-carta-jogada-nao-volta.md`). A regra vale também para as Jogadas concluídas antes da mudança, porque a Energia é calculada na leitura. Com APOSTA, a parte do destinatário dobra (2 × o preço), o que rende de 5 a 20 EN líquidos a mais, ou custa os 25 EN da carta. Na Jogada criada por DESAFIO DUPLO, as recompensas usam o preço da Provocação original.
- **Custo para quem enviou:** a Provocação é gasta ao ser jogada (§6.2). Se a Jogada fica `Concluida`, a recompensa de 1 × devolve o preço e a carta sai de graça. Se fica `Falhou` ou `Expirada`, quem enviou perde a carta e o preço dela (30 a 45 EN), menos a devolução de metade. Se fica `Recusada`, a devolução é o preço inteiro, e a carta sai de graça (ver **Devolução** abaixo). Se a atividade for rejeitada ou anulada depois da conclusão, a Jogada deixa de estar `Concluida` e a recompensa some; a carta não volta. Quem enviou recebe a notificação `CartaNaoCumprida` (só na lista), e a Mesa mostra o selo "+N EN de volta" e "A carta não volta para a Mão, mas metade do preço voltou pra você em EN.".
- **Devolução** (`decisoes/0087-meia-devolucao-da-carta.md`): quando a Jogada fica `Falhou` ou `Expirada`, quem enviou recebe metade do preço de volta, arredondada para baixo. Quando fica `Recusada`, recebe o preço inteiro desde `Fadiga.InicioRegras2` (24/11/2026, decisão 0089); antes, recebia metade. Na Fusão, recebe metade da soma. Exemplos: +10 MIN 30 → 15; +20 MIN 45 → 22; VARIEDADE 35 → 17; FIM DE SEMANA 35 → 17; ANTES DAS 8 40 → 20. APOSTA também devolve metade, sem caso especial. Uma Jogada devolvida por DESAFIO DUPLO não devolve nada, porque quem devolveu não comprou a Provocação. Em `Concluida`, nada muda: quem enviou recebe 1 × o preço. A carta continua sem voltar para a Mão. A devolução vale desde `EstadoJogo.InicioCartaPermanente` (19/11/2026, 10:00, UTC−3). Antes disso, a carta voltava para a Mão e não havia devolução.
- **Custo para quem recebeu:** uma Jogada `Recusada`, `Expirada` ou `Falhou` dá FADIGA a quem recebeu (§5.4).
- **`Falhou` para quem enviou:** como na expiração, a carta está perdida (§6.2), com a devolução de metade do preço e a notificação `CartaNaoCumprida`. A Mesa mostra o selo "Não cumprida".

### 6.5. Fusão

Duas Provocações diferentes jogadas juntas, numa Jogada só (`decisoes/0070-fusao-de-provocacoes.md`).

- **Pares:** quaisquer duas Provocações de códigos diferentes, menos VOCÊ VAI DE… com VARIEDADE, que se contradizem: 14 pares ao todo. Duas cartas iguais e cartas de Resposta não se fundem (`FUSAO_INVALIDA`).
- **Objetivo:** um mesmo treino cumpre os dois objetivos. Duas atividades, cada uma cumprindo um, não concluem a Fusão. O treino também precisa estar na janela das duas cartas (§6.4).
  - A duração de +10 MIN e +20 MIN, numa Fusão, é a dessa atividade: não se somam as atividades do dia. Ela precisa durar pelo menos o alvo do tipo dela (`decisoes/0097-cartas-de-duracao-e-minimo-por-tipo.md`).
  - +10 MIN com +20 MIN pede o mínimo do tipo do treino + 30 minutos.
  - A duração-alvo e o tipo a evitar são fixados no envio, como nas outras Jogadas (§6.1).
- **Tudo ou nada:** cumprir só um dos objetivos não rende nada. O próximo treino depois do aceite precisa cumprir os dois (§6.4). Recusar, deixar expirar ou não cumprir os dois dá FADIGA a quem recebeu (§5.4), e quem enviou perde as duas cartas (§6.2), com a devolução da soma (metade, ou tudo na recusa; §6.4).
- **Recompensa:** quem cumpre ganha a soma dos dois preços mais 20% da soma, arredondado para baixo. Quem enviou recebe a soma de volta, sem o bônus. VARIEDADE (35) + ANTES DAS 8 (40): 90 EN e 75 EN.
- **Prazo:** o maior entre os prazos das duas cartas (§6.4).
- **Limites:** a Fusão ocupa uma vaga de Jogada, como qualquer outra (§6.3). Não há limite próprio.
- **Respostas:**
  - PRAZO EXTRA soma 24 horas, como sempre.
  - APOSTA dobra a soma dos preços, não o bônus: 75 × 2 + 15 = 165 EN no exemplo.
  - DESAFIO DUPLO devolve a Fusão inteira, com as duas Provocações, que a Jogada original já gastou. Não há devolução de metade (§6.4).
  - MUDANÇA DE PLANOS não vale numa Fusão (`CARTA_INVALIDA`).
  - CONTRAPROPOSTA vale numa Fusão com a VOCÊ VAI DE…: troca só o tipo, e a outra carta fica.
- **Na Mão:** a Fusão é montada no Foco, na hora de jogar. Com uma Provocação escolhida, as outras que podem se fundir mostram o selo "Fundir". Tocar numa delas junta as duas; tocar numa das duas a tira do par. O texto mostra o prêmio e o objetivo combinado, e o botão vira "Jogar fusão". Fora do Foco, a escolha é de uma carta só.
- **Animação:** as duas cartas recuam, batem uma na outra com um clarão e faíscas em pixel art (`fusao.png`), tremem e ficam juntas, brilhando, com o selo "FUSÃO". No arremesso, as duas voam juntas, e as faíscas estouram em quem recebe, com "FUSÃO!". Com movimento reduzido, o par aparece já fundido, sem faíscas.
- **Na Mesa:** a mini-carta mostra os dois ícones. Os detalhes mostram os dois nomes, o selo "FUSÃO", o objetivo combinado e o aviso de tudo ou nada.

### 6.6. Cartas Globais e a Convocação

Uma carta `Global` vale para o grupo inteiro (`decisoes/0091-cartas-globais-todo-mundo.md`). São duas:

- **TODO MUNDO** (150 EN): "Essa semana todo mundo vai de [treino]!". Ainda não liberada: fica atrás da feature flag `TodoMundo`, desligada em produção (`decisoes/0092-feature-flags.md`).
- **IMITA EU!** (120 EN, `decisoes/0094-imita-eu.md`): o anfitrião tira uma foto fazendo uma pose, e a galera imita a pose numa foto logo depois de um treino, uma vez por dia de treino, de qualquer tipo (`decisoes/0098-imita-eu-pose-por-dia.md`). Detalhes abaixo, em "IMITA EU!".

- **Na Loja e na Mão:** como as outras cartas, ocupa uma vaga da Mão. Não entra em Fusão nem aceita Resposta. Fora do Foco, tocar nela abre "Convocar a galera": o tipo de treino (todos, menos `Outro` e `Esporte`), quantos colegas serão convidados, as recompensas e o botão "Convocar a galera". A carta é gasta ao criar a Convocação.
- **Convocar:** só no modo Jogo e sem FADIGA. Uma Convocação dentro do prazo por grupo. Os convidados são o anfitrião e os membros no modo Jogo naquele instante. O prazo é de 7 dias, contados da criação. Cada convidado recebe a notificação `Convocacao`.
- **Responder:** "Tô dentro!" ou "Dessa vez não · FADIGA", até o prazo, uma vez. Depois de aceitar, "Sair · FADIGA", enquanto não houver treino que conte. O convite não trava o app nem o registro de treino.
- **Cumprir:** um treino `Verificada` do tipo, no grupo, que começou dentro dos 7 dias. Vale o treino de antes do aceite, se a pessoa aceitar no prazo. A verificação pode vir depois do prazo.
- **FADIGA**, como numa Provocação recebida (§5.4): recusar = recusa, deixar sem resposta = expiração, sair ou não cumprir = falha. Cumprir tira 1 carga. O anfitrião não ganha FADIGA na própria Convocação.
- **Energia:** quem cumpre ganha 30 EN, o anfitrião também. O preço volta para o anfitrião dividido entre os outros convidados (com 3 outros, 50 EN cada): quem cumpre, recusa ou sai do grupo devolve a parte inteira; quem deixa expirar, falha ou desiste devolve metade (25 EN), como na Devolução da Provocação. Tudo resolvido, volta também a sobra da divisão. Assim, escolher um treino que a galera não faz custa Energia ao anfitrião.
- **Na praça:** acima da Mão, o painel da Convocação ativa (ou da última com votação da melhor pose, até 3 dias depois que ela abre; sem votação, o painel sai no prazo, mesmo com treino em verificação): o treino, quem convocou, o tempo restante, "N de M concluíram", os rostos com ✓ e a parte de quem vê. "Detalhes" abre `/grupos/{id}/convocacoes/{convocacaoId}`, com a galera e as "Convocações anteriores". A seção "Convocações" da página do grupo, abaixo de "Todos os desafios", lista as 10 mais recentes. Ninguém é exposto por recusar: o resultado aparece como "Dessa vez não".

**IMITA EU!** As regras acima valem, com estas diferenças:

- **Convocar:** em vez do tipo de treino, "Faz a pose!": a câmera do app, só foto, na câmera frontal. A foto de referência fica no painel da praça e só o grupo a vê.
- **Cumprir:** todo dia com treino dentro dos 7 dias precisa da foto imitando a pose, com a câmera do app, até 30 minutos depois do fim ou do registro de um treino desse dia. Basta um treino do dia com a pose. Para quem convocou, a foto de referência já é a pose do dia da Convocação. A foto vai junto, em "Terminar treino" ou em "Já treinei"; sem ela, "Hora da pose! 📸" aparece logo depois. A câmera mostra a pose num canto. A foto também é evidência do treino. Mandar a foto conta como "Tô dentro!". Um dia de treino que acaba sem a pose faz o IMITA EU! falhar. Cumpre, no fim do prazo, quem tem pelo menos 1 dia de treino e, em todos, a pose aprovada num treino verificado; até lá, dá para sair com FADIGA.
- **"A pose vale?":** quem revisa o treino vota depois de reagir com 💪 ou 🤨; quem rejeitou o treino não vota. A pose é recusada com tantos "Não vale" quanto a rejeição do treino pede; é aprovada quando todos votam ou quando as 48 horas fecham (o silêncio aprova). A pose recusada pode ser refeita uma vez, no mesmo treino, em até 24 horas ("Refazer a pose"); depois da segunda recusa, só a pose de outro treino do mesmo dia salva o dia.
- **Álbum e melhor pose:** encerrada a Convocação, o "Álbum do IMITA EU!" junta a original e uma foto de quem cumpriu: a que a pessoa escolheu ("⭐ Essa vai pro álbum") ou a aprovada mais recente. Com 2 fotos ou mais, o grupo todo vota na melhor pose por 48 horas (não vale votar em si). Quem tem mais votos ganha +10 EN; no empate, todos os primeiros ganham.

### 6.7. Descanso

O Descanso (`decisoes/0104-incentivos-dos-dias-seguidos.md`) segura os dias seguidos num dia sem treino. Não é uma carta: não ocupa a Mão.

- **Obter:** só no modo Jogo. Na Loja, por 60 EN, ou de graça nos marcos de 7 e 30 dias seguidos verificados (uma vez por marco). A pessoa guarda no máximo 1: com um guardado, a Loja não vende outro, e o Descanso do marco espera a vaga abrir. O Descanso grátis é gravado quando a pessoa abre o Jogo (a Loja ou a Energia).
- **Usar:** é automático. Um Descanso cobre um dia sem treino quando a sequência até a véspera tem pelo menos 3 dias com treino, a semana (segunda a domingo) ainda não usou um, a pessoa já tinha o Descanso até o fim do dia seguinte e o dia seguinte tem treino (ou é hoje). Dá para comprar hoje e salvar ontem.
- Dois dias seguidos sem treino quebram a sequência, e o Descanso volta. O dia do Descanso liga a sequência no calendário, mas não soma.
- O uso é calculado na leitura, como a FADIGA: a tabela `descansos` só guarda a obtenção.

## 7. Missões semanais

- Toda semana (de segunda a domingo, no fuso do grupo), cada pessoa recebe de 2 a 3 missões, sorteadas de uma lista fixa no código. O sorteio é determinístico por usuário e semana, então não precisa ser gravado.
- O progresso vem das atividades verificadas, como tudo o mais.
- A mesma atividade pode contar para várias missões e Jogadas.
- Exemplos:
  - Treinar em 3 dias diferentes.
  - Registrar 2 tipos de atividade diferentes.
  - Cumprir a meta antes de sexta-feira.
  - Treinar num fim de semana.
- Missões não exigem mais do que uma participação saudável nem um desempenho físico específico.
- Não há missões diárias.

## 8. Rival da semana

Decidido em `decisoes/0038-rival-da-semana.md`.

- Cada pessoa no modo Jogo pode escolher um Rival por semana **em cada grupo**, entre os colegas também no modo Jogo. O Rival não precisa aceitar e não perde nada.
- A semana é a do desafio em destaque, que precisa estar `Ativo`, e as duas pessoas precisam participar dela.
- A escolha só vale **antes de alguém dos dois cumprir a meta**, contando as atividades pendentes. Depois de escolhido, o Rival não muda.
- Critério normalizado: vence quem cumprir a meta semanal primeiro, pelo momento em que o N-ésimo dia passou a contar, com N = dias por semana. Um dia conta no `verified_at` da atividade verificada que levou a soma do dia ao mínimo. Se só um cumprir, esse vence. Empate exato ou ninguém cumprindo até o domingo mais 2 dias de verificação: sem vencedor.
- Venceu e Perdeu são finais assim que aparecem, porque `Verificada` é final. Tudo é calculado na leitura, sem tarefa agendada.
- Prêmio: 15 EN e um selo, só para quem escolheu. Cada grupo paga à parte.
- O Rival recebe a `Notificacao` `RivalEscolhido`. Só as duas pessoas do par veem o par.
- Na praça, um marcador ⚔ ao lado do avatar mostra o par: cheio em quem você escolheu, contornado em quem escolheu você. O painel do Foco diz a relação por extenso. A escolha é a carta "VS" do Foco (§3.5). O resultado aparece na encenação e na notificação; não há painel próprio do Rival.
- Não há aposta de Energia.
- Na cena, os rivais fazem `provocar`, e o vencedor faz `comemorando` (§3.3).

## 9. Enfeites

Cada Conquista libera um **Enfeite**: um objeto que conta, só de olhar, o que a pessoa conquistou. Quem pedala muito ganha a bicicleta; quem treina cedo ganha o galo. Os Enfeites são calculados como as conquistas, sem tabela e sem compra.

### 9.1. Conquistas e Enfeites

As conquistas marcadas como **nova** ainda não existem em `ConquistasUsuario` e entram na G6. Todas contam só atividades `Verificada`, somando todos os grupos, com horários no fuso do grupo de cada atividade, como as atuais.

**Constância**, a conquista principal: o Enfeite evolui em vez de se repetir.

| Conquista | Condição | Enfeite |
|---|---|---|
| `Sequencia4` | Sequência de 4 semanas | Muda num vaso |
| `Sequencia8` | Sequência de 8 semanas | Planta com flor (substitui a muda) |
| `Sequencia12` | Sequência de 12 semanas | Árvore pequena em vaso (substitui a planta) |
| `Treinos10` | 10 dias com treino | Kettlebell de bronze |
| `Treinos50` | 50 dias com treino | Kettlebell de prata (substitui o de bronze) |
| `Treinos100` | 100 dias com treino | Kettlebell de ouro (substitui o de prata) |
| `DiasSeguidos7` | 7 dias seguidos verificados (`0104`; o Descanso liga) | Fogueirinha |
| `DiasSeguidos30` | 30 dias seguidos verificados | Fogueira com pedras (substitui a fogueirinha) |
| `DiasSeguidos100` | 100 dias seguidos verificados | Braseiro (substitui a fogueira) |
| `DesafioCompleto` (nova) | Um desafio `Encerrado` com todas as semanas que contavam cumpridas (a mesma regra do desafio concluído, §5.1) | Troféu no pedestal |

**Tipo de atividade**, uma por tipo, com **10 atividades** daquele tipo. `Outro` não tem conquista.

| Conquista | Tipo | Enfeite |
|---|---|---|
| `RatoDeAcademia` (nova) | `Musculacao` | Suporte de halteres |
| `Corredor` (nova) | `Corrida` | Bloco de largada com tênis |
| `Andarilho` (nova) | `Caminhada` | Cachorro sentado, de coleira |
| `Ciclista` (nova) | `Ciclismo` | Bicicleta |
| `Peixe` (nova) | `Natacao` | Piscininha com boia |
| `Craque` (ADR 0082) | `Futebol` | Cones de treino com bola |
| `Levantador` (ADR 0082) | `Volei` | Redinha de vôlei de praia com bola |
| `FaixaPreta` (ADR 0082) | `Luta` | Saco de pancada vermelho num pedestal |
| `Boleiro` (nova) | `Esporte` ("Outro esporte") | Golzinho com bola |
| `Zen` (nova) | `Yoga` | Tapete de ioga meio desenrolado |
| `PesoDoCorpo` (nova) | `Calistenia` | Paralelas (as barrinhas de chão) |

**Distância** (`decisoes/0084-percurso-gps-no-treino-ao-vivo.md`), uma por tipo com Percurso, somando a distância gravada nas atividades verificadas daquele tipo. Os alvos levam em conta o esforço de cada tipo. Quem não grava o percurso não as libera, mas também não perde nada: elas são só reconhecimento.

| Conquista | Condição | Enfeite |
|---|---|---|
| `Fundista` | 50 km de `Corrida` | Marco de quilômetro com bandeirinha |
| `Peregrino` | 50 km de `Caminhada` | Placa de trilha |
| `Estradeiro` | 200 km de `Ciclismo` | Bicicletário com cadeado |

**Hábito**, para jeitos diferentes de manter a rotina:

| Conquista | Condição | Enfeite |
|---|---|---|
| `Madrugador` | 10 atividades iniciadas antes das 07:00 (já existe) | Galo |
| `Noturno` (nova) | 10 atividades iniciadas a partir das 20:00 | Poste de luz da praça (apagado de dia, aceso no entardecer e à noite) |
| `Notivago` (nova, ADR 0102) | 10 atividades iniciadas a partir das 22:00 | Morcego voando, com a sombra no chão (bate as asas e sobe e desce 1 px) |
| `FimDeSemana` (nova) | 10 atividades no sábado ou no domingo | Caixa de som de festa |
| `Ecletico` (nova) | Atividades verificadas de 5 tipos diferentes, sem contar `Outro` | Bolsa de academia |

- São 26 conquistas e 26 desenhos de Enfeite. A planta e o kettlebell evoluem, então a cena mostra no máximo 22 objetos diferentes. Os 3 de distância são desenhados por código (`pixel-art/enfeites/desenhados.py`). Os nomes na vitrine são "Cones de treino", "Redinha de vôlei" e "Saco de pancada" (códigos `cones`, `rede`, `saco`).
- Todo Enfeite é um objeto que faz sentido no chão de uma praça (nada de medalha pendurada ou guia solta no ar), com o tamanho real: os maiores (árvore, poste, troféu no pedestal) têm a altura de um avatar. Cada um tem um ciclo parado de 4 quadros, fora de sincronia com os outros; com movimento reduzido, fica no quadro 1.
- Nenhuma conquista usa ritmo ou carga. Só as 3 de distância usam a distância do Percurso (`0084`), cada uma com um alvo do próprio tipo: 50 km caminhando valem o mesmo Enfeite que 50 km correndo. As demais usam só contagem de atividades, horário e semanas cumpridas. Uma pessoa que faz 20 caminhadas tem a mesma chance de um Enfeite que uma pessoa que faz 20 corridas.
- Os nomes e os limites (10 por tipo, 10 por hábito) ficam em constantes, como os demais marcos.
- `Madrugador` e `Noturno` cobrem as duas pontas do dia, para que treinar cedo não seja o único horário premiado (ver §12, item 3). `Notivago` (a partir das 22:00) é o par noturno da `Madrugador` e não substitui a `Noturno`: um treino às 22h30 conta para as duas.

### 9.2. Vitrine

- A pessoa tem uma **vitrine** com até **3 Enfeites**. A cena os põe no chão, na ordem da vitrine, até o limite do tamanho do grupo (§3.1).
- Tocar no avatar abre o Foco, cujo painel mostra a vitrine inteira, junto do acesso à página do membro e às cartas.
- Um Enfeite novo entra sozinho na vitrine se houver espaço. A pessoa reorganiza ou tira Enfeites no próprio Foco (§3.5) ou em `/perfil/avatar`.
- Um Enfeite que evolui troca de nível no mesmo lugar da vitrine.
- Em `/perfil/avatar` e no próprio Foco, todo Enfeite aparece numa linha que diz como se ganha (`0105`): o desenho, o nome, a conquista e a descrição dela ("Corredor · 10 treinos verificados de corrida"). O liberado mostra também o próximo nível, se houver ("Próximo nível: Kettlebell de prata · 23/50"), e o botão da ponta, que põe e tira da vitrine. Os que ainda faltam aparecem cinza, com cadeado, o que falta ("Faltam 2 treinos no fim de semana") e o progresso, e não podem entrar na vitrine. Tocar numa linha abre a janela do Enfeite: "Como você ganhou" ou "Como ganhar", e os níveis dele. No Foco de um colega, tocar na vitrine dele mostra cada Enfeite com a mesma explicação de como ele foi ganho e a situação de quem vê: "Você também tem esse.", "Você tem o seu: Kettlebell de bronze." (outro nível) ou o que falta.
- **Conquista nova:** uma janela "Conquista liberada!" aparece uma vez, com o Enfeite novo ou que subiu de nível e o atalho para a vitrine. No modo App, a janela mostra só a conquista e leva ao Perfil. Depois de postar um treino, a tela de "registrado" diz de qual Enfeite ele aproxima a pessoa (`decisoes/0072-comemoracao-de-conquista.md`).
- Só aparecem Enfeites de quem está no modo Jogo. Quem está no modo App não expõe nada.
- **Enfeite novo:** na próxima visita à cena, o avatar faz `comemorando` e o Enfeite cai no chão com o mesmo brilho em CSS da missão (§3.3). Os colegas veem o Enfeite já no lugar, sem encenação.

A vitrine é uma lista de **códigos de Enfeite** (a família: `planta`, `kettlebell`…), e não de conquista, guardada na tabela `avatares`. Assim a evolução mantém o lugar. Um código que não vale mais é ignorado na leitura, e os Enfeites já vistos (`enfeites_vistos`) que a pessoa tirou não voltam sozinhos.

**Privacidade.** Hoje as conquistas aparecem só no próprio Perfil (`decisoes/0018-perfil-e-pagina-do-membro.md`). A vitrine mostra aos colegas apenas o que está nela, só para quem escolheu o modo Jogo, e a pessoa pode esvaziá-la. Decidido em `decisoes/0037-avatar-importado-e-enfeites.md`.

### 9.3. Calistenia na praça

A Calistenia combina com a direção criativa: é o treino da praça. Por isso:

- O chão da praça (§4.4) tem uma barra fixa num canto. No treino ao vivo, quem faz Calistenia reveza nela, em turnos de 20 segundos, e quem espera faz flexões à frente dela ou nas próprias Paralelas (ADR 0082).
- A conquista `PesoDoCorpo` libera as Paralelas, um Enfeite que conversa com a barra da praça.
- Nenhuma carta ou missão favorece a Calistenia. Ela conta como qualquer outro tipo para VARIEDADE, para o bônus de tipo novo (§5.2) e para `Ecletico`.

## 10. Fases de implementação

Cada fase entrega algo visível e pode ser a última. Todas ficam na fatia `Jogo` (backend `Features/Jogo`, frontend `features/jogo`), exceto onde indicado.

### G1 — Modo Jogo e cena

- Migração: `usuarios.modo_inicio text NOT NULL DEFAULT 'App'`, com `CHECK` para `App` e `Jogo`.
- `PUT /api/usuarios/eu/modo-inicio` e o campo `modoInicio` na sessão (ambos na fatia `Autenticacao`).
- `GET /api/grupos/{id}/cena` (fatia `Jogo`) devolve as poses. A regra do desafio em destaque ficou em `Progresso/Contracts/DesafioDestaque.cs`, compartilhada com o resumo do grupo.
- Opção na página Configurações e cartão de convite único na tela App.
- `InicioPage` escolhe entre a visão App atual e a cena, na mesma rota.
- As folhas padrão (geradas em `pixel-art/avatar-base/saida/`), o chão da praça e o `LICENSE` CC0 no bundle.
- Cena em elipse com as poses `parado`, `treinando` e `comemorando` e as variações de `parado`.
- O `Avatar` mostra o `retrato` da folha padrão.

### G2 — Energia

- Regra pura `CalculoEnergia` e a consulta SQL que a alimenta.
- `GET /api/jogo/energia` devolve o saldo e a Energia ganha por origem.
- Saldo na cena e no Perfil, só leitura. No Perfil, só para quem está no modo Jogo.

### G3 — Cartas

- Tabelas `cartas` e `jogadas`.
- Loja com as Provocações e a Mão: `GET /api/jogo/loja` e `POST /api/jogo/cartas`.
- Jogar, aceitar e recusar: `POST /api/grupos/{id}/jogadas`, `PUT /api/jogadas/{id}/resposta`.
- Situações e recompensas calculadas na leitura.
- `Notificacao` de carta recebida, aceita, recusada e concluída.
- Encenações `andar`, `arremessar`, `receber`, `aceitar` e `recusar`.

### G4 — Respostas

- DESAFIO DUPLO, APOSTA, PRAZO EXTRA e MUDANÇA DE PLANOS, à venda na Loja e usadas ao aceitar uma Provocação.
- Migração `017-add-objetivo-jogada.sql`, moldura violeta da Resposta e os quatro ícones.

### G5 — Missões semanais

- Lista fixa, sorteio determinístico e progresso derivado.
- A recompensa entra na Energia ganha. Brilho na cena.

### G6 — Avatar importado e Enfeites

- Tabela `avatares`: uma linha por usuário, com o caminho da folha importada.
- Editor em `/perfil/avatar`, upload validado e redefinição pelo `Proprietario` ou por um `Administrador`.
- Um mapa global `GET /api/jogo/avatares` (folha e vitrine de quem consulta e dos colegas de grupo) e o download da folha em `GET /api/avatares/{arquivo}`. Também `GET /api/jogo/avatar`, `PUT /api/jogo/avatar/vitrine` e `POST /api/jogo/enfeites/vistos`.
- As conquistas novas de §9.1 em `ConquistasUsuario` (fatia `Usuarios`), visíveis no Perfil para todos, inclusive no modo App.
- Enfeites liberados pelas conquistas, vitrine e encenação de Enfeite novo.
- ADR 0037 sobre mostrar a vitrine aos colegas (§9.2).

### G7 — Rival da semana

- Migração `019-create-rivais.sql`: tabela `rivais`, coluna `atividades.verified_at` e o tipo de notificação `RivalEscolhido`.
- `GET` e `POST /api/grupos/{id}/rivais` e `POST /api/grupos/{id}/rivais/vistos`.
- Resultado e recompensa derivados das atividades verificadas (`ResultadoRival`, `Rivais`).
- Painel "Rival da semana" (depois trocado pelo marcador ⚔ na praça, §8), escolha no menu do avatar e encenações `provocar` e `comemorando`.

## 11. Adiado e descartado

**Adiado**, sem fase definida:

| Ideia | Motivo |
|---|---|
| Eventos do grupo (festival de fim de semana, bingo, 100 sessões) | Precisam de datas, regras e itens próprios. Reavaliar depois da G7. |
| Marcos coletivos do grupo | Idem. |
| Cartas novas | Observar o uso das 9 primeiras antes. |
| Editor de avatar por peças (`avatar-kit.md` §7) | Montar o avatar com corpo, pele, cabelo, roupa e acessórios do kit, guardando só as escolhas. Reavaliar depois da G6. |
| Ciclos de andar de frente e de costas | O andar de lado com balanço atende. Exigiriam mais linhas em toda folha importada. |

**Descartado:**

| Ideia | Motivo |
|---|---|
| Carteira e livro-razão de transações | A Energia calculada na leitura, menos o preço guardado em cada carta, atende sem sincronização nem idempotência. |
| Loja de cosméticos | Itens permanentes deixam de importar depois de comprados. A Energia vai só para cartas, e os Enfeites vêm das conquistas. |
| Cartas de defesa (BLOQUEIO, ESCUDO) | Fazem o mesmo que recusar e desligar o modo Jogo, que são grátis. |
| Toca aqui | Sem Energia e sem escolha. A cena já tem interação com as cartas. |
| Desafio extra | As Provocações fazem o mesmo, com mais variedade. |
| Pegadinhas e efeitos sobre outros jogadores | Contrariam "ninguém prejudica ninguém". |
| Cadeias de contra-ataque sem fim, troca de cartas, pacotes aleatórios | Complexidade e sorte sem ganho para a constância. O revide, limitado a uma Jogada por sentido, existe (`decisoes/0069-revide-limite-por-sentido.md`). |
| Duelos com aposta entre pessoas | A APOSTA só arrisca a própria Energia. Apostar contra outra pessoa traz perda e pressão. |
| Missões diárias | Pedem abrir o aplicativo todo dia e distraem do objetivo. |
| Ranking de Energia | Mistura jogo com desempenho e cria uma segunda classificação. |
| Distância que pontua e eventos baseados em distância | Fora do escopo. A distância do Percurso só aparece no mapa, nos recordes e nas 3 conquistas de distância (`0084`). |

## 12. Questões em aberto

Fechadas em `decisoes/0033-regras-de-energia-e-jogadas.md`: valores das recompensas, desafio concluído, Energia com vários grupos, marcos de sequência, carta recusada, Jogada ativa, alvo da VARIEDADE e notificações para quem enviou. A tabela da MUDANÇA DE PLANOS foi fechada em `decisoes/0036-respostas.md` (§6.1).

1. ~~Tabela da MUDANÇA DE PLANOS~~ — fechada (§6.1).
2. **Semana das missões para quem está em vários grupos** (G5). Recomendação: avaliar cada atividade na semana do fuso do seu grupo. Falta definir qual grupo serve de referência para a semana, porque o aplicativo não tem um "grupo em destaque".
3. **Madrugada.** O bônus antes das 06:00 somado à carta ANTES DAS 8 pode estimular treino de madrugada em vez de constância. Revisar depois de observar o uso.
4. **Enfeite e cena com 10 pessoas.** Aberta: implementado com o Enfeite de 16 px ao lado do avatar (escala fixa 2×, em todos os grupos); falta conferir num celular de 360 px se o Enfeite ao lado do avatar não polui o círculo. Se poluir, mostrar só ao tocar no avatar.
5. ~~Limites das conquistas novas~~ — fechada: 10 por tipo (`decisoes/0037-avatar-importado-e-enfeites.md`). Rever com os dados reais.
6. **Atividades antigas de "Treino em casa".** A migração 014 as trocou por `Calistenia`, então elas contam para `PesoDoCorpo`. Recomendação: aceitar, porque quase sempre eram treinos com o peso do corpo.
7. **Rival vencido em desafio cancelado.** Não coberto por `decisoes/0088-desafio-cancelado-mantem-energia.md`: continua em aberto.

## 13. Critérios de sucesso

1. Quem usa o Jogo registra treinos pelo menos com a mesma regularidade de antes.
2. Quem joga gasta Energia toda semana, e as cartas geram conversa no grupo.
3. Pessoas com condicionamentos diferentes têm chances parecidas. As cartas de duração são opcionais e podem ser recusadas.
4. Nenhuma mecânica dificulta a meta de outra pessoa.
5. O desafio oficial continua compreensível e confiável. Quem prefere o App não recebe cartas e não percebe diferença, salvo pelos retratos no lugar das iniciais.

**Como julgar:** uma vez por mês, `metricas.bat` (consultas em `deploy/metricas.sql`).

- Critério 1: "Regularidade por semana" compara atividades por pessoa no modo `Jogo` e no `App`. O modo é o atual da conta, então quem trocou de modo no mês confunde a comparação.
- Critério 2: "Energia gasta" por semana. A conversa não tem número: veja se os comentários e as reações crescem nas semanas com Jogadas.
- Critérios 3 a 5: julgamento qualitativo, conversando com o grupo. "Jogadas" mostra quantas cartas são recusadas ou expiram, e "Jogadas para inativos" mostra o abuso da FADIGA (ADR 0059).
- §12.3: a coluna "antes das 6" na regularidade.
