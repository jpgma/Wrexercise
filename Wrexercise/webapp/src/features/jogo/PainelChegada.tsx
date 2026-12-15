import {
  tipoAtividadeLabels,
  useTreinoAtual,
  type TreinoAtual,
} from "@/features/atividades";
import { CabecalhoJogada, getTitulo } from "./MesaJogadas";
import { PainelResposta, type RespostaEnviada } from "./RespostaCarta";
import { primeiroNome } from "./textosCartas";
import type { Jogada } from "./useCartas";

/** O aviso do aceite sem Resposta: aqui o título já diz "Carta aceita", e o texto apresenta o objetivo. */
const avisoAceite = "Carta aceita. Bora treinar!";

/**
 * Para onde a pessoa vai depois da Chegada: registrar o treino, seguir para onde estava, ou deixar a
 * resposta para depois do treino (decisão 0086).
 */
export type DestinoChegada = "treino" | "depois" | "adiada";

/**
 * O treino ao vivo da pessoa, neste grupo, que já estava em andamento quando a carta chegou: ele vale
 * como treino de antes do aceite e pode cumprir a carta (decisão 0096).
 */
function getTreinoNaChegada(
  treino: TreinoAtual | null | undefined,
  jogada: Jogada | undefined,
  grupoId: string,
): TreinoAtual | null {
  if (!treino || !jogada || treino.grupoId !== grupoId) return null;
  return Date.parse(treino.startedAt) < Date.parse(jogada.enviadaEm)
    ? treino
    : null;
}

/**
 * A resposta nasce embaixo da praça: num celular baixo, "Aceitar" e "Recusar" ficavam fora da tela.
 * Depois de a carta crescer, a tela rola o mínimo para o painel caber inteiro.
 */
const mostrarInteiro = (painel: HTMLElement | null) => {
  if (!painel) return;
  const reduzir = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  window.setTimeout(
    () =>
      painel.scrollIntoView({
        behavior: reduzir ? "auto" : "smooth",
        block: "nearest",
      }),
    reduzir ? 0 : 450,
  );
};

/**
 * O painel da Chegada, embaixo da praça, no lugar da Mão (decisão 0076). Enquanto a carta voa, fica
 * vazio; depois, a carta cresce até virar a resposta, sem botão de fechar. Respondida, diz o que
 * aconteceu e oferece registrar o treino.
 */
export function PainelChegada({
  jogada,
  carregando,
  grupoId,
  chegando,
  reduzido,
  respondida,
  onRespondida,
  onConcluir,
}: {
  jogada: Jogada | undefined;
  /** As Jogadas do grupo ainda não chegaram. */
  carregando: boolean;
  grupoId: string;
  /** A carta ainda está voando: a resposta espera o impacto. */
  chegando: boolean;
  reduzido: boolean;
  respondida: RespostaEnviada | null;
  onRespondida: (resposta: RespostaEnviada) => void;
  onConcluir: (destino: DestinoChegada) => void;
}) {
  const treinoAtual = useTreinoAtual();
  const aoVivo = getTreinoNaChegada(treinoAtual.data, jogada, grupoId);
  const tipoAoVivo = aoVivo ? tipoAtividadeLabels[aoVivo.tipo] : "";

  if (chegando) {
    return (
      <p className="mt-3 text-center text-sm text-muted" aria-hidden="true">
        Toque na praça para pular.
      </p>
    );
  }

  if (respondida) {
    const cumprida =
      jogada?.situacao === "Concluida" ||
      jogada?.situacao === "AguardandoVerificacao";
    const nome = jogada ? primeiroNome(jogada.remetenteNome) : "";
    return (
      <section
        aria-live="polite"
        className="card mt-3 p-4 animate-fade-in"
        aria-label="Carta respondida"
      >
        <p className="font-display text-xl leading-tight uppercase">
          {!respondida.aceitou
            ? "Carta recusada"
            : cumprida
              ? "Carta cumprida!"
              : "Carta aceita"}
        </p>
        <p className="mt-1 text-sm text-muted">
          {respondida.aceitou && cumprida
            ? jogada?.situacao === "Concluida"
              ? `Seu treino já cumpriu a carta de ${nome}!`
              : `Seu treino já cumpre a carta de ${nome}. Falta só a verificação.`
            : respondida.aceitou && aoVivo
              ? `Seu treino ao vivo de ${tipoAoVivo} vale pra carta de ${nome}. Termine cumprindo o objetivo e ela é sua.`
              : respondida.aviso === avisoAceite
                ? "Bora treinar! Agora é cumprir:"
                : respondida.aviso}
        </p>
        {/* Aceita e ainda por cumprir: o objetivo e o prazo ficam à vista, para a pessoa sair daqui sabendo o que treinar. */}
        {respondida.aceitou && !cumprida && !aoVivo && jogada && (
          <div className="mt-3 rounded-lg bg-surface-muted p-3">
            <CabecalhoJogada jogada={jogada} />
          </div>
        )}
        {respondida.aceitou && !cumprida && aoVivo ? (
          <button
            type="button"
            className="btn-primary mt-4 h-12 w-full"
            onClick={() => onConcluir("depois")}
          >
            Continuar treino
          </button>
        ) : respondida.aceitou && !cumprida ? (
          <div className="mt-4 grid gap-2">
            <button
              type="button"
              className="btn-primary h-12 w-full"
              onClick={() => onConcluir("treino")}
            >
              Registrar treino
            </button>
            <button
              type="button"
              className="btn-ghost min-h-11 w-full"
              onClick={() => onConcluir("depois")}
            >
              Depois
            </button>
          </div>
        ) : (
          <button
            type="button"
            className="btn-primary mt-4 h-12 w-full"
            onClick={() => onConcluir("depois")}
          >
            {respondida.aceitou ? "Continuar" : "Entendi"}
          </button>
        )}
      </section>
    );
  }

  if (carregando) return null;

  if (!jogada || !(jogada.recebida && jogada.situacao === "Enviada")) {
    return (
      <section role="alert" className="card mt-3 p-4">
        <p className="text-sm">Essa carta expirou ou já foi respondida.</p>
        <button
          type="button"
          className="btn-primary mt-3 h-12 w-full"
          onClick={() => onConcluir("depois")}
        >
          Entendi
        </button>
      </section>
    );
  }

  return (
    <section
      ref={mostrarInteiro}
      aria-labelledby="chegada-titulo"
      className={`card-sticker mt-3 scroll-mb-4 p-4 ${reduzido ? "" : "carta-cresce"}`}
    >
      <h2
        id="chegada-titulo"
        className="mb-3 font-display text-xl leading-tight uppercase"
      >
        {getTitulo(jogada)}!
      </h2>
      <CabecalhoJogada jogada={jogada} />
      {aoVivo ? (
        <p className="chip chip-game mt-3 w-full justify-start whitespace-normal">
          Seu treino ao vivo de {tipoAoVivo} já vale pra essa carta: se ele
          cumprir, ela é sua.
        </p>
      ) : null}
      <PainelResposta
        jogada={jogada}
        grupoId={grupoId}
        onRespondida={onRespondida}
        onEncerrada={() => onConcluir("depois")}
      />
      <button
        type="button"
        className="btn-ghost mt-3 min-h-11 w-full text-sm"
        onClick={() => onConcluir("adiada")}
      >
        Responder depois do treino
      </button>
      <p className="mt-1 text-center text-xs text-muted">
        {aoVivo
          ? "O treino que você já começou não faz a carta falhar. O prazo não muda."
          : "Dá pra começar um treino ao vivo agora: ele não faz a carta falhar. O prazo não muda."}
      </p>
    </section>
  );
}
