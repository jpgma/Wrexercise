import { ChevronRight, Flame } from "lucide-react";
import { Link } from "react-router";
import { Avatar } from "@/components/Avatar";
import type { ClassificacaoParticipante } from "./types";
import { explicarVantagem } from "./vantagem";

const primeiroNome = (nome: string) => nome.trim().split(/\s+/)[0] ?? nome;

/**
 * A classificação do desafio inteiro. Cada linha mostra os números que decidem a ordem (dias
 * verificados e semanas cumpridas) e, embaixo do nome, por que a pessoa está à frente da seguinte.
 * O tempo e as atividades só aparecem nesse texto, quando decidem (ADR 0090).
 */
export function ListaClassificacao({
  participantes,
  usuarioId,
  grupoId,
}: {
  participantes: ClassificacaoParticipante[];
  usuarioId: string | undefined;
  grupoId: string;
}) {
  // Quem entrou no meio disputou menos semanas que os demais: a linha mostra "X de Y semanas".
  const maisSemanas = Math.max(
    0,
    ...participantes.map((p) => p.semanasDisputadas),
  );

  return (
    <ol className="card divide-y divide-border overflow-hidden">
      {participantes.map((item, indice) => {
        const voce = item.usuarioId === usuarioId;
        const entrouDepois =
          item.semanasDisputadas > 0 && item.semanasDisputadas < maisSemanas;
        const seguinte = participantes[indice + 1];
        const motivo =
          seguinte &&
          explicarVantagem(
            item,
            seguinte,
            seguinte.usuarioId === usuarioId
              ? "você"
              : primeiroNome(seguinte.nomeExibicao),
          );
        return (
          <li key={item.usuarioId}>
            <Link
              to={`/grupos/${grupoId}/membros/${item.usuarioId}`}
              className={`block p-3 transition-colors hover:bg-surface-muted ${voce ? "bg-surface-muted" : ""}`}
            >
              <div className="flex min-h-10 items-center gap-2">
                <span
                  className={`badge-rank ${item.posicao === 1 ? "badge-rank-1" : ""}`}
                >
                  {item.posicao}
                  <span className="sr-only">º lugar</span>
                </span>
                <Avatar
                  nome={item.nomeExibicao}
                  id={item.usuarioId}
                  size={34}
                />
                <div className="min-w-0 flex-1">
                  <p className="truncate text-sm font-semibold">
                    {primeiroNome(item.nomeExibicao)}
                    {voce && (
                      <span className="font-normal text-muted"> (você)</span>
                    )}
                  </p>
                  {/* ADR 0104: só para mostrar; os dias seguidos não mudam a ordem. Em texto, sem o fogo,
                      que aqui já é das semanas seguidas. */}
                  {item.diasSeguidos >= 2 && (
                    <p className="truncate text-xs text-muted">
                      {item.diasSeguidos} dias seguidos
                    </p>
                  )}
                </div>
                <div className="shrink-0 text-right">
                  <p className="text-sm">
                    <span className="font-score text-lg leading-none">
                      {item.sessoesVerificadas}
                    </span>{" "}
                    <span className="text-xs text-muted">
                      {item.sessoesVerificadas === 1 ? "dia" : "dias"}
                    </span>
                  </p>
                  <p className="flex items-center justify-end gap-1 text-xs text-muted">
                    {item.semanasCumpridas}{" "}
                    {entrouDepois
                      ? `de ${item.semanasDisputadas} ${item.semanasDisputadas === 1 ? "semana" : "semanas"}`
                      : item.semanasCumpridas === 1
                        ? "semana"
                        : "semanas"}
                    {item.sequenciaSemanas > 1 && (
                      <>
                        <span aria-hidden="true">·</span>
                        <Flame
                          aria-hidden="true"
                          className="size-3.5 text-warning"
                        />
                        {item.sequenciaSemanas}
                        <span className="sr-only">semanas seguidas</span>
                      </>
                    )}
                  </p>
                </div>
                <ChevronRight
                  aria-hidden="true"
                  className="size-4 shrink-0 text-muted"
                />
              </div>
              {/* Em linha própria, na largura toda: ao lado dos números, a frase quebrava em 4 linhas. */}
              {motivo && (
                <p className="mt-1.5 text-xs text-pretty text-muted">
                  {motivo}
                </p>
              )}
            </Link>
          </li>
        );
      })}
    </ol>
  );
}
