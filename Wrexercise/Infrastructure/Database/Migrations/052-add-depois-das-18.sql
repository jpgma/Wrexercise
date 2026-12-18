-- DEPOIS DAS 18 (ADR 0102): a Provocação que pede um treino que comece a partir das 18h e termine até a meia-noite.
ALTER TABLE cartas DROP CONSTRAINT cartas_codigo_check;
ALTER TABLE cartas ADD CONSTRAINT cartas_codigo_check CHECK (codigo IN (
    'Mais10Min', 'Mais20Min', 'Variedade', 'FimDeSemana', 'AntesDas8', 'DepoisDas18', 'VoceVaiDe',
    'DesafioDuplo', 'Aposta', 'PrazoExtra', 'MudancaDePlanos', 'Contraproposta',
    'TodoMundo', 'ImitaEu'));

-- A MUDANÇA DE PLANOS pode trocar o objetivo pela DEPOIS DAS 18.
ALTER TABLE jogadas DROP CONSTRAINT jogadas_codigo_objetivo_check;
ALTER TABLE jogadas ADD CONSTRAINT jogadas_codigo_objetivo_check CHECK (codigo_objetivo IN (
    'Mais10Min', 'Mais20Min', 'Variedade', 'FimDeSemana', 'AntesDas8', 'DepoisDas18'));
