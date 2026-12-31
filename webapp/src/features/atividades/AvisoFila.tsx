import { Lock } from "lucide-react";
import { Link } from "react-router";
import { Avatar } from "@/components/Avatar";
import type { AtividadeResumo } from "./types";

const maximoDeAutores = 5;

/**
 * A API recusa o registro e o fim do treino ao vivo enquanto a fila de avaliação não estiver vazia
 * (decisões 0047 e 0099): no lugar do formulário, a tela mostra quem espera avaliação e leva à primeira
 * atividade da fila.
 */
export function AvisoFila({
  pendentes,
  explicacao,
  para,
  className = "",
}: {
  pendentes: AtividadeResumo[];
  /** Por que avaliar agora: "Primeiro você confere…, depois registra o seu." */
  explicacao: string;
  /** A primeira avaliação da fila, com o `?depois=` que traz a pessoa de volta. */
  para: string;
  className?: string;
}) {
  const autores = [
    ...new Map(pendentes.map((a) => [a.usuarioId, a.nomeExibicao])),
  ];
  const visiveis = autores.slice(0, maximoDeAutores);
  const outros = autores.length - visiveis.length;
  const total = pendentes.length;
  const atraso = (indice: number) => ({
    animationDelay: `${150 + indice * 70}ms`,
  });

  return (
    <div
      role="status"
      className={`card flex animate-slide-up flex-col items-center p-6 text-center ${className}`}
    >
      <ul
        aria-label={`Esperam sua avaliação: ${autores.map(([, nome]) => nome).join(", ")}`}
        className="flex -space-x-3"
      >
        {visiveis.map(([id, nome], indice) => (
          <li
            key={id}
            title={nome}
            className="animate-pop-in"
            style={atraso(indice)}
          >
            <Avatar nome={nome} id={id} size={56} ring />
          </li>
        ))}
        {outros > 0 && (
          <li
            className="grid size-14 animate-pop-in place-items-center rounded-full bg-soft text-sm font-semibold text-on-soft ring-2 ring-surface"
            style={atraso(visiveis.length)}
          >
            +{outros}
          </li>
        )}
      </ul>
      <h2 className="mt-5 text-2xl text-balance uppercase">
        {total === 1
          ? "Um treino espera sua avaliação"
          : `${total} treinos esperam sua avaliação`}
      </h2>
      <p className="mt-2 text-sm text-muted">{explicacao}</p>
      <ol className="mt-5 flex w-full items-center gap-2 text-xs font-semibold">
        <li className="flex shrink-0 items-center gap-1.5 rounded-full border-2 border-outline bg-reward px-3 py-1.5 text-on-reward">
          <span className="font-score">1</span> Avaliar {total}
        </li>
        <li
          aria-hidden="true"
          className="h-0.5 flex-1 rounded-full bg-border"
        />
        <li className="flex shrink-0 items-center gap-1.5 rounded-full border-2 border-border px-3 py-1.5 text-muted">
          <Lock aria-hidden="true" className="size-3.5" /> Seu treino
        </li>
      </ol>
      <Link to={para} replace className="btn-primary mt-6 w-full">
        Começar avaliação
      </Link>
    </div>
  );
}
