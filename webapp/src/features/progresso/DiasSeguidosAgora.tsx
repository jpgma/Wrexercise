import { Flame } from "lucide-react";
import { useResumoGrupo } from "./useProgressoCompeticao";

/** Os marcos de dias seguidos que rendem Energia quando verificados (ADR 0104). */
const marcos = [7, 14, 30];

/**
 * Os dias seguidos logo depois de registrar ou terminar um treino (ADR 0104). O resumo do grupo é lido de novo
 * ao abrir a tela, então o número já conta o treino que acabou de entrar. Com menos de 2 dias, nada aparece.
 */
export function DiasSeguidosAgora({ grupoId }: { grupoId: string }) {
  const resumo = useResumoGrupo(grupoId);
  const dias = resumo.data?.meusDiasSeguidos ?? 0;
  if (resumo.isFetching || dias < 2) return null;

  return (
    <div role="status" className="mt-4 flex animate-pop flex-col items-center">
      <p className="flex items-center gap-1.5">
        <Flame aria-hidden="true" className="size-6 text-warning" />
        <span className="font-display text-3xl leading-none">{dias}</span>
        <span className="text-sm font-semibold">dias seguidos!</span>
      </p>
      {marcos.includes(dias) && (
        <p className="mt-1 text-sm text-muted">
          Marco de {dias} dias: a Energia chega quando o grupo verificar.
        </p>
      )}
    </div>
  );
}
