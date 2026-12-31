-- +10 MIN e +20 MIN seguem o mínimo por tipo (ADR 0097): a Jogada guarda de qual desafio saiu a duração-alvo, e o
-- alvo de cada treino é o mínimo do tipo dele (metas_tipo_desafio, que não muda depois de criada) mais os minutos
-- da carta. Nulo: regra antiga, um alvo só (duracao_alvo_segundos).
ALTER TABLE jogadas ADD COLUMN desafio_id uuid REFERENCES desafios (id);

-- As cartas de duração abertas e ainda sem treino do destinatário passam para a regra nova. As que já têm treino
-- ficam na antiga: a situação é calculada na leitura, e trocar a regra poderia desfazer uma carta já cumprida.
UPDATE jogadas j
SET desafio_id = (
    SELECT d.id
    FROM desafios d
    JOIN grupos g ON g.id = d.grupo_id
    WHERE d.grupo_id = j.grupo_id
      AND d.cancelled_at IS NULL
      AND (j.enviada_em AT TIME ZONE g.fuso_horario)::date BETWEEN d.data_inicio AND d.data_fim
      -- O alvo gravado saiu deste desafio: o mínimo dele mais 10, 20 ou 30 (Fusão) minutos.
      AND j.duracao_alvo_segundos - d.duracao_minima_segundos IN (600, 1200, 1800)
    ORDER BY d.data_inicio DESC, d.id
    LIMIT 1)
WHERE j.duracao_alvo_segundos IS NOT NULL
  AND j.expira_em > now()
  AND (j.resposta IS NULL OR j.resposta = 'Aceita')
  AND NOT EXISTS (
      SELECT 1
      FROM atividades a
      WHERE a.usuario_id = j.destinatario_id
        AND a.grupo_id = j.grupo_id
        AND (a.started_at >= j.enviada_em OR a.created_at >= j.enviada_em));
