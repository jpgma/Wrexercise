# 0094 — IMITA EU!: a carta Global da pose

**Status:** DECIDIDA. A regra "todo treino precisa da pose" foi trocada por "todo dia de treino precisa da pose" na `0098-imita-eu-pose-por-dia.md`. Acrescenta a segunda carta `Global` a `gamificacao.md` §6 e reusa a Convocação da `0091-cartas-globais-todo-mundo.md`. Muda a `0092-feature-flags.md`: a flag `TodoMundo` passa a esconder só o TODO MUNDO.

## Contexto

O mantenedor pediu uma nova carta Global com uma mecânica divertida: quem joga escolhe uma pose, e a galera tira uma foto fazendo essa pose no fim dos treinos da semana. Com a carta ativa, o grupo avalia se a pose vale depois de avaliar o treino. Ele pediu um layout fácil de entender e prompts para gerar a arte no ChatGPT.

Antes da primeira implantação, o mantenedor mudou a mecânica: em vez de uma pose num treino qualquer, **todo treino** de quem participa precisa da pose. A carta deixa de ser "acerte uma vez" e vira "imite a semana toda".

## Alternativas consideradas

- **Catálogo fixo de poses, desenhadas com o Avatar:** fácil de julgar, mas limita a graça. **Texto livre:** ambíguo de julgar. Descartadas: a pose é a foto do próprio anfitrião ("Imita eu!").
- **Foto da galeria, ou qualquer foto do dia:** fácil de trapacear com uma foto antiga. Descartada: só a câmera do app, logo depois do treino.
- **Foto da pose separada das evidências:** duas fotos por treino. Descartada: a foto da pose também é evidência do treino.
- **Pose aprovada só por maioria, ou só com o voto de todos:** a maioria ignora o silêncio; "todos" trava o resultado quando alguém some. Descartadas: a pose segue a mesma regra da rejeição do treino, e o silêncio aprova.
- **Carta sem convite nem FADIGA:** leve demais. Descartada: a carta reusa a Convocação do TODO MUNDO, com o mesmo convite, FADIGA e devolução.
- **Também escolher o tipo de treino:** duas Globais iguais demais. Descartada: qualquer treino vale.
- **Uma pose num treino qualquer (a primeira versão):** fácil demais, e quem já cumpriu esquece a carta. Descartada: todo treino precisa da pose.
- **Treino sem pose só não conta:** a carta não pesaria. Descartada: o treino sem pose faz o IMITA EU! falhar.
- **Pose recusada sem nova chance, ou com chances sem limite:** uma foto tremida daria FADIGA; sem limite, a avaliação perde o sentido. Descartadas: uma nova foto no mesmo treino, em até 24 horas.
- **Cumprir no primeiro treino aprovado:** com "todo treino", só dá para saber no fim. Descartada: o resultado vem no prazo.
- **Prazo de 30 minutos só do fim do treino:** quem registra pelo "Já treinei" depois de 1 hora não teria como cumprir. Descartada: o prazo conta do fim ou do registro, o que vier por último.
- **Primeira foto aprovada no álbum:** descartada. Cada pessoa escolhe a sua (⭐); sem escolha, vai a mais recente.
- **Melhor pose escolhida pelo anfitrião, ou votada só pelos convidados:** descartadas. O grupo todo vota, inclusive quem está no modo App.
- **Atrás de uma flag própria:** o mantenedor preferiu liberar direto. Como a Convocação estava atrás da flag `TodoMundo`, a flag passa a esconder só a carta TODO MUNDO.

## Decisão

**Carta:** IMITA EU! (`ImitaEu`), tipo `Global`, 120 EN, na Loja, sem flag. Mais barata que o TODO MUNDO (150): qualquer treino vale, e a dificuldade está na pose.

**Convocar** (`POST /api/grupos/{id}/convocacoes/imita-eu`, multipart com `cartaId`, `arquivo`, `miniatura`, `capturadaEm` e `origemDataCaptura=Camera`): as mesmas regras e erros do TODO MUNDO (decisão 0091), sem tipo. A foto de referência é um JPEG da câmera do app (`POSE_SEM_CAMERA`), guardado no armazenamento das evidências e servido só aos membros do grupo (`GET …/convocacoes/{convocacaoId}/referencia` e `/referencia/miniatura`). A rota JSON `POST …/convocacoes` recusa o IMITA EU!, e a rota multipart recusa o TODO MUNDO (`CARTA_INVALIDA`).

**Todo treino precisa da pose.** Para quem participa, entra no IMITA EU! cada treino no grupo, de qualquer tipo, com início entre a criação e o prazo da Convocação e registrado antes do prazo. Não entram o treino `EmAndamento`, o rejeitado, o anulado e o registrado antes do "Tô dentro!" sem foto da pose. Cada treino tem uma situação da pose:

- `SemPose`: falta a foto, até 30 minutos depois do fim ou do registro do treino, o que vier por último;
- `PoseFaltou`: o prazo passou sem a foto;
- `Pendente`: a foto está em avaliação;
- `Aprovada`;
- `Refazer`: a foto foi recusada pela primeira vez, e dá para mandar outra em até 24 horas depois da recusa, mesmo depois do prazo da Convocação;
- `Recusada`: a segunda foto foi recusada, ou as 24 horas passaram sem outra.

**Foto da pose** (`POST …/convocacoes/{convocacaoId}/pose`, `{ evidenciaId }`): a pessoa anexa a foto ao treino como evidência e depois a marca como a foto da pose. Valem as condições:

- a foto é do treino de quem envia, que entra no IMITA EU!;
- é uma foto da câmera do app (`origem_data_captura = 'Camera'`; `POSE_SEM_CAMERA`);
- a primeira chegou ao servidor entre 5 minutos antes do fim do treino e 30 minutos depois do fim ou do registro (`POSE_FORA_DO_PRAZO`);
- a segunda só depois da primeira recusada, em até 24 horas da recusa (`POSE_FORA_DO_PRAZO`); não há terceira (`POSE_JA_ENVIADA`);
- depois do prazo da Convocação, só quem já participa manda, e só de treino registrado antes do prazo (`CONVOCACAO_ENCERRADA`).

A marcação tem 5 minutos de folga depois do prazo, porque o envio da foto e a marcação são duas chamadas; a falha por falta da pose só vem depois da folga. Quem não respondeu o convite entra ao mandar a foto: é o "Tô dentro!". Quem recusou ou saiu não manda (`DECISAO_INVALIDA`).

**"A pose vale?"** (`PUT /api/atividades/{id}/pose/voto`, `{ vale }`): vale para a última foto da pose do treino, só para os revisores do treino que reagiram com 💪 ou 🤨 (`AVALIE_O_TREINO_PRIMEIRO`). Quem rejeitou o treino não avalia a pose. O voto não muda (`POSE_JA_AVALIADA`) e só vale com a pose em avaliação (`POSE_ENCERRADA`). A regra é a da rejeição do treino (`LimitesRevisao`, novo contrato da fatia de Reações):

- `Recusada` quando os "Não vale" chegam a `CalculateRejeicoesNecessarias(revisores)`;
- `Aprovada` quando todos que podem votar votaram, quando a janela de 48 horas fecha (contada do envio do treino ou da foto, o que vier por último) ou quando o treino não tem revisores;
- senão, `Pendente`.

O voto que recusa a foto avisa quem a mandou (`PoseRecusada`): "Refaz em até 24 h", ou, na segunda recusa (`situacao = 'Falhou'`), "o IMITA EU! não deu".

**Objetivo:**

- **Falha** no primeiro treino com `PoseFaltou` ou `Recusada`, no instante em que ele ficou assim. Também falha quem chega ao prazo sem nenhum treino.
- **Cumpre** no prazo da Convocação, com pelo menos 1 treino e todos verificados e com a pose aprovada; no instante do último dos dois, se vier depois do prazo.
- Antes do prazo, quem participa fica `Participando`. Depois, com algum treino ainda em verificação ou com a pose em avaliação, fica `AguardandoVerificacao`.

Como o resultado só vem no fim, o "Sair" não tem o bloqueio `TREINO_JA_CONTA` do TODO MUNDO: quem participa pode sair até o prazo, com FADIGA. O resto (FADIGA, recompensa de 30 EN, devolução ao anfitrião pela metade) é o da decisão 0091. O anfitrião também participa, e refaz a própria pose em todo treino.

**Álbum e melhor pose:** o álbum tem uma foto de cada pessoa que cumpriu. Até a Convocação encerrar, cada pessoa escolhe a sua entre as poses aprovadas em treinos verificados ("⭐ Essa vai pro álbum", `PUT …/convocacoes/{convocacaoId}/album`, `{ evidenciaId }`; `ALBUM_FECHADO`, `DADOS_INVALIDOS`). Sem escolha, vai a pose aprovada mais recente. Quando a Convocação fica `Encerrada` com 2 fotos ou mais no álbum, abre a votação da melhor pose, por 48 horas (`PUT …/convocacoes/{convocacaoId}/melhor-pose`, `{ evidenciaId }`). Vota qualquer membro ativo do grupo, uma vez, numa foto que não é a dele; votar de novo troca o voto (`VOTACAO_FECHADA`, `DADOS_INVALIDOS`). Quando a votação fecha, quem tem mais votos ganha +10 EN, e quem empata em primeiro também. Sem votos, ninguém ganha. O bônus entra no componente `Convocacoes` da Energia.

**Na interface:**

- Na Mão, a carta abre "Convocar a galera" com "Faz a pose!": a câmera do app, só foto e na câmera frontal; a prévia com "Refazer a pose"; e "Convocar a galera".
- No painel da praça, a miniatura da pose (toque para ver grande) e "Imita a pose de {nome} em todo treino!". Para o anfitrião: "Faz a sua pose de novo em todo treino!".
- Em "Terminar treino" e em "Já treinei", o quadro "IMITA EU! 📸 · todo treino precisa da pose", com a original e "Tirar a foto da pose". A foto vai junto com o treino, como evidência no prazo. No treino ao vivo, ela sobe antes de terminar.
- Sem a foto no registro, abre "Hora da pose! 📸" logo depois: a original ao lado de "Sua vez", "Tirar a foto da pose", "Enviar a pose", "Refazer" e "Agora não". Na câmera, a pose fica num canto, aumenta ao tocar, e fica espelhada na câmera frontal, como a imagem da câmera.
- Na atividade e na fila de avaliação, o quadro "IMITA EU! 📸" mostra "Original" e "Imitação" lado a lado, o selo ("Falta a pose", "A pose não veio", "Pose em avaliação", "Pose aprovada" ou "Pose recusada") e "A pose vale?" com "✅ Vale!" e "❌ Não vale". Antes da reação: "Avalie o treino primeiro ☝️". A fila só segue para a próxima atividade depois do voto na pose. O autor vê "Tirar a foto da pose · até …", "Refazer a pose · até …" e "⭐ Essa vai pro álbum".
- Na página da Convocação, o "Álbum do IMITA EU!", com a original primeiro, "Votar nessa", "Seu voto" e "👑 Melhor pose". No painel encerrado, a tira do álbum com "Votar na melhor pose"; ele só fica na praça quando há votação, até 3 dias depois que ela abre (atualização de 2026-12-21).

## Impacto

- Migração `049-add-imita-eu.sql`: o código `ImitaEu` em `cartas`; `convocacoes.tipo_atividade` aceita nulo, com as colunas da referência e a regra de ter um tipo ou uma referência; as tabelas `fotos_pose`, `votos_pose` e `votos_melhor_pose`.
- Migração `050-imita-eu-pose-em-todo-treino.sql`: até duas fotos da pose por treino (sem o `UNIQUE` em `fotos_pose.atividade_id`), a escolha do álbum (`participantes_convocacao.evidencia_album_id`) e o aviso `PoseRecusada`.
- `Convocacoes.LoadAsync` lê os treinos, as fotos da pose, os revisores, as reações `Rejeitar` e os votos por SQL explícito. `AvaliacaoPose.AvaliarTreinos` dá a situação da pose de cada treino, e `SituacaoConvocacao` decide a participação no IMITA EU! a partir dela. `MelhorPose` calcula o álbum e a votação. Tudo na leitura, sem tarefa agendada. A resposta da Convocação traz `treinos` (a pose de cada treino, com o prazo) e `minhaFotoAlbum`.
- As rotas de `/convocacoes` ficam sempre mapeadas. A flag `TodoMundo` esconde o TODO MUNDO na Loja e na compra, e `Convocar` recusa a carta já comprada.
- O aviso `Convocacao` do IMITA EU! leva `situacao = 'ImitaEu'`: "jogou o IMITA EU!: imita a pose em todo treino 📸 Tô dentro?".
- A câmera do app (`CameraEvidencia`) ganha `somenteFoto`, `frontalInicial` e `sobreposicao`, que pode receber se a câmera é a frontal.
- Arte: o ícone `carta-imitaeu.png` sai de `fonte/imita-eu.png`, se existir (prompt em `pixel-art/cartas/prompts-gemini.md`), ou do desenho de 16 × 16 em `build.py`: dois atletas fazendo o mesmo muque, com um flash. A moldura é a `moldura_global`.
- `deploy/metricas.sql` mostra o IMITA EU! nas Convocações, com um resultado aproximado.

## Casos de borda aceitos

- Um treino com 10 evidências não recebe a foto da pose: o envio da evidência falha antes, e o IMITA EU! falha por falta da pose.
- Quem registra um treino para outro grupo não precisa da pose: só os treinos do grupo da Convocação entram.
- A refeita depois do prazo da Convocação segura o resultado por até 24 horas e mais a avaliação.
- O treino de quem entra pelo "Tô dentro!" (sem foto) só entra se foi registrado depois do aceite; o que já tinha foto da pose entra sempre.
- A pose de um treino de quem entrou no grupo depois do registro não pede o voto dessa pessoa: ela não revisa o treino.
- Um voto na melhor pose de quem sai do grupo depois continua contando.
- Como as outras recompensas, o bônus da melhor pose não diminui depois que a votação fecha.
