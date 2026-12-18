-- O aviso das 20h (ADR 0104): os dias seguidos acabam hoje sem treino. Uma linha por pessoa e por dia, no fuso
-- dos dias seguidos dela, garante um aviso só por dia.
CREATE TABLE avisos_sequencia (
    usuario_id uuid NOT NULL REFERENCES usuarios (id) ON DELETE CASCADE,
    dia date NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (usuario_id, dia)
);

ALTER TABLE notificacoes DROP CONSTRAINT notificacoes_tipo_check;
ALTER TABLE notificacoes ADD CONSTRAINT notificacoes_tipo_check CHECK (tipo IN (
    'NovaAtividade', 'Reacao', 'Comentario', 'SituacaoAlterada', 'Disputa',
    'CartaRecebida', 'CartaAceita', 'CartaRecusada', 'JogadaConcluida', 'RivalEscolhido', 'Cutucada',
    'ComecouTreinar', 'Torcida', 'TreinoLongo', 'TreinoAppConcluido', 'CartaNaoCumprida', 'Convocacao',
    'PoseRecusada', 'SequenciaEmRisco'));

-- O aviso da sequência não aponta para nada: ele fala dos dias seguidos, de todos os grupos.
ALTER TABLE notificacoes DROP CONSTRAINT notificacoes_referencia_check;
ALTER TABLE notificacoes ADD CONSTRAINT notificacoes_referencia_check
    CHECK (num_nonnulls(atividade_id, jogada_id, rival_id, cutucada_id, convocacao_id)
        = CASE WHEN tipo = 'SequenciaEmRisco' THEN 0 ELSE 1 END);
