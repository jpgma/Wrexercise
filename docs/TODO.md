1. Rodar no celular (o maior risco)

- O monitor de disponibilidade está ligado (0051): o UptimeRobot consulta /ready a cada 5 min.
- SSH de fora de casa. O erros.bat (0056) lê os erros recentes, e um erro interno agora mostra "Código: XXXXXX", que bate com a linha do log. Mas o SSH para o A14 só funciona por USB (adb forward) ou pelo Wi-Fi de casa, então longe de casa não dá para ler o log. A rota de SSH pela Cloudflare está pronta no repositório Environment (`ssh-a14.jpgmaraujo.com.br`, commit ec308c8); conclua com os passos únicos do README do Environment, "SSH fora de casa" (primeiro o app do Access, depois `run.bat implantar` e `run.bat dns`, depois o cloudflared no Windows e o perfil `a14-fora`). Depois disso: `erros.bat --perfil a14-fora`.
- Ainda não há números de carga real (Q025). Memória, velocidade das consultas e uso de disco no A14 só foram medidos na inicialização (cerca de 25 MB). O tempo do login foi medido em x64, não em ARM64 (0006). Acompanhe o stats.bat nas primeiras semanas, principalmente a velocidade com que a pasta de evidências cresce em relação ao armazenamento do celular e à estimativa de cota do Drive da 0046.

2. Lacunas que as pessoas vão encontrar na primeira semana

- A correção de atividades foi lançada (0054): o autor apaga em até 15 minutos se ninguém contestou; o proprietário ou um administrador pode marcar uma atividade pendente como `Anulada`. Observe se 15 minutos bastam e se os administradores usam `Anulada` para suspeitas reais em vez de rejeitar.
- Local da foto (0061): o autor escolhe no formulário ("Mostrar ao grupo o local do comprovante", ligado por padrão); desmarcado, ele nunca é enviado. O grupo vê um botão "Local" que abre o Google Maps. As coordenadas antigas foram apagadas (migração 034). Observe se as pessoas deixam ligado sem querer quando treinam em casa, já que não dá para escondê-lo depois da janela de 15 minutos para apagar.
- A fila de avaliações bloqueia novos registros. O 409 AVALIACOES_PENDENTES impede quem tem avaliações pendentes de registrar uma atividade (0041). É um empurrão forte; verifique se incomoda ou ajuda quando pessoas reais usarem.

3. Regras para ajustar com dados reais

Estas regras foram decididas antes de alguém usar o app, e várias ADRs dizem para revê-las quando o uso real começar. O `metricas.bat` (consultas em `deploy/metricas.sql`) dá os números da maioria dos itens abaixo; rode-o uma vez por mês. Ele não conta as recusas 409 AVALIACOES_PENDENTES e 400 ATIVIDADE_MUITO_ANTIGA nem as atividades que os autores apagaram, porque o banco não as guarda.
- Vídeo como evidência (0058): depois do primeiro mês, meça a pasta de evidências e o uso do Drive (`stats.bat`) contra a estimativa da 0046 (cerca de 9,5 MB por minuto de vídeo). Se crescer rápido demais, decida a retenção de vídeos com a Q029 (por exemplo, manter só a miniatura depois que o desafio acaba). Conte os avisos `VideoParado` e verifique falsos positivos (pranchas, gravações com tripé). Confira num PWA Android real se a câmera do app, a gravação de 60 s e a conversão funcionam, e quanto tempo a conversão de 1 minuto leva num celular simples.
- Avisos (0052): conte cada tipo depois do primeiro mês. Verifique os falsos positivos de `FotoParecida` (selfies no espelho da academia; o limite de 6 bits), quantas atividades com aviso acabam em EmRevisao esperando um administrador, e se o limite de 48 h para registro retroativo bloqueia registros tardios honestos.
- A fórmula do consenso e a janela de avaliação de 48 h (0012, 0015). Alguma coisa chega a ser rejeitada, ou tudo fica em EmRevisao?
- Metas diárias e proporcionais (0040, 0043, 0045). A 0045 observa que a regra mudou depois de só dois dias, sem uso real.
- Prints (0060): a data vem do nome do arquivo da captura de tela no Android, no Windows e no macOS. Prints do iPhone ainda recebem `FotoSemData`; ler o `eXIf`/XMP do PNG espera um arquivo real de iPhone para testar. O seletor de fotos do Chrome no Android renomeia os arquivos, então esses prints só recebem o selo "Print" pelo tamanho da tela.
- FADIGA (0059): uma carta expirada conta como recusa, então quem não abre o app recebe FADIGA de cartas que nunca viu. Observe abusos (mandar cartas para pessoas inativas). Desde a 0089, a expiração ainda dá 3 cargas, o grupo vê a bateria, e a pessoa não joga cartas de desafio até treinar; só as recusas se acumulam.
- Jogo: o bônus de madrugada pode incentivar treinar de madrugada em vez de constância (gamificacao §12.3). A poluição de Enfeites com 10 pessoas numa tela de 360 px ainda precisa ser conferida (§12.4). Os limites de 10 conquistas por tipo devem ser revistos com dados reais (§12.5).
- gamificacao §13 lista os critérios de sucesso. Como julgá-los agora está escrito lá ("Como julgar"): `metricas.bat` uma vez por mês para os critérios 1 e 2, e conversa com o grupo para os de 3 a 5.

4. Questões abertas

O questoes-abertas.md está em dia (0055, 0061). Q006, Q007, Q017, Q018, Q021, Q023 e Q032 estão fechadas, com links para o código. A Q030 é parcial: mostrar o local está decidido (0061), e a retenção vai junto com a Q029. A Q027 é parcial: a criação de atividades, as reações e o feed não têm limite de requisições próprio. O §12 agora lista o que ainda está em aberto.

5. Pode esperar

Q016 (abuso de reações) e Q026 (ajuste de consultas, só se algo ficar lento), G5 Missões e Q029 (retenção e exclusão de conta). A Q029 pode esperar até alguém pedir para sair e ter os dados removidos, mas lembre que hoje não há como apagar uma conta nem um grupo.

Ordem que eu sugiro: configurar o SSH de fora de casa pelo túnel da Cloudflare (passos manuais, ainda pendentes), depois uma primeira olhada nos números de carga real com o stats.bat, e o primeiro relatório do `metricas.bat` cerca de um mês depois do início do uso real. O próximo item de código é a exclusão de conta (Q029), que também apagaria o local guardado; pode esperar até alguém pedir.
