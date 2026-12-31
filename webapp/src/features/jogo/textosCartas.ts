import {
  formatarDuracao,
  tipoAtividadeLabels,
  type TipoAtividade,
} from "@/features/atividades";
import { getRotuloMeta } from "@/features/desafios";
import type {
  AlvoPorTipo,
  Carta,
  CodigoCarta,
  CodigoProvocacao,
  Jogada,
  PreviaJogada,
  SituacaoJogada,
} from "./useCartas";

/** O objetivo em poucas palavras, para escolher a troca da MUDANÇA DE PLANOS. */
export const objetivoCurto: Record<CodigoProvocacao, string> = {
  Mais10Min: "Dia com 10 min a mais",
  Mais20Min: "Dia com 20 min a mais",
  Variedade: "Treino de outro tipo",
  FimDeSemana: "Treino no fim de semana",
  AntesDas8: "Treino antes das 8h",
  DepoisDas18: "Treino depois das 18h",
  VoceVaiDe: "Treino do tipo escolhido",
};

/** O nome do tipo de treino, como a interface o mostra ("Natação"). */
function getNomeTipo(tipo: string): string {
  return tipoAtividadeLabels[tipo as TipoAtividade] ?? tipo;
}

/** O bônus de quem cumpre uma Fusão, em % da soma dos preços (`CatalogoCartas.BonusFusaoPorCento`). */
const BonusFusaoPorCento = 20;

/**
 * Duas Provocações diferentes podem ser jogadas juntas, numa Fusão (decisão 0070). VOCÊ VAI DE… e
 * VARIEDADE se contradizem e não se fundem (decisão 0093); ANTES DAS 8 e DEPOIS DAS 18 também não
 * (decisão 0102).
 */
export function podeFundir(a: Carta, b: Carta): boolean {
  const par = [a.codigo, b.codigo];
  return (
    a.tipo === "Provocacao" &&
    b.tipo === "Provocacao" &&
    a.codigo !== b.codigo &&
    !(par.includes("VoceVaiDe") && par.includes("Variedade")) &&
    !(par.includes("AntesDas8") && par.includes("DepoisDas18"))
  );
}

/** A Jogada pede um tipo escolhido: tem a VOCÊ VAI DE…, sozinha ou numa Fusão (decisão 0093). */
export function exigeTipo(codigos: CodigoCarta[]): boolean {
  return codigos.includes("VoceVaiDe");
}

/** O que quem cumpre uma Fusão ganha: a soma das duas cartas mais o bônus. O servidor confirma. */
function getPremioFusao(a: Carta, b: Carta): number {
  const soma = a.preco + b.preco;
  return soma + Math.floor((soma * BonusFusaoPorCento) / 100);
}

const minutosExtras: Partial<Record<CodigoCarta, number>> = {
  Mais10Min: 10,
  Mais20Min: 20,
};

/**
 * As partes do objetivo de uma Fusão, sempre na mesma ordem: o tipo escolhido, duração, tipo a
 * evitar, dia e hora.
 */
function partesDaFusao(
  codigos: CodigoCarta[],
  textos: {
    escolhido: string;
    duracao: string | null;
    tipo: string;
    dia: string;
    hora: string;
    noite: string;
  },
): string[] {
  const partes: string[] = [];
  if (codigos.includes("VoceVaiDe")) partes.push(textos.escolhido);
  if (textos.duracao) partes.push(textos.duracao);
  if (codigos.includes("Variedade")) partes.push(textos.tipo);
  if (codigos.includes("FimDeSemana")) partes.push(textos.dia);
  if (codigos.includes("AntesDas8")) partes.push(textos.hora);
  if (codigos.includes("DepoisDas18")) partes.push(textos.noite);
  return partes;
}

/** O efeito de fundir duas cartas da Mão, antes de jogar: o objetivo ainda não foi fixado. */
export function getEfeitoFusao(a: Carta, b: Carta): string {
  const minutos =
    (minutosExtras[a.codigo] ?? 0) + (minutosExtras[b.codigo] ?? 0);
  // Curto: a linha da Mão tem só duas linhas, e o prêmio vem primeiro.
  const partes = partesDaFusao([a.codigo, b.codigo], {
    escolhido: "do tipo que você escolher",
    duracao: minutos > 0 ? `com +${minutos} min` : null,
    tipo: "de outro tipo",
    dia: "no fim de semana",
    hora: "terminado até as 8h",
    noite: "depois das 18h, até a meia-noite",
  });
  return `FUSÃO · ${getPremioFusao(a, b)} EN: um mesmo treino ${partes.join(" e ")}.`;
}

/** O que define um objetivo: os códigos e o que o servidor fixa no envio ou no aceite. */
type DadosObjetivo = {
  objetivo: CodigoProvocacao;
  fusao: CodigoCarta | null;
  duracaoAlvoSegundos: number | null;
  alvosPorTipo: AlvoPorTipo[];
  tipoEvitar: string | null;
  tipoAtividade: string | null;
};

type AlvosDaCarta = Pick<DadosObjetivo, "duracaoAlvoSegundos" | "alvosPorTipo">;

/** O alvo próprio de um tipo de treino (decisão 0097), ou `undefined` quando vale o alvo geral. */
export function getAlvoProprio(
  alvos: AlvoPorTipo[],
  tipo: string | null | undefined,
): AlvoPorTipo | undefined {
  return alvos.find((a) => a.tipos.includes(tipo as TipoAtividade));
}

/** A duração que a carta pede de um treino deste tipo: o alvo próprio do tipo ou o geral. */
export function getAlvoDoTipo(
  dados: AlvosDaCarta,
  tipo: string | null | undefined,
): number | null {
  return (
    getAlvoProprio(dados.alvosPorTipo, tipo)?.duracaoAlvoSegundos ??
    dados.duracaoAlvoSegundos
  );
}

/**
 * A duração por extenso: "1h 20min ou mais (Yoga: 50 min)". Com o tipo já escolhido pela VOCÊ VAI
 * DE…, só o alvo dele.
 */
function descreverDuracao(dados: DadosObjetivo): string | null {
  if (!dados.duracaoAlvoSegundos) return null;
  if (dados.tipoAtividade) {
    const alvo = getAlvoDoTipo(dados, dados.tipoAtividade);
    return `${formatarDuracao(alvo ?? dados.duracaoAlvoSegundos)} ou mais`;
  }
  const proprios = dados.alvosPorTipo
    .map(
      (a) => `${getRotuloMeta(a)}: ${formatarDuracao(a.duracaoAlvoSegundos)}`,
    )
    .join(", ");
  const geral = `${formatarDuracao(dados.duracaoAlvoSegundos)} ou mais`;
  return proprios ? `${geral} (${proprios})` : geral;
}

/** O objetivo por extenso, igual para a Jogada e para a prévia antes do arremesso. */
function getObjetivoDe(dados: DadosObjetivo): string {
  const outroTipo = dados.tipoEvitar
    ? `que não seja ${tipoAtividadeLabels[dados.tipoEvitar as TipoAtividade] ?? dados.tipoEvitar}`
    : "de qualquer tipo";
  const escolhido = dados.tipoAtividade
    ? `de ${getNomeTipo(dados.tipoAtividade)}`
    : "do tipo escolhido";
  const duracao = descreverDuracao(dados);
  if (dados.fusao) {
    const partes = partesDaFusao([dados.objetivo, dados.fusao], {
      escolhido,
      duracao: duracao ? `de ${duracao}` : null,
      tipo: outroTipo,
      dia: "no sábado ou no domingo",
      hora: "que termine até as 8h",
      noite: "que comece depois das 18h e termine até a meia-noite",
    });
    return `Um mesmo treino ${partes.join(" e ")}`;
  }
  switch (dados.objetivo) {
    case "Mais10Min":
    case "Mais20Min":
      return duracao
        ? `Somar ${duracao.replace(" ou mais", " ou mais num mesmo dia")}`
        : objetivoCurto[dados.objetivo];
    case "Variedade":
      return `Um treino ${outroTipo}`;
    case "FimDeSemana":
      return "Um treino no sábado ou no domingo";
    case "AntesDas8":
      return "Um treino que termine até as 8h";
    case "DepoisDas18":
      return "Um treino que comece depois das 18h e termine até a meia-noite";
    case "VoceVaiDe":
      return `Um treino ${escolhido}`;
  }
}

/** O objetivo de uma Jogada, já com o que foi fixado no envio ou no aceite. */
export function getObjetivo(jogada: Jogada): string {
  return getObjetivoDe({
    objetivo: jogada.objetivo,
    fusao: jogada.cartaFusao?.codigo ?? null,
    duracaoAlvoSegundos: jogada.duracaoAlvoSegundos,
    alvosPorTipo: jogada.alvosPorTipo,
    tipoEvitar: jogada.tipoEvitar,
    tipoAtividade: jogada.tipoAtividade,
  });
}

/** O objetivo no meio de uma frase: "treino que não seja Ciclismo". */
export function getObjetivoCurto(jogada: Jogada): string {
  const texto = getObjetivo(jogada).replace(/^Um /, "");
  return texto.charAt(0).toLowerCase() + texto.slice(1);
}

/**
 * Qual treino decide a carta (decisões 0075 e 0086): o próximo depois do aceite, dentro da janela da
 * carta. Fora da janela, o treino não conta e não faz falhar.
 */
export function getVez(codigos: CodigoCarta[]): string {
  const cedo = codigos.includes("AntesDas8");
  const noite = codigos.includes("DepoisDas18");
  const fimDeSemana = codigos.includes("FimDeSemana");
  if (cedo && fimDeSemana)
    return "o próximo treino no sábado ou no domingo que começar antes das 8h";
  if (noite && fimDeSemana)
    return "o próximo treino no sábado ou no domingo que começar depois das 18h";
  if (cedo) return "o próximo treino que começar antes das 8h";
  if (noite) return "o próximo treino que começar depois das 18h";
  if (fimDeSemana) return "o próximo treino no sábado ou no domingo";
  return "o próximo treino";
}

/** Os códigos de uma Jogada: a carta e, na Fusão, a segunda. */
export function getCodigos(jogada: Jogada): CodigoCarta[] {
  return jogada.cartaFusao
    ? [jogada.objetivo, jogada.cartaFusao.codigo]
    : [jogada.objetivo];
}

/** Quem enviou recebe metade do preço de volta se a carta não for cumprida (decisão 0087). */
function getDevolucao(precos: number[]): number {
  return Math.floor(precos.reduce((soma, preco) => soma + preco, 0) / 2);
}

/**
 * O que a carta vai pedir ao colega, antes do arremesso, com o que cada um ganha e o prazo. Repete o
 * nome em vez de um pronome: o aplicativo não sabe o gênero de ninguém.
 */
export function getPrevia(
  nome: string,
  carta: Carta,
  fusao: Carta | undefined,
  previa: PreviaJogada,
  tipoAtividade?: string,
): string {
  const objetivo = getObjetivoDe({
    objetivo: carta.codigo as CodigoProvocacao,
    fusao: fusao?.codigo ?? null,
    duracaoAlvoSegundos: previa.duracaoAlvoSegundos,
    alvosPorTipo: previa.alvosPorTipo,
    tipoEvitar: previa.tipoEvitar,
    tipoAtividade: tipoAtividade ?? null,
  });
  const pedido = objetivo.startsWith("Um ")
    ? `de um ${objetivo.slice(3)}`
    : objetivo.charAt(0).toLowerCase() + objetivo.slice(1);
  const codigos = fusao ? [carta.codigo, fusao.codigo] : [carta.codigo];
  const devolucao = getDevolucao(
    fusao ? [carta.preco, fusao.preco] : [carta.preco],
  );
  return `${fusao ? "FUSÃO: " : ""}${nome} vai precisar ${pedido}. Vale ${getVez(codigos)} depois do aceite. Se cumprir: ${nome} +${previa.recompensaDestinatario} EN, você +${previa.recompensaRemetente} EN · até ${formatarPrazoCurto(previa.expiraEm)}. Se não, você recebe +${devolucao} EN de volta.`;
}

/** A linha da Mão com uma carta escolhida e ainda sem prévia: o nome, que a carta pequena não mostra, e o efeito. */
export function getEfeitoComNome(carta: Carta): string {
  return `${carta.nome} · ${carta.efeito}`;
}

const formatadorDia = new Intl.DateTimeFormat("pt-BR", { weekday: "short" });

/**
 * O dia em que o prazo acaba, abreviado ("qui"). Um prazo à meia-noite é o fim do dia anterior: o
 * FIM DE SEMANA acaba no domingo, e não na segunda.
 */
export function formatarDiaDoPrazo(iso: string): string {
  const fim = new Date(iso);
  const meiaNoite = fim.getHours() === 0 && fim.getMinutes() === 0;
  return formatadorDia
    .format(meiaNoite ? new Date(fim.getTime() - 60_000) : fim)
    .replace(".", "");
}

/** O prazo em poucas letras: "qui, 20h", "qui, 20h30" ou "fim de dom". */
export function formatarPrazoCurto(iso: string): string {
  const fim = new Date(iso);
  const dia = formatarDiaDoPrazo(iso);
  if (fim.getHours() === 0 && fim.getMinutes() === 0) return `fim de ${dia}`;
  const minutos = fim.getMinutes();
  return `${dia}, ${fim.getHours()}h${minutos ? String(minutos).padStart(2, "0") : ""}`;
}

const formatadorPrazo = new Intl.DateTimeFormat("pt-BR", {
  weekday: "short",
  day: "numeric",
  month: "short",
  hour: "2-digit",
  minute: "2-digit",
});

export function formatarPrazo(iso: string): string {
  return formatadorPrazo.format(new Date(iso));
}

/** O nome da carta de uma Jogada; na Fusão, o das duas. */
export function getNomeJogada(jogada: Jogada): string {
  return jogada.cartaFusao
    ? `${jogada.carta.nome} + ${jogada.cartaFusao.nome}`
    : jogada.carta.nome;
}

export function primeiroNome(nome: string): string {
  return nome.trim().split(/\s+/)[0] ?? nome;
}

type Chip = { texto: string; classe: string };

/** O selo da situação, do ponto de vista de quem consulta. */
export function getSeloSituacao(
  situacao: SituacaoJogada,
  recebida: boolean,
): Chip {
  switch (situacao) {
    case "Enviada":
      return recebida
        ? { texto: "Responda", classe: "chip-game" }
        : { texto: "Aguardando resposta", classe: "" };
    case "Aceita":
      return { texto: recebida ? "Valendo" : "Aceita", classe: "chip-game" };
    case "AguardandoVerificacao":
      return { texto: "Em verificação", classe: "chip-warning" };
    case "Concluida":
      return { texto: "Concluída", classe: "chip-success" };
    case "Recusada":
      return { texto: "Recusada", classe: "" };
    case "Expirada":
      return { texto: "Expirada", classe: "" };
    case "Falhou":
      return { texto: "Não cumprida", classe: "" };
  }
}

/** Os limites de envio que a Mesa deixa conferir antes do arremesso (`LimitesJogada.cs`). */
const IntervaloMesmaPessoaMs = 24 * 60 * 60 * 1000;
const ativa = (j: Jogada) =>
  j.situacao === "Enviada" || j.situacao === "Aceita";

/**
 * A Revanche (decisão 0089): a última carta de quem vê para o alvo foi recusada, então dá pra mandar
 * outra sem esperar as 24 horas.
 */
export function temRevanche(jogadas: Jogada[], alvoId: string): boolean {
  const ultima = jogadas
    .filter((j) => !j.recebida && j.destinatarioId === alvoId)
    .reduce<Jogada | undefined>(
      (mais, j) =>
        !mais || Date.parse(j.enviadaEm) > Date.parse(mais.enviadaEm)
          ? j
          : mais,
      undefined,
    );
  return ultima?.situacao === "Recusada";
}

/**
 * Por que quem vê não pode jogar uma carta no alvo agora, pelas Jogadas deste grupo, ou `null`. O
 * servidor confere de novo com as Jogadas de todos os grupos: aqui só se evita um arremesso que já
 * se sabe recusado.
 */
export function getBloqueioJogada(
  jogadas: Jogada[],
  alvoId: string,
  nome: string,
  agora: number,
): string | null {
  // Por sentido: uma carta aberta do alvo para quem vê não impede o revide (decisão 0069).
  if (jogadas.some((j) => ativa(j) && j.destinatarioId === alvoId))
    return `Você já tem uma carta aberta com ${nome}.`;
  if (
    !temRevanche(jogadas, alvoId) &&
    jogadas.some(
      (j) =>
        !j.recebida &&
        j.destinatarioId === alvoId &&
        agora - Date.parse(j.enviadaEm) < IntervaloMesmaPessoaMs,
    )
  )
    return `Você já enviou uma carta para ${nome} nas últimas 24 horas.`;
  // Sem teto de cartas abertas (decisão 0100): uma com cada colega.
  return null;
}
