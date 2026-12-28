-- seed.bat --reset: volta o grupo do seed ao estado semeado, que não tem Jogadas.
-- Apaga todas as Jogadas do grupo, em andamento ou não; os avisos delas saem em cascata.
-- As Cartas usadas voltam para a Mão, porque o estado da carta é calculado a partir das Jogadas.
-- A Energia ganha com Jogadas concluídas some junto, como no estado semeado.
-- Um só DELETE: a Jogada original e o DESAFIO DUPLO que aponta para ela saem juntos.
DELETE FROM jogadas WHERE grupo_id = '5eed0000-0000-4000-8000-0000000000a0';

-- As Convocações do grupo também saem (ADR 0091): a carta Global volta para a Mão, e a Energia delas some.
-- IMITA EU! (ADR 0094): os votos e as fotos da pose saem antes da Convocação. As fotos continuam como
-- evidência do treino.
DELETE FROM votos_melhor_pose
WHERE convocacao_id IN (SELECT id FROM convocacoes WHERE grupo_id = '5eed0000-0000-4000-8000-0000000000a0');
DELETE FROM fotos_pose
WHERE convocacao_id IN (SELECT id FROM convocacoes WHERE grupo_id = '5eed0000-0000-4000-8000-0000000000a0');
DELETE FROM participantes_convocacao
WHERE convocacao_id IN (SELECT id FROM convocacoes WHERE grupo_id = '5eed0000-0000-4000-8000-0000000000a0');
DELETE FROM convocacoes WHERE grupo_id = '5eed0000-0000-4000-8000-0000000000a0';
