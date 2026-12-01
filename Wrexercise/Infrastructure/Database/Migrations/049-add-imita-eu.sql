-- IMITA EU! (ADR 0094): a carta Global em que o anfitrião tira uma foto fazendo uma pose, e a galera imita a pose
-- numa foto tirada logo depois de um treino.
ALTER TABLE cartas DROP CONSTRAINT cartas_codigo_check;
ALTER TABLE cartas ADD CONSTRAINT cartas_codigo_check CHECK (codigo IN (
    'Mais10Min', 'Mais20Min', 'Variedade', 'FimDeSemana', 'AntesDas8', 'VoceVaiDe',
    'DesafioDuplo', 'Aposta', 'PrazoExtra', 'MudancaDePlanos', 'Contraproposta',
    'TodoMundo', 'ImitaEu'));

-- O TODO MUNDO tem tipo de treino; o IMITA EU! tem a foto de referência e aceita qualquer tipo. O código confere
-- qual vale para cada carta, porque a carta fica em outra tabela.
ALTER TABLE convocacoes ALTER COLUMN tipo_atividade DROP NOT NULL;
ALTER TABLE convocacoes
    ADD COLUMN caminho_referencia text,
    ADD COLUMN caminho_miniatura_referencia text,
    ADD COLUMN referencia_capturada_em timestamptz,
    ADD CONSTRAINT convocacoes_objetivo_check CHECK (num_nonnulls(tipo_atividade, caminho_referencia) = 1);

-- A foto da pose: uma evidência do treino, tirada com a câmera do aplicativo logo depois do fim. Uma por atividade.
CREATE TABLE fotos_pose (
    convocacao_id uuid NOT NULL REFERENCES convocacoes (id),
    usuario_id uuid NOT NULL REFERENCES usuarios (id),
    atividade_id uuid NOT NULL UNIQUE REFERENCES atividades (id) ON DELETE CASCADE,
    evidencia_id uuid NOT NULL UNIQUE REFERENCES evidencias_atividade (id) ON DELETE CASCADE,
    created_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (convocacao_id, evidencia_id)
);

CREATE INDEX fotos_pose_usuario ON fotos_pose (convocacao_id, usuario_id);

-- "A pose vale?": o voto de quem revisa o treino, depois de reagir. O voto não muda.
CREATE TABLE votos_pose (
    evidencia_id uuid NOT NULL REFERENCES fotos_pose (evidencia_id) ON DELETE CASCADE,
    usuario_id uuid NOT NULL REFERENCES usuarios (id),
    vale boolean NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (evidencia_id, usuario_id)
);

-- A melhor pose: um voto por membro do grupo, que pode mudar enquanto a votação está aberta.
CREATE TABLE votos_melhor_pose (
    convocacao_id uuid NOT NULL REFERENCES convocacoes (id),
    usuario_id uuid NOT NULL REFERENCES usuarios (id),
    evidencia_id uuid NOT NULL REFERENCES fotos_pose (evidencia_id) ON DELETE CASCADE,
    created_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (convocacao_id, usuario_id)
);
