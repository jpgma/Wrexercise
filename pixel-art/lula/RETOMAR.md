# Avatar do Lula: como retomar

Folha de avatar do Lula em 8 direções, no mesmo fluxo do `pixel-art/fillype/`, com uma diferença:
além do `.aseprite` no formato do Jogo, guardamos um `.aseprite` na resolução original das imagens
geradas no ChatGPT, para poder aumentar o avatar depois sem gerar tudo de novo. O trabalho parou na
**escolha do design**: nenhuma rotação nem animação foi gerada. Apague este arquivo quando a folha
ficar completa.

## Situação (2026-12-04)

O ChatGPT gerou 4 opções de frente (sul), todas de camisa vermelha, com o mesmo rosto. As imagens
(1024×1536, magenta) estão em `opcoes/`:

| Opção | Roupa | Arquivo |
|---|---|---|
| 1 | Camisa vermelha de botão, manga curta e gola aberta; calça social azul-marinho; sapato preto | `opcao-1.png` |
| 2 | Camiseta esportiva vermelha; bermuda azul-marinho; meia e tênis brancos | `opcao-2.png` |
| 3 | Camisa vermelha de manga comprida dobrada até o cotovelo; jeans escuro; sapato marrom | `opcao-3.png` |
| 4 | Polo esportiva vermelha com gola branca; calça de agasalho azul-marinho com listra branca; tênis branco | `opcao-4.png` |

Os prompts estão em `prompts/opcoes.json` (`passo1` para a opção 1, `passoN` para as outras), com o
link da conversa. As fotos do Lula não entram no git.

## Próximos passos

1. O mantenedor escolhe a opção.
2. Na mesma conversa do ChatGPT, peça a rotação em 8 direções da opção escolhida com o `passo2` do
   `pixel-art/vitor/prompts/opcoes.json` (o mesmo layout 4×2 do base), mantendo o rosto.
3. Crie a estrutura copiando de `pixel-art/fillype/` os scripts, o `.gitignore` e
   `prompts/chatgpt.json`, trocando `fillype`/`Fillype`/`fil-` por `lula`/`Lula`/`lul-`; a rotação
   vai em `fonte/base.png`. Recalibre a `PALETA` de `comum.py` e os `EXTRAS` de `reducao.py`.
4. Gere as 132 folhas e rode `conferir.py`, `montar.py` e `build.py`, como no Fillype.
5. **Alta resolução:** faça um `montar_hd.py` que monte `saida/lula-hd.aseprite` com as mesmas tags
   e quadros do `lula.aseprite`, mas com os quadros recortados das folhas do ChatGPT sem reduzir:
   cada célula vira um quadro de tamanho fixo (o maior recorte de todas as folhas, com os pés na
   mesma linha e o mesmo alinhamento horizontal que o `reducao.py` calcula, multiplicado pela
   escala), fundo transparente no lugar do magenta. Como as folhas ficam fora do git, versione o
   `lula-hd.aseprite`: é a única cópia da arte grande.
6. Com as duas folhas completas, apague este arquivo e `opcoes/`.
