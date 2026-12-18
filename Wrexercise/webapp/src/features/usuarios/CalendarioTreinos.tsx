import { Flame, Moon } from "lucide-react";
import type { Calendario } from "./useUsuarios";

const letras = ["S", "T", "Q", "Q", "S", "S", "D"];
const semanas = 5;
const diaEmMs = 24 * 60 * 60 * 1000;

// Datas do calendário são dias ("2026-12-18"), sem hora: as contas usam UTC para o fuso do
// aparelho não deslocar o dia.
function somarDias(data: string, dias: number): string {
  return new Date(new Date(`${data}T00:00:00Z`).getTime() + dias * diaEmMs)
    .toISOString()
    .slice(0, 10);
}

function formatarDia(data: string, opcoes: Intl.DateTimeFormatOptions) {
  return new Date(`${data}T00:00:00Z`).toLocaleDateString("pt-BR", {
    timeZone: "UTC",
    ...opcoes,
  });
}

/**
 * As últimas 5 semanas, de segunda a domingo, com os dias de treino em destaque. Os dias seguidos
 * até hoje (ou até ontem, se hoje ainda não teve treino) ficam ligados por uma faixa, com o fogo no
 * último dia com treino. Um Descanso (ADR 0104) liga a faixa, mas não soma.
 */
export function CalendarioTreinos({ calendario }: { calendario: Calendario }) {
  const { hoje, inicio, diasSeguidos } = calendario;
  const porData = new Map(calendario.dias.map((d) => [d.data, d.verificado]));
  const descansos = new Set(calendario.descansos);
  // Os dias da sequência, de trás para a frente: os com treino somam, os de Descanso só ligam.
  const sequencia = new Set<string>();
  let fimDaSequencia: string | null = null;
  if (diasSeguidos > 0) {
    let dia = porData.has(hoje) ? hoje : somarDias(hoje, -1);
    let contados = 0;
    while (
      contados < diasSeguidos &&
      (porData.has(dia) || descansos.has(dia))
    ) {
      if (porData.has(dia)) {
        contados++;
        fimDaSequencia ??= dia;
      }
      sequencia.add(dia);
      dia = somarDias(dia, -1);
    }
  }
  const naSequencia = (data: string) => sequencia.has(data);
  const fim = somarDias(inicio, semanas * 7 - 1);

  return (
    <div className="card p-4">
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <p className="text-sm font-semibold">Calendário de treinos</p>
          <p className="text-xs text-muted">
            {formatarDia(inicio, { day: "numeric", month: "short" })} a{" "}
            {formatarDia(fim, { day: "numeric", month: "short" })}
          </p>
        </div>
        {diasSeguidos > 0 ? (
          <p className="flex shrink-0 items-center gap-1.5">
            <Flame aria-hidden="true" className="size-5 text-warning" />
            <span className="font-display text-2xl leading-none">
              {diasSeguidos}
            </span>
            <span className="text-xs leading-tight text-muted">
              {diasSeguidos === 1 ? "dia seguido" : "dias seguidos"}
            </span>
          </p>
        ) : (
          <p className="shrink-0 text-xs text-muted">Sem sequência agora</p>
        )}
      </div>

      <div
        aria-hidden="true"
        className="mt-4 grid grid-cols-7 text-center text-2xs text-muted"
      >
        {letras.map((letra, indice) => (
          <span key={indice}>{letra}</span>
        ))}
      </div>
      <ul
        aria-label="Dias com treino nas últimas 5 semanas"
        className="mt-1 grid grid-cols-7 gap-y-1.5"
      >
        {Array.from({ length: semanas * 7 }, (_, indice) => {
          const data = somarDias(inicio, indice);
          const coluna = indice % 7;
          const verificado = porData.get(data);
          const treinou = verificado !== undefined;
          const descanso = descansos.has(data);
          const eHoje = data === hoje;
          const futuro = data > hoje;
          const ligado = diasSeguidos >= 2 && naSequencia(data);
          // A faixa liga os vizinhos na mesma linha; na virada da semana, ela fecha e reabre.
          const ligaAntes =
            ligado && coluna > 0 && naSequencia(somarDias(data, -1));
          const ligaDepois =
            ligado && coluna < 6 && naSequencia(somarDias(data, 1));
          const eFogo = data === fimDaSequencia;
          const numero = Number(data.slice(8));

          const rotulo = [
            formatarDia(data, { day: "numeric", month: "long" }),
            eHoje ? "hoje" : null,
            treinou
              ? verificado
                ? "treino verificado"
                : "treino aguardando avaliação"
              : descanso
                ? "Descanso"
                : futuro
                  ? null
                  : "sem treino",
            eFogo
              ? `${diasSeguidos} ${diasSeguidos === 1 ? "dia seguido" : "dias seguidos"}`
              : null,
          ]
            .filter(Boolean)
            .join(", ");

          return (
            <li
              key={data}
              aria-label={rotulo}
              aria-current={eHoje ? "date" : undefined}
              className="relative grid h-9 place-items-center"
            >
              {ligado && (
                <span
                  aria-hidden="true"
                  className={`absolute inset-y-0 bg-streak ${
                    ligaAntes ? "left-0" : "left-0.5 rounded-l-lg"
                  } ${ligaDepois ? "right-0" : "right-0.5 rounded-r-lg"}`}
                />
              )}
              <span
                aria-hidden="true"
                className={`relative grid size-8 place-items-center rounded-md text-xs font-bold tabular-nums ${
                  treinou
                    ? verificado
                      ? "border-2 border-outline bg-primary text-on-primary"
                      : "border-2 border-dashed border-outline bg-surface bg-linear-to-r from-primary/35 to-primary/35 text-foreground"
                    : descanso
                      ? "border-2 border-outline bg-game-soft text-on-game-soft"
                      : eHoje
                        ? "border-2 border-dashed border-muted text-foreground"
                        : futuro
                          ? "text-muted/50"
                          : "bg-surface-muted text-muted"
                }`}
              >
                {descanso ? <Moon className="size-4" /> : numero}
                {eFogo && (
                  <span className="absolute -top-2 -right-2 grid size-5 animate-pop place-items-center rounded-full border border-outline bg-reward text-on-reward">
                    <Flame className="size-3" />
                  </span>
                )}
              </span>
            </li>
          );
        })}
      </ul>

      <p
        aria-hidden="true"
        className="mt-3 flex flex-wrap items-center justify-center gap-x-4 gap-y-1 text-2xs text-muted"
      >
        <span className="inline-flex items-center gap-1.5">
          <span className="size-3.5 shrink-0 rounded-[3px] border border-outline bg-primary" />
          Verificado
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="size-3.5 shrink-0 rounded-[3px] border border-dashed border-outline bg-surface bg-linear-to-r from-primary/35 to-primary/35" />
          Aguardando avaliação
        </span>
        <span className="inline-flex items-center gap-1.5">
          <span className="h-3.5 w-6 shrink-0 rounded-[3px] bg-streak" />
          Dias seguidos
        </span>
        {calendario.descansos.length > 0 && (
          <span className="inline-flex items-center gap-1.5">
            <Moon className="size-3.5 shrink-0" />
            Descanso
          </span>
        )}
      </p>
    </div>
  );
}
