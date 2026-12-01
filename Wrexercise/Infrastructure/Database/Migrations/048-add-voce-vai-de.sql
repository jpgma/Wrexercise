-- VOCÊ VAI DE… e CONTRAPROPOSTA (ADR 0093): quem joga escolhe o tipo do próximo treino de quem recebe, e a
-- CONTRAPROPOSTA troca esse tipo no aceite.
ALTER TABLE cartas DROP CONSTRAINT cartas_codigo_check;
ALTER TABLE cartas ADD CONSTRAINT cartas_codigo_check CHECK (codigo IN (
    'Mais10Min', 'Mais20Min', 'Variedade', 'FimDeSemana', 'AntesDas8', 'VoceVaiDe',
    'DesafioDuplo', 'Aposta', 'PrazoExtra', 'MudancaDePlanos', 'Contraproposta',
    'TodoMundo'));

-- O tipo exigido pela VOCÊ VAI DE…, sozinha ou numa Fusão. Nulo nas outras Jogadas; o código confere quando ele
-- é obrigatório, porque a carta fica em outra tabela.
ALTER TABLE jogadas ADD COLUMN tipo_atividade text CHECK (tipo_atividade IN (
    'Musculacao', 'Corrida', 'Caminhada', 'Ciclismo', 'Natacao', 'Futebol', 'Volei', 'Luta', 'Yoga',
    'Calistenia'));
