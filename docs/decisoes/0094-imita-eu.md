# 0094 — IMITA EU!: a carta Global da pose

**Status:** DECIDIDA. Acrescenta a segunda carta `Global` a `gamificacao.md` §6 e reusa a Convocação da `0091-cartas-globais-todo-mundo.md`. Muda a `0092-feature-flags.md`: a flag `TodoMundo` passa a esconder só o TODO MUNDO.

## Contexto

O mantenedor pediu uma nova carta Global com uma mecânica divertida: quem joga escolhe uma pose, e cada pessoa tira uma foto fazendo essa pose no fim de um treino da semana. Com a carta ativa, o grupo avalia se a pose vale depois de avaliar o treino. Ele pediu um layout fácil de entender e prompts para gerar a arte no ChatGPT.

## Alternativas consideradas

- **Catálogo fixo de poses, desenhadas com o Avatar:** fácil de julgar, mas limita a graça. **Texto livre:** ambíguo de julgar. Descartadas: a pose é a foto do próprio anfitrião ("Imita eu!").
- **Foto da galeria, ou qualquer foto do dia:** fácil de trapacear com uma foto antiga. Descartada: só a câmera do app, até 30 minutos depois do fim do treino.
- **Foto da pose separada das evidências:** duas fotos por treino. Descartada: a foto da pose também é evidência do treino.
- **Pose aprovada só por maioria, ou só com o voto de todos:** a maioria ignora o silêncio; "todos" trava o resultado quando alguém some. Descartadas: a pose segue a mesma regra da rejeição do treino, e o silêncio aprova.
- **Carta sem convite nem FADIGA, ou obrigatória para todos:** leve demais, ou pesada demais. Descartadas: a carta reusa a Convocação do TODO MUNDO, com o mesmo convite, FADIGA e devolução.
- **Também escolher o tipo de treino:** duas Globais iguais demais. Descartada: qualquer treino vale.
- **Uma chance só:** uma foto tremida daria FADIGA. Descartada: a pose recusada deixa tentar de novo com outro treino.
- **Melhor pose escolhida pelo anfitrião, ou votada só pelos convidados:** descartadas. O grupo todo vota, inclusive quem está no modo App.
- **Atrás de uma flag própria:** o mantenedor preferiu liberar direto. Como a Convocação estava atrás da flag `TodoMundo`, a flag passa a esconder só a carta TODO MUNDO.

## Decisão

**Carta:** IMITA EU! (`ImitaEu`), tipo `Global`, 120 EN, na Loja, sem flag. Mais barata que o TODO MUNDO (150): qualquer treino vale, e a dificuldade está na pose.

**Convocar** (`POST /api/grupos/{id}/convocacoes/imita-eu`, multipart com `cartaId`, `arquivo`, `miniatura`, `capturadaEm` e `origemDataCaptura=Camera`): as mesmas regras e erros do TODO MUNDO (decisão 0091), sem tipo. A foto de referência é um JPEG da câmera do app (`POSE_SEM_CAMERA`), guardado no armazenamento das evidências e servido só aos membros do grupo (`GET …/convocacoes/{convocacaoId}/referencia` e `/referencia/miniatura`). A rota JSON `POST …/convocacoes` recusa o IMITA EU!, e a rota multipart recusa o TODO MUNDO (`CARTA_INVALIDA`).

**Foto da pose** (`POST …/convocacoes/{convocacaoId}/pose`, `{ evidenciaId }`): a pessoa anexa a foto ao treino como evidência e depois a marca como a foto da pose. Valem as condições:

- a foto é do treino de quem envia, no grupo, com início entre a criação e o prazo da Convocação, nem `EmAndamento`, nem rejeitado, nem anulado;
- é uma foto da câmera do app (`origem_data_captura = 'Camera'`; `POSE_SEM_CAMERA`);
- chegou ao servidor entre 5 minutos antes e 30 minutos depois do fim do treino (início mais a duração; `POSE_FORA_DO_PRAZO`);
- o treino ainda não tem foto da pose (`POSE_JA_ENVIADA`).

Quem não respondeu o convite entra ao mandar a foto: é o "Tô dentro!". Quem recusou ou saiu não manda (`DECISAO_INVALIDA`).

**"A pose vale?"** (`PUT /api/atividades/{id}/pose/voto`, `{ vale }`): só para os revisores do treino que reagiram com 💪 ou 🤨 (`AVALIE_O_TREINO_PRIMEIRO`). Quem rejeitou o treino não avalia a pose. O voto não muda (`POSE_JA_AVALIADA`) e só vale com a pose em avaliação (`POSE_ENCERRADA`). A regra é a da rejeição do treino (`LimitesRevisao`, novo contrato da fatia de Reações):

- `Recusada` quando os "Não vale" chegam a `CalculateRejeicoesNecessarias(revisores)`;
- `Aprovada` quando todos que podem votar votaram, quando a janela de 48 horas fecha (contada do envio do treino ou da foto, o que vier por último) ou quando o treino não tem revisores;
- senão, `Pendente`.

**Objetivo:** o treino conta para a Convocação só verificado **e** com a pose aprovada, no instante do último dos dois. A pose em avaliação segura o treino como uma verificação pendente (`AguardandoVerificacao`, `TREINO_JA_CONTA`). A pose recusada tira o treino, como uma rejeição: dá para tentar de novo com outro treino antes do prazo, e depois do prazo a falha vem no instante da recusa. Um treino sem foto da pose não conta. O resto (FADIGA, recompensa de 30 EN, devolução ao anfitrião pela metade) é o da decisão 0091.

**Álbum e melhor pose:** o álbum tem a foto de cada pessoa que cumpriu (a primeira pose aprovada num treino verificado). Quando a Convocação fica `Encerrada` com 2 fotos ou mais no álbum, abre a votação da melhor pose, por 48 horas (`PUT …/convocacoes/{convocacaoId}/melhor-pose`, `{ evidenciaId }`). Vota qualquer membro ativo do grupo, uma vez, numa foto que não é a dele; votar de novo troca o voto (`VOTACAO_FECHADA`, `DADOS_INVALIDOS`). Quando a votação fecha, quem tem mais votos ganha +10 EN, e quem empata em primeiro também. Sem votos, ninguém ganha. O bônus entra no componente `Convocacoes` da Energia.

**Na interface:**

- Na Mão, a carta abre "Convocar a galera" com "Faz a pose!": a câmera do app, só foto e na câmera frontal; a prévia com "Refazer a pose"; e "Convocar a galera".
- No painel da praça, a miniatura da pose (toque para ver grande) e "Imita a pose de {nome} depois de um treino!".
- Depois de "Terminar treino", e depois de "Já treinei" quando o treino acabou há menos de 30 minutos, abre "Hora da pose! 📸": a original ao lado de "Sua vez", "Tirar a foto da pose" (a câmera mostra a pose num canto, que aumenta ao tocar), "Enviar a pose", "Refazer" e "Agora não".
- Na atividade e na fila de avaliação, o quadro "IMITA EU! 📸" mostra "Original" e "Imitação" lado a lado, o selo "Pose em avaliação", "Pose aprovada" ou "Pose recusada", e "A pose vale?" com "✅ Vale!" e "❌ Não vale". Antes da reação: "Avalie o treino primeiro ☝️". A fila só segue para a próxima atividade depois do voto na pose.
- Na página da Convocação, o "Álbum do IMITA EU!", com a original primeiro, "Votar nessa", "Seu voto" e "👑 Melhor pose". No painel encerrado, a tira do álbum com "Votar na melhor pose".

## Impacto

- Migração `049-add-imita-eu.sql`: o código `ImitaEu` em `cartas`; `convocacoes.tipo_atividade` aceita nulo, com as colunas da referência e a regra de ter um tipo ou uma referência; as tabelas `fotos_pose`, `votos_pose` e `votos_melhor_pose`.
- `Convocacoes.LoadAsync` lê as fotos da pose, os revisores, as reações `Rejeitar` e os votos por SQL explícito. `AvaliacaoPose` transforma cada foto num treino da Convocação, e `SituacaoConvocacao` não muda as regras. `MelhorPose` calcula o álbum e a votação. Tudo na leitura, sem tarefa agendada.
- As rotas de `/convocacoes` ficam sempre mapeadas. A flag `TodoMundo` esconde o TODO MUNDO na Loja e na compra, e `Convocar` recusa a carta já comprada.
- O aviso `Convocacao` do IMITA EU! leva `situacao = 'ImitaEu'`: "jogou o IMITA EU!: imita a pose depois de um treino 📸 Tô dentro?".
- A câmera do app (`CameraEvidencia`) ganha `somenteFoto`, `frontalInicial` e `sobreposicao`.
- Arte: o ícone `carta-imitaeu.png` sai de `fonte/imita-eu.png`, se existir (prompt em `pixel-art/cartas/prompts-gemini.md`), ou do desenho de 16 × 16 em `build.py`: dois atletas fazendo o mesmo muque, com um flash. A moldura é a `moldura_global`.
- `deploy/metricas.sql` mostra o IMITA EU! nas Convocações, com um resultado aproximado: conta o treino verificado com foto da pose, mesmo com a pose em avaliação.

## Casos de borda aceitos

- Um treino com 10 evidências não recebe a foto da pose: o envio da evidência falha antes.
- A pose de um treino de quem entrou no grupo depois do registro não pede o voto dessa pessoa: ela não revisa o treino.
- Um voto na melhor pose de quem sai do grupo depois continua contando.
- Como as outras recompensas, o bônus da melhor pose não diminui depois que a votação fecha.
