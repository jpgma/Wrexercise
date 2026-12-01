import {
  type TipoAtividade,
  TipoAtividadeIcone,
  tipoAtividadeLabels,
} from "@/features/atividades";

/**
 * A grade de tipos de treino para escolher um: na Convocação (decisão 0091), na VOCÊ VAI DE… e na
 * CONTRAPROPOSTA (decisão 0093). `desativado` fica de fora da escolha, como o tipo atual na troca.
 */
export function EscolherTipo({
  legenda,
  tipos,
  valor,
  desativado,
  onChange,
}: {
  legenda: string;
  tipos: readonly TipoAtividade[];
  valor: TipoAtividade | undefined;
  desativado?: string | null;
  onChange: (tipo: TipoAtividade) => void;
}) {
  return (
    <fieldset>
      <legend className="mb-2 text-sm font-semibold">{legenda}</legend>
      <div className="grid grid-cols-3 gap-2">
        {tipos.map((t) => (
          <button
            key={t}
            type="button"
            aria-pressed={valor === t}
            disabled={t === desativado}
            onClick={() => onChange(t)}
            className={`flex min-h-11 flex-col items-center gap-1 rounded-lg border-2 p-2 text-xs tap disabled:opacity-40 ${valor === t ? "border-outline bg-reward text-on-reward" : "border-border bg-surface"}`}
          >
            <TipoAtividadeIcone tipo={t} className="size-6" />
            {tipoAtividadeLabels[t]}
          </button>
        ))}
      </div>
    </fieldset>
  );
}
