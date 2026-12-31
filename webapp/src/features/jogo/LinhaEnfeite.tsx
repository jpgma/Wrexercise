import { Check, Plus } from "lucide-react";
import { type ReactNode, useState } from "react";
import { Dialog } from "@/components/Dialog";
import { ProgressBar } from "@/components/ProgressBar";
import { EnfeiteBloqueadoIcone } from "./EnfeiteBloqueadoIcone";
import { EnfeiteIcone } from "./EnfeiteIcone";
import type { EnfeiteBloqueado, EnfeiteLiberado } from "./useAvatares";

type EnfeiteDaLista = EnfeiteLiberado | EnfeiteBloqueado;

/** A janela de um Enfeite: como a pessoa ganhou (ou como ganhar) e os níveis dele. */
function DetalheEnfeite({
  enfeite,
  liberado,
  aberto,
  onFechar,
}: {
  enfeite: EnfeiteDaLista;
  liberado: boolean;
  aberto: boolean;
  onFechar: () => void;
}) {
  const { niveis } = enfeite;
  // O nível que explica o Enfeite: o que a pessoa tem, ou o primeiro, que o libera.
  const nivel = niveis.find((n) => n.conquista === enfeite.conquista);
  const Icone = liberado ? EnfeiteIcone : EnfeiteBloqueadoIcone;
  return (
    <Dialog open={aberto} title={enfeite.nome} onClose={onFechar}>
      <div className="flex items-center gap-4">
        <Icone conquista={enfeite.conquista} tamanho={64} />
        <div className="min-w-0 flex-1">
          <p className="text-xs text-muted">
            {liberado ? "Como você ganhou" : "Como ganhar"}
          </p>
          <p className="font-semibold">{nivel?.tituloConquista}</p>
          <p className="text-sm text-muted">{nivel?.descricao}</p>
        </div>
      </div>

      {!liberado && nivel && (
        <div className="mt-4">
          {nivel.falta && (
            <p className="text-sm font-semibold">{nivel.falta}</p>
          )}
          <div className="mt-1 flex items-center gap-2">
            <ProgressBar
              label={`Progresso para liberar ${enfeite.nome}`}
              valor={nivel.atual}
              max={nivel.alvo}
              className="flex-1"
            />
            <span
              aria-hidden="true"
              className="text-xs text-muted tabular-nums"
            >
              {nivel.atual}/{nivel.alvo}
            </span>
          </div>
        </div>
      )}

      {niveis.length > 1 && (
        <div className="mt-4">
          <h3 className="text-sm font-semibold">Níveis</h3>
          <p className="text-xs text-muted">
            Ele evolui no mesmo lugar da Vitrine.
          </p>
          <ol className="mt-2 space-y-2">
            {niveis.map((n) => (
              <li key={n.conquista} className="flex items-center gap-3">
                {n.liberada ? (
                  <EnfeiteIcone conquista={n.conquista} tamanho={40} />
                ) : (
                  <EnfeiteBloqueadoIcone conquista={n.conquista} tamanho={40} />
                )}
                <div className="min-w-0 flex-1">
                  <p className="text-sm font-semibold">{n.nome}</p>
                  <p className="text-xs text-muted">
                    {n.tituloConquista}
                    {n.falta && ` · ${n.falta}`}
                  </p>
                </div>
                {n.liberada ? (
                  <span className="flex shrink-0 items-center gap-1 text-xs font-semibold text-progress">
                    <Check aria-hidden="true" className="size-4" />
                    Liberado
                  </span>
                ) : (
                  <span className="shrink-0 text-xs text-muted tabular-nums">
                    {n.atual}/{n.alvo}
                  </span>
                )}
              </li>
            ))}
          </ol>
        </div>
      )}

      <p className="mt-4 text-xs text-muted">
        Só treino verificado pelo grupo conta.
      </p>
    </Dialog>
  );
}

/**
 * Um Enfeite na lista da Vitrine (docs/gamificacao.md §9.2), liberado ou não: o desenho, o nome e como
 * a pessoa ganhou ou como ganhar. Tocar na linha abre os detalhes e os níveis; `children` é o controle
 * da ponta (pôr e tirar da Vitrine).
 */
export function LinhaEnfeite({
  enfeite,
  liberado,
  children,
}: {
  enfeite: EnfeiteDaLista;
  liberado: boolean;
  children?: ReactNode;
}) {
  const [aberto, setAberto] = useState(false);
  const { niveis } = enfeite;
  const indice = niveis.findIndex((n) => n.conquista === enfeite.conquista);
  const nivel = niveis[indice];
  const proximo = liberado ? niveis[indice + 1] : undefined;
  return (
    <li className="flex items-center gap-2">
      <button
        type="button"
        aria-haspopup="dialog"
        onClick={() => setAberto(true)}
        className="flex min-h-11 min-w-0 flex-1 items-center gap-3 rounded-lg py-1.5 text-left tap"
      >
        <span className="grid size-12 shrink-0 place-items-center">
          {liberado ? (
            <EnfeiteIcone conquista={enfeite.conquista} tamanho={48} />
          ) : (
            <EnfeiteBloqueadoIcone conquista={enfeite.conquista} tamanho={48} />
          )}
        </span>
        <span className="min-w-0 flex-1">
          <span className="block text-sm font-semibold">
            {enfeite.nome}
            {!liberado && <span className="sr-only"> (bloqueado)</span>}
          </span>
          {nivel && (
            <span className="block text-xs text-muted">
              {nivel.tituloConquista} · {nivel.descricao}
            </span>
          )}
          {proximo && (
            <span className="block text-xs text-muted">
              Próximo nível: {proximo.nome} · {proximo.atual}/{proximo.alvo}
            </span>
          )}
          {!liberado && nivel && (
            <>
              {nivel.falta && (
                <span className="block text-xs font-semibold">
                  {nivel.falta}
                </span>
              )}
              <span className="mt-1 flex items-center gap-2">
                <ProgressBar
                  label={`Progresso para liberar ${enfeite.nome}`}
                  valor={nivel.atual}
                  max={nivel.alvo}
                  className="flex-1"
                />
                <span
                  aria-hidden="true"
                  className="text-2xs text-muted tabular-nums"
                >
                  {nivel.atual}/{nivel.alvo}
                </span>
              </span>
            </>
          )}
        </span>
      </button>
      {children}
      <DetalheEnfeite
        enfeite={enfeite}
        liberado={liberado}
        aberto={aberto}
        onFechar={() => setAberto(false)}
      />
    </li>
  );
}

/** O controle da ponta de um Enfeite liberado: põe na próxima vaga da Vitrine ou tira dela. */
export function BotaoVitrine({
  nome,
  posicao,
  cheia,
  onAlternar,
}: {
  nome: string;
  /** A vaga do Enfeite na Vitrine, a partir de 0; -1 se está fora. */
  posicao: number;
  cheia: boolean;
  onAlternar: () => void;
}) {
  const marcado = posicao >= 0;
  return (
    <button
      type="button"
      aria-pressed={marcado}
      aria-label={
        marcado
          ? `${nome}: ${posicao + 1}º na Vitrine. Tirar`
          : `Pôr ${nome} na Vitrine`
      }
      disabled={!marcado && cheia}
      onClick={onAlternar}
      className={`grid size-11 shrink-0 place-items-center rounded-lg border-2 font-score text-base tap disabled:opacity-40 ${marcado ? "border-game text-game" : "border-border-strong text-muted"}`}
    >
      {marcado ? posicao + 1 : <Plus aria-hidden="true" className="size-5" />}
    </button>
  );
}
