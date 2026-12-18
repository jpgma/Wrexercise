-- Descanso (ADR 0104): cobre um dia sem treino numa sequência de 3 ou mais dias seguidos. Comprado na Loja ou
-- ganho nos marcos de 7 e 30 dias seguidos verificados (de graça, uma vez por marco). O uso é calculado na
-- leitura, como a FADIGA: nada além da obtenção fica gravado.
CREATE TABLE descansos (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    usuario_id uuid NOT NULL REFERENCES usuarios (id),
    origem text NOT NULL CHECK (origem IN ('Compra', 'Marco7', 'Marco30')),
    preco integer NOT NULL CHECK (preco >= 0),
    created_at timestamptz NOT NULL DEFAULT now(),
    CHECK ((origem = 'Compra') = (preco > 0))
);

CREATE INDEX descansos_usuario_idx ON descansos (usuario_id);

-- Cada marco dá um Descanso só uma vez por pessoa.
CREATE UNIQUE INDEX descansos_marco_unico ON descansos (usuario_id, origem) WHERE origem <> 'Compra';
