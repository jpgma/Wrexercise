import {
  formatarPrazoCurto,
  getObjetivoCurto,
  primeiroNome,
} from "./textosCartas";
import type { Jogada, Loja } from "./useCartas";

/**
 * A melhor coisa a fazer agora no Jogo, numa frase, para a linha da Mão fora do Foco: responder uma
 * carta, treinar para cumprir uma, jogar, comprar ou treinar para ganhar Energia. `null` quando não
 * há o que sugerir.
 */
export function getProximoPasso(jogadas: Jogada[], loja: Loja): string | null {
  const recebidas = jogadas
    .filter((j) => j.recebida)
    .sort((a, b) => Date.parse(a.expiraEm) - Date.parse(b.expiraEm));

  const esperando = recebidas.find((j) => j.situacao === "Enviada");
  if (esperando)
    return `Responda a carta de ${primeiroNome(esperando.remetenteNome)} até ${formatarPrazoCurto(esperando.expiraEm)}.`;

  // Com uma carta de cada colega (decisão 0100), a frase não escolhe uma: a Mesa mostra todas.
  const aceitas = recebidas.filter((j) => j.situacao === "Aceita");
  if (aceitas.length > 1)
    return `Você tem ${aceitas.length} cartas valendo. Veja na Mesa o que cada uma pede.`;

  const valendo = aceitas[0];
  if (valendo)
    return `Treine pra cumprir a carta de ${primeiroNome(valendo.remetenteNome)}: ${getObjetivoCurto(valendo)}.`;

  const podeJogar = loja.mao.some((c) => c.tipo === "Provocacao");
  if (podeJogar) return "Toque num colega pra jogar uma carta.";

  // A carta Global se joga tocando nela, não num colega (decisão 0091).
  const global = loja.mao.find((c) => c.tipo === "Global");
  if (global)
    return global.codigo === "ImitaEu"
      ? "Toque no IMITA EU! pra fazer a pose."
      : "Toque no TODO MUNDO pra convocar a galera.";

  if (loja.mao.length >= loja.limiteMao) return null;
  const vazia = loja.mao.length === 0 ? "Sua Mão está vazia. " : "";
  const maisBarata = Math.min(...loja.catalogo.map((c) => c.preco));
  return loja.saldo >= maisBarata
    ? `${vazia}Você tem EN pra uma carta. Passe na Loja.`
    : `${vazia}Treine pra ganhar EN e comprar cartas.`;
}
