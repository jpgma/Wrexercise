import {
  formatarDuracao,
  tipoAtividadeLabels,
  type TipoAtividade,
} from "@/features/atividades";
import { getRotuloMeta } from "@/features/desafios";
import { getAlvoDoTipo, getAlvoProprio, primeiroNome } from "./textosCartas";
import type { CodigoCarta, Jogada } from "./useCartas";

/** O treino que a pessoa está preenchendo no formulário. */
type TreinoPrevisto = {
  tipo: string | undefined;
  inicio: Date;
  duracaoSegundos: number;
  /**
   * Um treino ao vivo que termina agora: se começou antes de a carta chegar, estava em andamento
   * quando ela chegou e vale como treino de antes do aceite (decisão 0096).
   */
  aoTerminar?: boolean;
};

/** `falha`: postar esse treino faz a carta falhar, com FADIGA (decisão 0075). */
export type AvisoCarta = { cumpre: boolean; falha: boolean; texto: string };

/**
 * O alvo de duração da carta para o tipo do treino (decisão 0097), por extenso: "50 min de Yoga" ou,
 * sem mínimo próprio do tipo, "1h 20min".
 */
function descreverAlvo(jogada: Jogada, tipo: string | undefined) {
  const segundos = getAlvoDoTipo(jogada, tipo);
  if (!segundos) return null;
  const proprio = getAlvoProprio(jogada.alvosPorTipo, tipo);
  return {
    segundos,
    texto: proprio
      ? `${formatarDuracao(segundos)} de ${getRotuloMeta(proprio)}`
      : formatarDuracao(segundos),
  };
}

/** O treino termina até as 08:00 do dia em que começou (decisão 0075). */
function terminaAte8(treino: TreinoPrevisto): boolean {
  const limite = new Date(treino.inicio);
  limite.setHours(8, 0, 0, 0);
  return (
    treino.inicio.getTime() + treino.duracaoSegundos * 1000 <= limite.getTime()
  );
}

/** O treino termina até a meia-noite do dia em que começou (decisão 0102). */
function terminaAteMeiaNoite(treino: TreinoPrevisto): boolean {
  const limite = new Date(treino.inicio);
  limite.setHours(24, 0, 0, 0);
  return (
    treino.inicio.getTime() + treino.duracaoSegundos * 1000 <= limite.getTime()
  );
}

/**
 * Por que o treino está fora da janela da carta (decisão 0086), ou `null` se está dentro. A ANTES
 * DAS 8 só olha treinos que começam antes das 8h, a DEPOIS DAS 18, treinos que começam a partir das
 * 18h, e a FIM DE SEMANA, treinos no sábado ou no domingo. Na Fusão, o treino precisa estar na
 * janela das duas cartas.
 */
function getForaDaJanela(
  codigos: CodigoCarta[],
  treino: TreinoPrevisto,
): string | null {
  if (codigos.includes("AntesDas8") && treino.inicio.getHours() >= 8)
    return "começa depois das 8h";
  if (codigos.includes("DepoisDas18") && treino.inicio.getHours() < 18)
    return "começa antes das 18h";
  const dia = treino.inicio.getDay();
  if (codigos.includes("FimDeSemana") && dia !== 0 && dia !== 6)
    return "não é no fim de semana";
  return null;
}

/**
 * Se o treino do formulário cumpre uma carta aceita, e por que não. É só uma orientação antes de
 * postar: repete em poucas linhas a regra de `SituacaoJogada.cs` e usa o fuso do aparelho, e não o
 * do grupo. Quem decide é o servidor, depois que o treino é verificado.
 *
 * Só o próximo treino depois do aceite vale (decisão 0075): um treino no prazo que não cumpre faz a
 * carta falhar. Um treino que começou depois que a carta chegou e antes do aceite conta se cumpre e
 * nunca faz falhar (decisão 0076), e também o treino ao vivo que já estava em andamento quando ela
 * chegou (decisão 0096). Um treino fora do prazo ou fora da janela da carta (decisão 0086)
 * não conta e não faz falhar.
 */
export function getAvisoCarta(
  jogada: Jogada,
  treino: TreinoPrevisto,
): AvisoCarta | null {
  const codigos: CodigoCarta[] = [jogada.objetivo];
  if (jogada.cartaFusao) codigos.push(jogada.cartaFusao.codigo);
  // Sem tipo escolhido ainda não dá para falar da VARIEDADE nem da VOCÊ VAI DE….
  if (
    (codigos.includes("Variedade") || codigos.includes("VoceVaiDe")) &&
    !treino.tipo
  )
    return null;

  const nome = primeiroNome(jogada.remetenteNome);
  const inicio = treino.inicio.getTime();
  const emAndamentoNaChegada =
    treino.aoTerminar === true && inicio < Date.parse(jogada.enviadaEm);
  const antesDoAceite =
    emAndamentoNaChegada ||
    (jogada.respondidaEm !== null && inicio < Date.parse(jogada.respondidaEm));
  const naoCumpre = (motivo: string): AvisoCarta =>
    antesDoAceite
      ? {
          cumpre: false,
          falha: false,
          texto: `Não conta pra carta de ${nome}: é de antes do aceite e ${motivo}.`,
        }
      : {
          cumpre: false,
          falha: true,
          texto: `Não cumpre a carta de ${nome}: ${motivo}. Postando, a carta falha e você fica com FADIGA.`,
        };

  if (
    Number.isNaN(inicio) ||
    (inicio < Date.parse(jogada.enviadaEm) && !emAndamentoNaChegada) ||
    inicio > Date.parse(jogada.expiraEm)
  )
    return {
      cumpre: false,
      falha: false,
      texto: `Não conta pra carta de ${nome}: está fora do prazo.`,
    };
  const foraDaJanela = antesDoAceite ? null : getForaDaJanela(codigos, treino);
  if (foraDaJanela)
    return {
      cumpre: false,
      falha: false,
      texto: `Não conta pra carta de ${nome}: ${foraDaJanela}. A carta continua valendo.`,
    };
  if (
    codigos.includes("Variedade") &&
    jogada.tipoEvitar &&
    treino.tipo === jogada.tipoEvitar
  )
    return naoCumpre(
      `é ${tipoAtividadeLabels[jogada.tipoEvitar as TipoAtividade] ?? jogada.tipoEvitar}`,
    );
  if (
    codigos.includes("VoceVaiDe") &&
    jogada.tipoAtividade &&
    treino.tipo !== jogada.tipoAtividade
  )
    return naoCumpre(
      `não é ${tipoAtividadeLabels[jogada.tipoAtividade as TipoAtividade] ?? jogada.tipoAtividade}`,
    );
  if (
    codigos.includes("FimDeSemana") &&
    treino.inicio.getDay() !== 0 &&
    treino.inicio.getDay() !== 6
  )
    return naoCumpre("não é no fim de semana");
  if (codigos.includes("AntesDas8") && !terminaAte8(treino))
    return naoCumpre("não termina até as 8h");
  if (codigos.includes("DepoisDas18") && !terminaAteMeiaNoite(treino))
    return naoCumpre("não termina até a meia-noite");

  const alvo = descreverAlvo(jogada, treino.tipo);
  if (alvo && treino.duracaoSegundos < alvo.segundos) {
    // Na Fusão vale só este treino; fora dela, o servidor soma os treinos do dia dele, cada um na
    // proporção do alvo do tipo dele.
    return jogada.cartaFusao
      ? naoCumpre(`precisa de ${alvo.texto} ou mais`)
      : {
          cumpre: true,
          falha: false,
          texto: `Conta pra carta de ${nome}: até o fim desse dia, os treinos precisam somar ${alvo.texto}.`,
        };
  }
  return {
    cumpre: true,
    falha: false,
    texto: antesDoAceite
      ? `Esse treino é de antes do aceite e cumpre a carta de ${nome}.`
      : `Esse treino cumpre a carta de ${nome}.`,
  };
}

/**
 * O aviso ao começar um treino ao vivo (decisão 0078), quando a duração ainda não existe. Com a menor
 * duração possível (1 minuto), o que já falha agora falha de qualquer jeito: o tipo, o dia, ou passar
 * das 8h. O que depende da duração vira um lembrete do que fazer, e não um "cumpre".
 */
export function getAvisoCartaAoComecar(
  jogada: Jogada,
  treino: Omit<TreinoPrevisto, "duracaoSegundos">,
): AvisoCarta | null {
  const aviso = getAvisoCarta(jogada, { ...treino, duracaoSegundos: 60 });
  if (!aviso) return null;
  if (aviso.falha) {
    return {
      ...aviso,
      texto: aviso.texto.replace("Postando,", "Terminando esse treino,"),
    };
  }
  if (!aviso.cumpre) return aviso;

  const nome = primeiroNome(jogada.remetenteNome);
  const codigos: CodigoCarta[] = [jogada.objetivo];
  if (jogada.cartaFusao) codigos.push(jogada.cartaFusao.codigo);
  const lembretes: string[] = [];
  if (codigos.includes("AntesDas8")) lembretes.push("termine até as 8h");
  if (codigos.includes("DepoisDas18"))
    lembretes.push("termine até a meia-noite");
  const alvo = descreverAlvo(jogada, treino.tipo);
  if (alvo) {
    lembretes.push(
      jogada.cartaFusao
        ? `treine ${alvo.texto} ou mais`
        : `até o fim do dia, os treinos precisam somar ${alvo.texto}`,
    );
  }
  return {
    cumpre: true,
    falha: false,
    texto:
      lembretes.length > 0
        ? `Esse treino vale pra carta de ${nome}: ${lembretes.join(" e ")}.`
        : `Esse treino vale pra carta de ${nome}.`,
  };
}
