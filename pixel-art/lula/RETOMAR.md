# Avatar do Lula: como retomar

Folha de avatar do Lula em 8 direções, no mesmo fluxo do `pixel-art/fillype/`, com uma diferença:
além do `.aseprite` no formato do Jogo, guardamos um `.aseprite` na resolução original das imagens
geradas no ChatGPT, para poder aumentar o avatar depois sem gerar tudo de novo. O trabalho parou na
**escolha do design**: nenhuma rotação nem animação foi gerada. Apague este arquivo quando a folha
ficar completa.

## Situação (2026-12-04)

Escolhida a **opção 3** (camisa vermelha de manga comprida dobrada, jeans escuro, sapato marrom;
`escolhida` em `prompts/opcoes.json`). As 4 opções seguem em `opcoes/`.

A rotação em 8 direções já está pronta, na mesma conversa do ChatGPT:

- `passo2`: a rotação, com `base-masculino/saida/referencia-gemini.png` anexada (na conversa do
  Lula a imagem 1 era só o sul). Saiu com blocos de ~7 px (figura de ~42 blocos), e a redução para
  33 px manchava o rosto e os sapatos. Guardada em `fonte/base-passo2.png`.
- `passo3`: o refinamento na grade real de 33 blocos, com a rotação anexada. É o `fonte/base.png`.

Já existem os scripts copiados do Fillype (`fil-` → `lul-`), a `PALETA` do Lula em `comum.py`
(com `cabelo_escuro` para a nuca e `boca`) e as rotações em `saida/rotations/` (`rotacoes.py`).
O oeste reduzido perde o olho, mas não importa: o `montar.py` espelha o leste, o nordeste e o
sudeste. Ainda não foi gerada nenhuma folha de animação, e os `EXTRAS` de `reducao.py` são os do
Fillype.

## Próximos passos

1. ~~Escolher a opção~~, ~~rotação~~ e ~~estrutura~~: feito. Revise os `EXTRAS` de `reducao.py`
   quando as folhas dos objetos chegarem.
2. Gere as referências com `python rotacoes.py` (se `fonte/` sumir, baixe de novo a última imagem
   da conversa para `fonte/base.png`).
3. Gere as 132 folhas e rode `conferir.py`, `montar.py` e `build.py`, como no Fillype.
4. **Alta resolução:** faça um `montar_hd.py` que monte `saida/lula-hd.aseprite` com as mesmas tags
   e quadros do `lula.aseprite`, mas com os quadros recortados das folhas do ChatGPT sem reduzir:
   cada célula vira um quadro de tamanho fixo (o maior recorte de todas as folhas, com os pés na
   mesma linha e o mesmo alinhamento horizontal que o `reducao.py` calcula, multiplicado pela
   escala), fundo transparente no lugar do magenta. Como as folhas ficam fora do git, versione o
   `lula-hd.aseprite`: é a única cópia da arte grande.
5. Com as duas folhas completas, apague este arquivo e `opcoes/`.
