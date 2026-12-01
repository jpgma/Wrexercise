-- IMITA EU! (ADR 0094): a pose vale para todo treino de quem participa. A pose recusada pode ser refeita uma vez,
-- no mesmo treino: uma atividade passa a ter até duas fotos da pose (o código confere o limite).
ALTER TABLE fotos_pose DROP CONSTRAINT fotos_pose_atividade_id_key;
CREATE INDEX fotos_pose_atividade ON fotos_pose (atividade_id);

-- A foto que a pessoa escolheu para o álbum. Sem escolha, vale a pose aprovada mais recente.
ALTER TABLE participantes_convocacao
    ADD COLUMN evidencia_album_id uuid REFERENCES fotos_pose (evidencia_id) ON DELETE SET NULL;

-- O aviso da pose recusada, com o prazo para refazer.
ALTER TABLE notificacoes DROP CONSTRAINT notificacoes_tipo_check;
ALTER TABLE notificacoes ADD CONSTRAINT notificacoes_tipo_check CHECK (tipo IN (
    'NovaAtividade', 'Reacao', 'Comentario', 'SituacaoAlterada', 'Disputa',
    'CartaRecebida', 'CartaAceita', 'CartaRecusada', 'JogadaConcluida', 'RivalEscolhido', 'Cutucada',
    'ComecouTreinar', 'Torcida', 'TreinoLongo', 'TreinoAppConcluido', 'CartaNaoCumprida', 'Convocacao',
    'PoseRecusada'));
