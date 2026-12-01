import { useState } from "react";
import { ApiError, getErrorMessage } from "@/services/api";
import type { TipoAtividade } from "@/features/atividades";
import { CartaJogo } from "./CartaJogo";
import { EscolherTipo } from "./EscolherTipo";
import {
  exigeTipo,
  getCodigos,
  getVez,
  objetivoCurto,
  primeiroNome,
} from "./textosCartas";
import {
  type CartaMao,
  type CodigoProvocacao,
  type CodigoResposta,
  type Jogada,
  type RespostaJogada,
  useLoja,
  useResponderJogada,
} from "./useCartas";
import {
  avisoFadigaAplicada,
  fadigaCargas,
  fadigaTeto,
  marcarFadigaVista,
  useEnergia,
} from "./useEnergia";

const avisoResposta: Record<CodigoResposta, string> = {
  DesafioDuplo: "Carta aceita e devolvida. Agora são dois desafios!",
  Aposta: "Aposta feita. Cumprindo, a recompensa dobra!",
  PrazoExtra: "Carta aceita com 24 horas a mais.",
  MudancaDePlanos: "Objetivo trocado. Bora treinar!",
  Contraproposta: "Treino trocado. Agora é do seu jeito!",
};

/** O que aconteceu ao responder: para a encenação e para o aviso de quem respondeu. */
export type RespostaEnviada = {
  aceitou: boolean;
  /** O texto do aviso: o da Resposta usada, o do aceite ou o da FADIGA. */
  aviso: string;
};

/** Por que uma Resposta da Mão não serve para esta carta, ou `null` se serve. */
function getMotivoBloqueio(carta: CartaMao, jogada: Jogada): string | null {
  switch (carta.codigo) {
    case "DesafioDuplo":
      return jogada.desafioDuplo ? "Já é um desafio devolvido" : null;
    case "MudancaDePlanos":
      if (jogada.objetivosEquivalentes.length > 0) return null;
      return jogada.cartaFusao
        ? "Não vale em fusão"
        : "Sem objetivo do mesmo nível";
    case "Contraproposta":
      return exigeTipo(getCodigos(jogada)) ? null : "Só contra VOCÊ VAI DE…";
    default:
      return null;
  }
}

/** A Resposta foi feita para esta carta: a CONTRAPROPOSTA na VOCÊ VAI DE…, a MUDANÇA DE PLANOS com troca. */
function isContraEstaCarta(carta: CartaMao, jogada: Jogada): boolean {
  return (
    (carta.codigo === "Contraproposta" && exigeTipo(getCodigos(jogada))) ||
    (carta.codigo === "MudancaDePlanos" &&
      jogada.objetivosEquivalentes.length > 0)
  );
}

/**
 * As Respostas da Mão, em cima dos botões de aceitar e recusar, para ninguém esquecer que pode usar
 * uma (decisão 0093). A que serve contra esta carta ganha o selo "Serve aqui!"; as que não servem
 * aparecem apagadas, com o motivo. Escolhida a carta, aparece o que ela pede: o objetivo da
 * MUDANÇA DE PLANOS, o tipo novo da CONTRAPROPOSTA ou, no DESAFIO DUPLO da VOCÊ VAI DE…, o tipo de
 * quem enviou.
 */
function RespostasDaMao({
  jogada,
  pendente,
  cartaId,
  onEscolher,
  onResponder,
}: {
  jogada: Jogada;
  pendente: boolean;
  cartaId: string | undefined;
  onEscolher: (id: string | undefined) => void;
  onResponder: (dados: Omit<RespostaJogada, "id" | "resposta">) => void;
}) {
  const loja = useLoja();
  const [objetivo, setObjetivo] = useState<CodigoProvocacao>();
  const [tipo, setTipo] = useState<TipoAtividade>();

  const respostas = (loja.data?.mao ?? [])
    .filter((c) => c.tipo === "Resposta")
    .map((carta) => ({
      carta,
      bloqueio: getMotivoBloqueio(carta, jogada),
      serve: isContraEstaCarta(carta, jogada),
    }))
    // As que servem contra esta carta primeiro, as que não servem por último.
    .sort(
      (a, b) =>
        Number(b.serve) - Number(a.serve) ||
        Number(a.bloqueio !== null) - Number(b.bloqueio !== null),
    );

  if (!loja.data) return null;
  if (respostas.length === 0) {
    return (
      <p className="mt-3 text-center text-xs text-muted">
        Sem Respostas na mão · elas ficam na Loja pra próxima
      </p>
    );
  }

  const escolhida = respostas.find(
    (r) => r.carta.id === cartaId && r.bloqueio === null,
  )?.carta;
  const tipos = loja.data.tiposEscolhiveis;
  const nomeRemetente = primeiroNome(jogada.remetenteNome);
  const pedeObjetivo = escolhida?.codigo === "MudancaDePlanos";
  const pedeTipo =
    escolhida?.codigo === "Contraproposta" ||
    (escolhida?.codigo === "DesafioDuplo" && exigeTipo(getCodigos(jogada)));
  const pronta =
    escolhida && (!pedeObjetivo || objetivo) && (!pedeTipo || tipo);

  return (
    <div className="mt-3 rounded-lg border-2 border-border p-3">
      <p id={`respostas-${jogada.id}`} className="eyebrow mb-2">
        Suas Respostas
      </p>
      <div
        role="radiogroup"
        aria-labelledby={`respostas-${jogada.id}`}
        className="grid grid-cols-3 items-start gap-x-3 gap-y-4 pt-3"
      >
        {respostas.map(({ carta, bloqueio, serve }) => {
          const marcada = carta.id === escolhida?.id;
          return (
            <button
              key={carta.id}
              type="button"
              role="radio"
              aria-checked={marcada}
              aria-disabled={bloqueio !== null}
              aria-describedby={`motivo-${carta.id}`}
              className={`relative flex flex-col items-center gap-1 rounded-md px-1 pt-3 pb-1 text-center tap ${marcada ? "ring-3 ring-game" : ""} ${bloqueio ? "cursor-not-allowed" : ""}`}
              onClick={() => {
                if (bloqueio) return;
                onEscolher(marcada ? undefined : carta.id);
                setObjetivo(undefined);
                setTipo(undefined);
              }}
            >
              {serve && (
                <span className="chip chip-game absolute -top-3 left-1/2 z-10 -translate-x-1/2 px-1 text-[10px] whitespace-nowrap uppercase motion-safe:animate-pop">
                  Serve aqui!
                </span>
              )}
              <div className="w-16">
                <CartaJogo carta={carta} compacta apagada={bloqueio !== null} />
              </div>
              <span className="font-display text-[11px] leading-tight uppercase">
                {carta.nome}
              </span>
              <span
                id={`motivo-${carta.id}`}
                className={`text-[11px] leading-tight text-muted ${bloqueio ? "" : "sr-only"}`}
              >
                {bloqueio ?? carta.efeito}
              </span>
            </button>
          );
        })}
      </div>

      {escolhida && (
        <div className="mt-3 grid gap-3">
          <p className="text-sm text-muted">{escolhida.efeito}</p>
          {pedeObjetivo && (
            <fieldset>
              <legend className="mb-2 text-sm font-semibold">Trocar por</legend>
              <div className="grid gap-2">
                {jogada.objetivosEquivalentes.map((codigo) => (
                  <label
                    key={codigo}
                    className={`flex min-h-11 cursor-pointer items-center gap-3 rounded-md border-2 px-3 text-sm ${objetivo === codigo ? "border-game bg-game-soft" : "border-border"}`}
                  >
                    <input
                      type="radio"
                      name={`objetivo-${jogada.id}`}
                      value={codigo}
                      checked={objetivo === codigo}
                      onChange={() => setObjetivo(codigo)}
                      className="accent-game"
                    />
                    {objetivoCurto[codigo]}
                  </label>
                ))}
              </div>
            </fieldset>
          )}
          {pedeTipo && (
            <EscolherTipo
              legenda={
                escolhida.codigo === "Contraproposta"
                  ? "Você vai de…"
                  : `${nomeRemetente} vai de…`
              }
              tipos={tipos}
              valor={tipo}
              desativado={
                escolhida.codigo === "Contraproposta"
                  ? jogada.tipoAtividade
                  : null
              }
              onChange={setTipo}
            />
          )}
          <button
            type="button"
            className="btn-primary h-12 w-full"
            disabled={!pronta || pendente}
            onClick={() =>
              onResponder({
                cartaRespostaId: escolhida.id,
                objetivo: pedeObjetivo ? objetivo : undefined,
                tipoAtividade: pedeTipo ? tipo : undefined,
              })
            }
          >
            {pronta
              ? `Aceitar com ${escolhida.nome}`
              : pedeTipo
                ? "Escolha o treino"
                : "Escolha o objetivo"}
          </button>
        </div>
      )}
    </div>
  );
}

/**
 * A resposta a uma Provocação recebida (decisão 0076): aceitar, recusar com um toque (o custo da FADIGA
 * fica no próprio botão) ou aceitar com uma Resposta da Mão. Usado na Chegada e na Mesa.
 */
export function PainelResposta({
  jogada,
  grupoId,
  onRespondida,
  onEncerrada,
}: {
  jogada: Jogada;
  grupoId: string;
  onRespondida: (resposta: RespostaEnviada) => void;
  /** A carta expirou ou já foi respondida noutro aparelho. */
  onEncerrada?: () => void;
}) {
  const responder = useResponderJogada(grupoId);
  const loja = useLoja();
  // A Resposta escolhida: com ela, o aceite sem Resposta fica em segundo plano.
  const [respostaId, setRespostaId] = useState<string>();
  const energia = useEnergia();
  // Com FADIGA ativa, recusar soma 1 treino, até 5 (decisão 0089).
  const fadigaRestante = energia.data?.fadigaRestante ?? 0;
  const comFadiga = fadigaRestante > 0;
  const fadigaDepois = comFadiga
    ? Math.min(fadigaTeto, fadigaRestante + 1)
    : fadigaCargas;
  const encerrada =
    responder.error instanceof ApiError &&
    responder.error.code === "JOGADA_ENCERRADA";

  const enviar = (
    resposta: "Aceita" | "Recusada",
    extra: Omit<RespostaJogada, "id" | "resposta"> = {},
  ) => {
    const codigoResposta = loja.data?.mao.find(
      (c) => c.id === extra.cartaRespostaId,
    )?.codigo as CodigoResposta | undefined;
    // `mutateAsync`, não o `onSuccess` do `mutate`: a lista de Jogadas volta atualizada antes dele, e
    // a carta já respondida tira este painel da tela. O `onSuccess` do `mutate` nunca rodaria, e a
    // Chegada mostraria "expirou" em vez da resposta.
    responder.mutateAsync({ id: jogada.id, resposta, ...extra }).then(
      () => {
        if (resposta === "Recusada") {
          // O aviso já aparece aqui: o da mudança da FADIGA não deve repetir.
          marcarFadigaVista(fadigaDepois);
        }
        onRespondida({
          aceitou: resposta === "Aceita",
          aviso: codigoResposta
            ? avisoResposta[codigoResposta]
            : resposta === "Aceita"
              ? "Carta aceita. Bora treinar!"
              : comFadiga
                ? `Carta recusada. FADIGA: agora são ${fadigaDepois} treinos com −50% EN.`
                : avisoFadigaAplicada,
        });
      },
      // O erro fica em `responder.error`, que este painel mostra.
      () => undefined,
    );
  };

  if (encerrada) {
    return (
      <div role="alert" className="mt-3">
        <p className="text-sm">Essa carta expirou ou já foi respondida.</p>
        {onEncerrada && (
          <button
            type="button"
            className="btn-primary mt-3 h-11 w-full"
            onClick={onEncerrada}
          >
            Entendi
          </button>
        )}
      </div>
    );
  }

  return (
    <div className="mt-3">
      <p
        className={`rounded-md px-3 py-2 text-sm ${jogada.jaCumpre ? "bg-game-soft font-semibold text-game" : "bg-surface-muted text-muted"}`}
      >
        {jogada.jaCumpre
          ? "Seu treino já cumpre esta carta. Aceite e ganhe!"
          : `Vale ${getVez(getCodigos(jogada))} depois do aceite. Já treinou depois que a carta chegou? Se cumprir, vale também.`}
      </p>
      {responder.isError && (
        <p role="alert" className="form-error mt-3">
          {getErrorMessage(responder.error)}
        </p>
      )}
      <RespostasDaMao
        jogada={jogada}
        pendente={responder.isPending}
        cartaId={respostaId}
        onEscolher={setRespostaId}
        onResponder={(extra) => enviar("Aceita", extra)}
      />
      <button
        type="button"
        className={`mt-3 w-full ${respostaId ? "btn-ghost min-h-11 border-2 border-border text-sm" : "btn-primary h-12"}`}
        disabled={responder.isPending}
        onClick={() => enviar("Aceita")}
      >
        {respostaId ? "Aceitar sem Resposta" : "Aceitar"} · +{jogada.recompensa}{" "}
        EN
      </button>
      <button
        type="button"
        className="btn-ghost mt-2 min-h-11 w-full border-2 border-border text-sm"
        disabled={responder.isPending}
        onClick={() => enviar("Recusada")}
      >
        {!comFadiga
          ? `Recusar · FADIGA: ${fadigaCargas} treinos com −50% EN`
          : fadigaRestante >= fadigaTeto
            ? `Recusar · FADIGA já no máximo (${fadigaTeto})`
            : `Recusar · FADIGA +1: ${fadigaDepois} treinos com −50% EN`}
      </button>
      <p className="mt-1 text-center text-xs text-muted">
        {jogada.desafioDuplo
          ? "Recusando, o desafio devolvido acaba."
          : `Recusando, quem enviou recebe tudo de volta (+${
              jogada.carta.preco + (jogada.cartaFusao?.preco ?? 0)
            } EN) e ganha uma revanche. E você fica sem jogar Provocações até recarregar.`}
      </p>
    </div>
  );
}
